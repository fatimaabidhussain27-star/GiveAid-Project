using System.Text;
using System.Text.Encodings.Web;
using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace GiveAid.Web.Controllers;

/// <summary>Security centre for the logged-in member: two-factor authentication, recovery codes, sign out other devices.</summary>
[Authorize]
public class SecurityController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly IAuditService _audit;
    private readonly IConfiguration _config;

    public SecurityController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, IAuditService audit, IConfiguration config)
    {
        _users = users; _signIn = signIn; _audit = audit; _config = config;
    }

    private bool AdminsNeedTwoFactor => _config.GetValue("Security:RequireTwoFactorForAdmins", false);

    public async Task<IActionResult> Index()
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return Challenge();
        var isAdmin = await _users.IsInRoleAsync(user, DbSeeder.AdminRole);
        return View(new SecurityIndexViewModel
        {
            Email = user.Email ?? string.Empty,
            TwoFactorEnabled = await _users.GetTwoFactorEnabledAsync(user),
            RecoveryCodesLeft = await _users.CountRecoveryCodesAsync(user),
            IsAdmin = isAdmin,
            TwoFactorRequired = isAdmin && AdminsNeedTwoFactor
        });
    }

    // ------------------------------------------------------------------ Enable authenticator app
    [HttpGet]
    public async Task<IActionResult> EnableAuthenticator()
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return Challenge();
        var vm = new EnableAuthenticatorViewModel();
        await LoadKeyAsync(user, vm);
        return View(vm);
    }

    /// <summary>Verifies the 6-digit code from the app, switches 2FA on and creates recovery codes.</summary>
    [HttpPost]
    public async Task<IActionResult> EnableAuthenticator(EnableAuthenticatorViewModel vm)
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return Challenge();

        if (!ModelState.IsValid) { await LoadKeyAsync(user, vm); return View(vm); }

        var code = vm.Code.Replace(" ", string.Empty).Replace("-", string.Empty);
        var valid = await _users.VerifyTwoFactorTokenAsync(user, _users.Options.Tokens.AuthenticatorTokenProvider, code);
        if (!valid)
        {
            ModelState.AddModelError(nameof(vm.Code), "Verification code is invalid. Check the time on your phone and try again.");
            await LoadKeyAsync(user, vm);
            return View(vm);
        }

        await _users.SetTwoFactorEnabledAsync(user, true);
        await _signIn.RefreshSignInAsync(user);   // security stamp changed - keep this browser signed in
        await _audit.LogAsync("TwoFactorEnabled", user.Id, user.Email);
        TempData["Success"] = "Two-factor authentication is now ON.";

        if (await _users.CountRecoveryCodesAsync(user) == 0)
        {
            var codes = await _users.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
            TempData["RecoveryCodes"] = string.Join(",", codes ?? Array.Empty<string>());
            return RedirectToAction(nameof(ShowRecoveryCodes));
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult ShowRecoveryCodes()
    {
        var raw = TempData["RecoveryCodes"] as string;
        if (string.IsNullOrEmpty(raw)) return RedirectToAction(nameof(Index));
        return View(raw.Split(',', StringSplitOptions.RemoveEmptyEntries));
    }

    [HttpPost]
    public async Task<IActionResult> ResetRecoveryCodes()
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return Challenge();
        if (!await _users.GetTwoFactorEnabledAsync(user)) { TempData["Error"] = "Turn on two-factor authentication first."; return RedirectToAction(nameof(Index)); }

        var codes = await _users.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
        await _audit.LogAsync("RecoveryCodesRegenerated", user.Id, user.Email);
        TempData["RecoveryCodes"] = string.Join(",", codes ?? Array.Empty<string>());
        return RedirectToAction(nameof(ShowRecoveryCodes));
    }

    /// <summary>Turns 2FA off (not allowed for administrators while the policy requires it).</summary>
    [HttpPost]
    public async Task<IActionResult> Disable2fa()
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return Challenge();

        if (AdminsNeedTwoFactor && await _users.IsInRoleAsync(user, DbSeeder.AdminRole))
        {
            TempData["Error"] = "Administrators must keep two-factor authentication enabled.";
            return RedirectToAction(nameof(Index));
        }

        await _users.SetTwoFactorEnabledAsync(user, false);
        await _users.ResetAuthenticatorKeyAsync(user);
        await _signIn.RefreshSignInAsync(user);
        await _audit.LogAsync("TwoFactorDisabled", user.Id, user.Email);
        TempData["Success"] = "Two-factor authentication has been turned off.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Invalidates every other session of this account; the current browser stays signed in.</summary>
    [HttpPost]
    public async Task<IActionResult> SignOutOtherDevices()
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return Challenge();
        await _users.UpdateSecurityStampAsync(user);
        await _signIn.RefreshSignInAsync(user);
        await _audit.LogAsync("SignOutOtherDevices", user.Id, user.Email);
        TempData["Success"] = "All other devices will be signed out within a minute.";
        return RedirectToAction(nameof(Index));
    }

    // ------------------------------------------------------------------ helpers
    private async Task LoadKeyAsync(ApplicationUser user, EnableAuthenticatorViewModel vm)
    {
        var key = await _users.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrEmpty(key))
        {
            await _users.ResetAuthenticatorKeyAsync(user);
            await _signIn.RefreshSignInAsync(user);   // resetting the key changes the security stamp
            key = await _users.GetAuthenticatorKeyAsync(user);
        }
        key ??= string.Empty;
        vm.SharedKey = FormatKey(key);

        var issuer = UrlEncoder.Default.Encode("Give-AID");
        var account = UrlEncoder.Default.Encode(user.Email ?? user.UserName ?? "member");
        vm.AuthenticatorUri = $"otpauth://totp/{issuer}:{account}?secret={key}&issuer={issuer}&digits=6";
    }

    private static string FormatKey(string key)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < key.Length; i += 4)
        {
            sb.Append(key.AsSpan(i, Math.Min(4, key.Length - i)));
            if (i + 4 < key.Length) sb.Append(' ');
        }
        return sb.ToString().ToLowerInvariant();
    }
}
