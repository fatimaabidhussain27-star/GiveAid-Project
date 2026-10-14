using System.Threading.RateLimiting;
using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);
var isDev = builder.Environment.IsDevelopment();

// ---- Database: SQL Server Express (.\SQLEXPRESS) / EProjectDb ----
// The connection string in appsettings.json is used as-is; only the timeouts are raised in code because the first
// connection to SQL Server Express (cold start / creating the database) can take longer than the 15 s default.
var connectionString = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(
    builder.Configuration.GetConnectionString("DefaultConnection")) { ConnectTimeout = 120 }.ConnectionString;
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString, sql => sql.CommandTimeout(120)));

// ---- Authentication: ASP.NET Core Identity with a strict policy ----
var requireConfirmedEmail = builder.Configuration.GetValue("Security:RequireConfirmedEmail", false);
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Passwords: 10+ characters, upper + lower + digit + symbol, no trivial repeats (see also CommonPasswordValidator)
    options.Password.RequiredLength = 10;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredUniqueChars = 4;

    options.User.RequireUniqueEmail = true;

    // Brute-force protection: 5 wrong passwords -> 15 minute lock-out (also for brand-new accounts)
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.AllowedForNewUsers = true;

    // E-mail must be confirmed before the first login
    options.SignIn.RequireConfirmedEmail = requireConfirmedEmail;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders()
.AddClaimsPrincipalFactory<AppUserClaimsPrincipalFactory>()
.AddPasswordValidator<CommonPasswordValidator>();

// Reset / confirmation links are valid for 2 hours only
builder.Services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(2));
// Re-check the security stamp every minute so password changes / "sign out everywhere" take effect quickly
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));

var securePolicy = isDev ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.Name = "GiveAid.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = securePolicy;
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
    options.SlidingExpiration = true;

    // Keep Identity's security-stamp check, then also sign out members an admin has deactivated or deleted.
    // The "is this account still active?" answer is cached for 30 s so normal page loads do not hit the database.
    var identityValidator = options.Events.OnValidatePrincipal;
    options.Events.OnValidatePrincipal = async context =>
    {
        await identityValidator(context);
        if (context.Principal == null) return;

        var userId = context.Principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var cache = context.HttpContext.RequestServices.GetRequiredService<IMemoryCache>();
        var active = userId != null && await cache.GetOrCreateAsync("user-active:" + userId, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);
            var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.FindByIdAsync(userId);
            return user != null && user.IsActive;
        });
        if (!active)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        }
    };
});

builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "GiveAid.Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = securePolicy;
});

// ---- Rate limiting (per client IP) for login / registration / password reset and public forms ----
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    options.AddPolicy("forms", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 8, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddControllersWithViews(options =>
{
    // Optional string properties are declared nullable; do not auto-require non-nullable ones.
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    // Defence in depth: every POST/PUT/DELETE must carry a valid anti-forgery token.
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

// ---- Application services ----
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
builder.Services.AddScoped<IFileStorage, FileStorage>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<ISiteSettingsService, SiteSettingsService>();
builder.Services.AddScoped<IAuditService, AuditService>();

var app = builder.Build();

// Log any request slower than 0.8 s (Visual Studio > Output window) so slow pages are easy to find.
app.Use(async (context, next) =>
{
    var sw = System.Diagnostics.Stopwatch.StartNew();
    await next();
    sw.Stop();
    if (sw.ElapsedMilliseconds > 800)
        app.Logger.LogWarning("Slow request: {Method} {Path} took {Ms} ms", context.Request.Method, context.Request.Path, sw.ElapsedMilliseconds);
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/Home/StatusPage", "?code={0}");

// ---- Security headers (clickjacking, MIME sniffing, referrer leaks, script/style/image sources) ----
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "DENY";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=(), usb=()";
    headers["Cross-Origin-Opener-Policy"] = "same-origin";
    headers["Content-Security-Policy"] =
        "default-src 'self'; " +
        "script-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net https://cdnjs.cloudflare.com; " +
        "style-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net https://fonts.googleapis.com; " +
        "font-src 'self' data: https://cdn.jsdelivr.net https://fonts.gstatic.com; " +
        "img-src 'self' data: blob:; " +
        (isDev ? "connect-src 'self' ws: wss: https://cdn.jsdelivr.net; " : "connect-src 'self'; ") +
        "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
    await next();
});

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Admin area route first, then the default site route.
app.MapControllerRoute(name: "areas", pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

// ---- Create / migrate the database and seed roles, admin, demo content ----
// (Skipped when the EF Core design-time tools - dotnet ef / Add-Migration - load the app.)
// dotnet-ef (and Package Manager Console) host the app inside the "ef" assembly.
var isEfTooling = string.Equals(System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name, "ef", StringComparison.OrdinalIgnoreCase);
if (!isEfTooling)
{
    using var scope = app.Services.CreateScope();
    await DbSeeder.InitializeAsync(scope.ServiceProvider);
}

app.Run();
