using System.ComponentModel.DataAnnotations;
using System.Text.Encodings.Web;
using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Controllers;

/// <summary>"My Account" area for registered users: dashboard, profile, donations, invitations, queries.</summary>
[Authorize]
public class MemberController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly IEmailService _email;
    private readonly ISiteSettingsService _settings;
    private readonly IAuditService _audit;

    public MemberController(ApplicationDbContext db, UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn,
        IEmailService email, ISiteSettingsService settings, IAuditService audit)
    {
        _db = db; _users = users; _signIn = signIn; _email = email; _settings = settings; _audit = audit;
    }

    /// <summary>Dashboard with totals and the latest donations.</summary>
    public async Task<IActionResult> Index()
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return Challenge();
        var uid = user.Id;
        var vm = new MemberDashboardViewModel
        {
            User = user,
            TotalDonated = await _db.Donations.Where(d => d.UserId == uid && d.Status == "Success").SumAsync(d => (decimal?)d.Amount) ?? 0m,
            DonationCount = await _db.Donations.CountAsync(d => d.UserId == uid),
            QueryCount = await _db.Queries.CountAsync(q => q.UserId == uid),
            InterestCount = await _db.ProgrammeInterests.CountAsync(i => i.UserId == uid),
            InvitationCount = await _db.Invitations.CountAsync(i => i.UserId == uid),
            RecentDonations = await _db.Donations.AsNoTracking().Include(d => d.Cause)
                .Where(d => d.UserId == uid).OrderByDescending(d => d.DonatedOn).Take(5).ToListAsync()
        };
        return View(vm);
    }

    // ------------------------------------------------------------------ Profile
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var u = await _users.GetUserAsync(User);
        if (u == null) return Challenge();
        return View(new ProfileViewModel
        {
            FullName = u.FullName, Email = u.Email ?? "", Phone = u.PhoneNumber ?? "", City = u.City ?? "",
            Profession = u.Profession ?? "", Organization = u.Organization, DateOfBirth = u.DateOfBirth
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel vm)
    {
        var u = await _users.GetUserAsync(User);
        if (u == null) return Challenge();
        vm.Email = u.Email ?? "";
        if (!ModelState.IsValid) return View(vm);

        u.FullName = vm.FullName.Trim(); u.PhoneNumber = vm.Phone; u.City = vm.City;
        u.Profession = vm.Profession; u.Organization = vm.Organization; u.DateOfBirth = vm.DateOfBirth;
        var r = await _users.UpdateAsync(u);
        if (!r.Succeeded)
        {
            foreach (var e in r.Errors) ModelState.AddModelError(string.Empty, e.Description);
            return View(vm);
        }
        await _signIn.RefreshSignInAsync(u);   // refresh the name shown in the navbar
        TempData["Success"] = "Your profile has been updated.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var u = await _users.GetUserAsync(User);
        if (u == null) return Challenge();
        var r = await _users.ChangePasswordAsync(u, vm.CurrentPassword, vm.NewPassword);
        if (!r.Succeeded)
        {
            foreach (var e in r.Errors) ModelState.AddModelError(string.Empty, e.Description);
            return View(vm);
        }
        await _signIn.RefreshSignInAsync(u);
        await _audit.LogAsync("PasswordChanged", u.Id, u.Email);
        TempData["Success"] = "Your password has been changed.";
        return RedirectToAction(nameof(Index));
    }

    // ------------------------------------------------------------------ Donations
    public async Task<IActionResult> Donations()
    {
        var uid = _users.GetUserId(User);
        var list = await _db.Donations.AsNoTracking().Include(d => d.Cause)
            .Where(d => d.UserId == uid).OrderByDescending(d => d.DonatedOn).ToListAsync();
        return View(list);
    }

    // ------------------------------------------------------------------ Invite friends
    [HttpGet]
    public IActionResult Invite() => View(new InviteViewModel());

    /// <summary>Sends an invitation e-mail to each friend address (max 10 per submission).</summary>
    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("forms")]
    public async Task<IActionResult> Invite(InviteViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var emailAttr = new EmailAddressAttribute();
        var list = vm.Emails.Split(new[] { ',', ';', '\n', '\r', ' ' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(e => e.Trim()).Where(e => e.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        if (list.Count == 0) { ModelState.AddModelError(nameof(vm.Emails), "Enter at least one e-mail address."); return View(vm); }
        if (list.Count > 10) { ModelState.AddModelError(nameof(vm.Emails), "You can invite at most 10 friends at a time."); return View(vm); }
        var bad = list.Where(e => !emailAttr.IsValid(e)).ToList();
        if (bad.Count > 0) { ModelState.AddModelError(nameof(vm.Emails), "Invalid e-mail address: " + string.Join(", ", bad)); return View(vm); }

        var me = await _users.GetUserAsync(User);
        if (me == null) return Challenge();
        var siteName = await _settings.GetAsync("SiteName", "Give-AID");
        var registerUrl = Url.Action("Register", "Account", null, Request.Scheme)!;
        var enc = HtmlEncoder.Default;

        int sent = 0, failed = 0;
        foreach (var addr in list)
        {
            var messageHtml = string.IsNullOrWhiteSpace(vm.Message)
                ? string.Empty
                : "<blockquote style='border-left:4px solid #f59e0b;padding-left:12px;color:#444'>" + enc.Encode(vm.Message) + "</blockquote>";
            var body = "<div style='font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:auto'>"
                + "<h2 style='color:#0f766e'>" + enc.Encode(siteName) + "</h2>"
                + "<p><strong>" + enc.Encode(me.FullName) + "</strong> has invited you to join the cause and help the needy.</p>"
                + messageHtml
                + "<p><a href='" + registerUrl + "' style='background:#0f766e;color:#fff;padding:10px 18px;border-radius:6px;text-decoration:none'>Join " + enc.Encode(siteName) + "</a></p>"
                + "<p style='color:#777;font-size:12px'>If you did not expect this e-mail you can safely ignore it.</p></div>";

            var ok = await _email.SendAsync(addr, $"{me.FullName} invites you to join {siteName}", body);
            _db.Invitations.Add(new Invitation { UserId = me.Id, FriendEmail = addr, Message = vm.Message, Delivered = ok, SentOn = DateTime.Now });
            if (ok) sent++; else failed++;
        }
        await _db.SaveChangesAsync();

        if (sent > 0) TempData["Success"] = $"{sent} invitation(s) sent. Thank you for spreading the word!";
        if (failed > 0) TempData["Error"] = $"{failed} invitation(s) could not be delivered. Check the SMTP settings.";
        return RedirectToAction(nameof(Invite));
    }

    // ------------------------------------------------------------------ Queries
    public async Task<IActionResult> Queries()
    {
        var uid = _users.GetUserId(User);
        var list = await _db.Queries.AsNoTracking().Where(q => q.UserId == uid).OrderByDescending(q => q.CreatedOn).ToListAsync();
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> RaiseQuery()
    {
        var u = await _users.GetUserAsync(User);
        return View(new ContactViewModel { Name = u?.FullName ?? "", Email = u?.Email ?? "" });
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("forms")]
    public async Task<IActionResult> RaiseQuery(ContactViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);
        _db.Queries.Add(new ContactQuery
        {
            UserId = _users.GetUserId(User), Name = vm.Name, Email = vm.Email, Subject = vm.Subject, Message = vm.Message
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Your query has been submitted. We will reply soon.";
        return RedirectToAction(nameof(Queries));
    }

    // ------------------------------------------------------------------ Programme interests
    public async Task<IActionResult> Interests()
    {
        var uid = _users.GetUserId(User);
        var list = await _db.ProgrammeInterests.AsNoTracking().Include(i => i.Programme)
            .Where(i => i.UserId == uid).OrderByDescending(i => i.CreatedOn).ToListAsync();
        return View(list);
    }
}
