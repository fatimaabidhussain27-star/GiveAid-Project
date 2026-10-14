using System.Text;
using System.Text.Encodings.Web;
using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace GiveAid.Web.Controllers;

/// <summary>
/// Registration (with e-mail confirmation), login (lock-out + two-factor), logout,
/// forgot / reset password. Every security event is written to the audit log.
/// </summary>
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly IEmailService _email;
    private readonly IAuditService _audit;
    private readonly ISiteSettingsService _settings;
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;
    private readonly SmtpOptions _smtp;

    public AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, IEmailService email,
        IAuditService audit, ISiteSettingsService settings, IConfiguration config, IWebHostEnvironment env, IOptions<SmtpOptions> smtp)
    {
        _users = users; _signIn = signIn; _email = email; _audit = audit; _settings = settings;
        _config = config; _env = env; _smtp = smtp.Value;
    }

    private bool RequireConfirmedEmail => _config.GetValue("Security:RequireConfirmedEmail", true);

    /// <summary>With no SMTP server configured, local development shows the e-mail link on the page.</summary>
    private bool ShowDevLinks => _env.IsDevelopment() && string.IsNullOrWhiteSpace(_smtp.Host);

    // =================================================================== Register
    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Member");
        return View(new RegisterViewModel());
    }

    /// <summary>Creates the member account (role: User). The e-mail address must be confirmed before the first login.</summary>
    [HttpPost, EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(RegisterViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var user = new ApplicationUser
        {
            UserName = vm.Email, Email = vm.Email, PhoneNumber = vm.Phone, FullName = vm.FullName.Trim(),
            City = vm.City, Profession = vm.Profession, Organization = vm.Organization,
            DateOfBirth = vm.DateOfBirth, EmailConfirmed = !RequireConfirmedEmail, RegisteredOn = DateTime.Now, IsActive = true
        };
        var result = await _users.CreateAsync(user, vm.Password);
        if (!result.Succeeded)
        {
            // Identity reports both DuplicateUserName and DuplicateEmail for a taken address - show one friendly message.
            var duplicate = result.Errors.Any(e => e.Code == "DuplicateUserName" || e.Code == "DuplicateEmail");
            if (duplicate) ModelState.AddModelError(nameof(vm.Email), "An account with this email already exists.");
            foreach (var e in result.Errors.Where(e => e.Code != "DuplicateUserName" && e.Code != "DuplicateEmail"))
                ModelState.AddModelError(string.Empty, e.Description);
            return View(vm);
        }

        await _users.AddToRoleAsync(user, DbSeeder.UserRole);
        await _audit.LogAsync("Register", user.Id, user.Email);

        if (RequireConfirmedEmail)
        {
            await SendConfirmationEmailAsync(user);
            return RedirectToAction(nameof(RegisterConfirmation), new { email = user.Email });
        }

        await _signIn.SignInAsync(user, isPersistent: false);
        TempData["Success"] = $"Welcome to Give-AID, {user.FullName}! Your account has been created.";
        return RedirectToAction("Index", "Member");
    }

    [HttpGet]
    public IActionResult RegisterConfirmation(string? email)
    {
        ViewBag.Email = email;
        ViewBag.DevLink = TempData["DevLink"] as string;
        return View();
    }

    /// <summary>Sends a fresh confirmation link (the answer is always the same, so addresses cannot be probed).</summary>
    [HttpPost, EnableRateLimiting("auth")]
    public async Task<IActionResult> ResendConfirmation(string? email)
    {
        if (!string.IsNullOrWhiteSpace(email))
        {
            var user = await _users.FindByEmailAsync(email);
            if (user != null && user.IsActive && !await _users.IsEmailConfirmedAsync(user))
                await SendConfirmationEmailAsync(user);
        }
        TempData["Success"] = "If that account is waiting for confirmation, a new link has been sent.";
        return RedirectToAction(nameof(RegisterConfirmation), new { email });
    }

    [HttpGet]
    public async Task<IActionResult> ConfirmEmail(string? userId, string? code)
    {
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(code)) return RedirectToAction("Index", "Home");
        var user = await _users.FindByIdAsync(userId);
        if (user == null) return NotFound();

        IdentityResult result;
        try
        {
            var token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
            result = await _users.ConfirmEmailAsync(user, token);
        }
        catch (FormatException)
        {
            result = IdentityResult.Failed(new IdentityError { Description = "Invalid token." });
        }

        await _audit.LogAsync("EmailConfirmed", user.Id, user.Email, success: result.Succeeded);
        ViewBag.Success = result.Succeeded;
        return View();
    }

    // =================================================================== Login
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Member");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var user = await _users.FindByEmailAsync(vm.Email);
        if (user != null && !user.IsActive)
        {
            await _audit.LogAsync("LoginBlockedInactive", user.Id, user.Email, success: false);
            ModelState.AddModelError(string.Empty, "This account has been deactivated. Please contact the administrator.");
            return View(vm);
        }

        var result = await _signIn.PasswordSignInAsync(user?.UserName ?? vm.Email, vm.Password, vm.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            await _audit.LogAsync("LoginSuccess", user?.Id, user?.Email);
            return await RedirectAfterLoginAsync(user, vm.ReturnUrl);
        }
        if (result.RequiresTwoFactor)
        {
            // If this is an admin account, disable two-factor for that user and sign in directly.
            // This preserves 2FA for non-admin users while removing the unwanted 6-digit step for admins.
            if (user != null && await _users.IsInRoleAsync(user, DbSeeder.AdminRole))
            {
                await _users.SetTwoFactorEnabledAsync(user, false);
                await _signIn.SignInAsync(user, isPersistent: vm.RememberMe);
                await _audit.LogAsync("LoginSuccessDisabled2FA", user.Id, user.Email, "2FA disabled for admin on login");
                return await RedirectAfterLoginAsync(user, vm.ReturnUrl);
            }
            return RedirectToAction(nameof(LoginWith2fa), new { returnUrl = vm.ReturnUrl, rememberMe = vm.RememberMe });
        }

        if (result.IsLockedOut)
        {
            await _audit.LogAsync("LoginLockedOut", user?.Id, vm.Email, "Too many failed attempts", false);
            ModelState.AddModelError(string.Empty, "Too many failed attempts. Your account is locked for 15 minutes.");
        }
        else if (result.IsNotAllowed)
        {
            await _audit.LogAsync("LoginNotConfirmed", user?.Id, vm.Email, success: false);
            ModelState.AddModelError(string.Empty, "Please confirm your e-mail address first. Check your inbox for the confirmation link.");
            ViewBag.ShowResend = true;
        }
        else
        {
            await _audit.LogAsync("LoginFailed", user?.Id, vm.Email, "Wrong e-mail or password", false);
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
        }
        return View(vm);
    }

    // =================================================================== Two-factor login
    [HttpGet]
    public async Task<IActionResult> LoginWith2fa(bool rememberMe, string? returnUrl = null)
    {
        var user = await _signIn.GetTwoFactorAuthenticationUserAsync();
        if (user == null) return RedirectToAction(nameof(Login));
        return View(new TwoFactorLoginViewModel { RememberMe = rememberMe, ReturnUrl = returnUrl });
    }

    [HttpPost, EnableRateLimiting("auth")]
    public async Task<IActionResult> LoginWith2fa(TwoFactorLoginViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var user = await _signIn.GetTwoFactorAuthenticationUserAsync();
        if (user == null) return RedirectToAction(nameof(Login));

        var code = vm.Code.Replace(" ", string.Empty).Replace("-", string.Empty);
        var result = await _signIn.TwoFactorAuthenticatorSignInAsync(code, vm.RememberMe, vm.RememberMachine);

        if (result.Succeeded)
        {
            await _audit.LogAsync("LoginSuccess2FA", user.Id, user.Email);
            return await RedirectAfterLoginAsync(user, vm.ReturnUrl);
        }
        if (result.IsLockedOut)
        {
            await _audit.LogAsync("LoginLockedOut", user.Id, user.Email, "Too many wrong 2FA codes", false);
            ModelState.AddModelError(string.Empty, "Too many failed attempts. Your account is locked for 15 minutes.");
            return View(vm);
        }
        await _audit.LogAsync("Login2FAFailed", user.Id, user.Email, success: false);
        ModelState.AddModelError(nameof(vm.Code), "Invalid authenticator code.");
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> LoginWithRecoveryCode(string? returnUrl = null)
    {
        var user = await _signIn.GetTwoFactorAuthenticationUserAsync();
        if (user == null) return RedirectToAction(nameof(Login));
        return View(new RecoveryCodeLoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, EnableRateLimiting("auth")]
    public async Task<IActionResult> LoginWithRecoveryCode(RecoveryCodeLoginViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var user = await _signIn.GetTwoFactorAuthenticationUserAsync();
        if (user == null) return RedirectToAction(nameof(Login));

        var result = await _signIn.TwoFactorRecoveryCodeSignInAsync(vm.RecoveryCode.Replace(" ", string.Empty));
        if (result.Succeeded)
        {
            await _audit.LogAsync("LoginRecoveryCode", user.Id, user.Email, "A recovery code was used");
            TempData["Error"] = "You signed in with a recovery code. Generate new recovery codes in Security settings if you are running low.";
            return await RedirectAfterLoginAsync(user, vm.ReturnUrl);
        }
        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Too many failed attempts. Your account is locked for 15 minutes.");
            return View(vm);
        }
        await _audit.LogAsync("LoginRecoveryCodeFailed", user.Id, user.Email, success: false);
        ModelState.AddModelError(nameof(vm.RecoveryCode), "Invalid recovery code.");
        return View(vm);
    }

    // =================================================================== Forgot / reset password
    [HttpGet]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    /// <summary>Always shows the same confirmation page, whether or not the account exists.</summary>
    [HttpPost, EnableRateLimiting("auth")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var user = await _users.FindByEmailAsync(vm.Email);
        if (user != null && user.IsActive && (await _users.IsEmailConfirmedAsync(user) || !RequireConfirmedEmail))
        {
            var token = await _users.GeneratePasswordResetTokenAsync(user);
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var link = Url.Action(nameof(ResetPassword), "Account", new { code, email = user.Email }, Request.Scheme)!;
            await SendMailAsync(user.Email!, "Reset your password", "Reset your password",
                "We received a request to reset your password. Click the button below to choose a new one.", link, "Reset password");
            await _audit.LogAsync("PasswordResetRequested", user.Id, user.Email);
            if (ShowDevLinks) TempData["DevLink"] = link;
        }
        return RedirectToAction(nameof(ForgotPasswordConfirmation));
    }

    [HttpGet]
    public IActionResult ForgotPasswordConfirmation()
    {
        ViewBag.DevLink = TempData["DevLink"] as string;
        return View();
    }

    [HttpGet]
    public IActionResult ResetPassword(string? code, string? email)
    {
        if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(email)) return RedirectToAction(nameof(ForgotPassword));
        return View(new ResetPasswordViewModel { Code = code, Email = email });
    }

    [HttpPost, EnableRateLimiting("auth")]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var user = await _users.FindByEmailAsync(vm.Email);
        if (user == null || !user.IsActive) return RedirectToAction(nameof(ResetPasswordConfirmation));   // do not reveal

        IdentityResult result;
        try
        {
            var token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(vm.Code));
            result = await _users.ResetPasswordAsync(user, token, vm.Password);
        }
        catch (FormatException)
        {
            result = IdentityResult.Failed(new IdentityError { Description = "This reset link is invalid. Please request a new one." });
        }

        if (result.Succeeded)
        {
            await _audit.LogAsync("PasswordReset", user.Id, user.Email);
            return RedirectToAction(nameof(ResetPasswordConfirmation));
        }
        await _audit.LogAsync("PasswordResetFailed", user.Id, user.Email, success: false);
        foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e.Description);
        return View(vm);
    }

    [HttpGet]
    public IActionResult ResetPasswordConfirmation() => View();

    // =================================================================== Logout / access denied
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await _audit.LogAsync("Logout", _users.GetUserId(User), User.Identity?.Name);
        await _signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();

    // =================================================================== helpers
    private async Task<IActionResult> RedirectAfterLoginAsync(ApplicationUser? user, string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        if (user != null && await _users.IsInRoleAsync(user, DbSeeder.AdminRole))
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        return RedirectToAction("Index", "Member");
    }

    private async Task SendConfirmationEmailAsync(ApplicationUser user)
    {
        var token = await _users.GenerateEmailConfirmationTokenAsync(user);
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var link = Url.Action(nameof(ConfirmEmail), "Account", new { userId = user.Id, code }, Request.Scheme)!;
        await SendMailAsync(user.Email!, "Confirm your e-mail", "Confirm your e-mail address",
            "Welcome to Give-AID! Please confirm your e-mail address to activate your account.", link, "Confirm e-mail");
        if (ShowDevLinks) TempData["DevLink"] = link;
    }

    private async Task SendMailAsync(string to, string subject, string heading, string intro, string link, string button)
    {
        var site = await _settings.GetAsync("SiteName", "Give-AID");
        var enc = HtmlEncoder.Default;
        var body = "<div style='font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:auto'>"
            + "<h2 style='color:#0F4C81'>" + enc.Encode(site) + "</h2>"
            + "<h3>" + enc.Encode(heading) + "</h3><p>" + enc.Encode(intro) + "</p>"
            + "<p><a href='" + enc.Encode(link) + "' style='background:#10B981;color:#fff;padding:10px 18px;border-radius:6px;text-decoration:none'>" + enc.Encode(button) + "</a></p>"
            + "<p style='color:#777;font-size:12px'>If you did not request this, you can ignore this e-mail. The link expires in 2 hours.</p></div>";
        await _email.SendAsync(to, subject, body);
    }
}
