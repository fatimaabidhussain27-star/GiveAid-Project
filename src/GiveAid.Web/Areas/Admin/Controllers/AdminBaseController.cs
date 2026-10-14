using System.Security.Claims;
using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GiveAid.Web.Areas.Admin.Controllers;

/// <summary>
/// Base class: every Admin Panel controller is reachable only by signed-in administrators with the Admin role.
/// Unauthenticated users are redirected to login; authenticated non-admins are redirected to access denied page.
/// When switched on in appsettings.json (Security:RequireTwoFactorForAdmins), two-factor authentication is also required.
/// </summary>
[Area("Admin")]
[Authorize(Roles = "Admin")]
public abstract class AdminBaseController : Controller
{
    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // Optional policy (appsettings.json: Security:RequireTwoFactorForAdmins). The flag lives in the login cookie - no DB query.
        var config = HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        if (config.GetValue("Security:RequireTwoFactorForAdmins", false) && !User.HasClaim("tfa", "1"))
        {
            TempData["Error"] = "For your security, administrators must turn on two-factor authentication before using the Admin Panel.";
            context.Result = RedirectToAction("EnableAuthenticator", "Security", new { area = "" });
            return;
        }
        await next();
    }

    /// <summary>Writes an admin action (edit, delete, settings change ...) to the audit log.</summary>
    protected Task AuditAsync(string action, string? details = null, bool success = true)
        => HttpContext.RequestServices.GetRequiredService<IAuditService>()
            .LogAsync(action, User.FindFirstValue(ClaimTypes.NameIdentifier), User.Identity?.Name, details, success);
}
