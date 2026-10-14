using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

/// <summary>View all registered members; activate / deactivate accounts.</summary>
public class MembersController : AdminBaseController
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public MembersController(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db; _users = users;
    }

    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        var adminRoleId = await _db.Roles.Where(r => r.Name == DbSeeder.AdminRole).Select(r => r.Id).FirstOrDefaultAsync();
        var query = _db.Users.AsNoTracking().Where(u => !_db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == adminRoleId));
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(u => u.FullName.Contains(q) || (u.Email ?? "").Contains(q) || (u.City ?? "").Contains(q) || (u.Profession ?? "").Contains(q));
        ViewBag.Q = q;
        return View(await PagedResult<ApplicationUser>.CreateAsync(query.OrderByDescending(u => u.RegisteredOn), page, 15));
    }

    public async Task<IActionResult> Details(string id)
    {
        var u = await _db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (u == null) return NotFound();
        ViewBag.Donations = await _db.Donations.AsNoTracking().Include(d => d.Cause)
            .Where(d => d.UserId == id).OrderByDescending(d => d.DonatedOn).ToListAsync();
        ViewBag.Invitations = await _db.Invitations.AsNoTracking().Where(i => i.UserId == id).OrderByDescending(i => i.SentOn).ToListAsync();
        return View(u);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(string id)
    {
        var u = await _users.FindByIdAsync(id);
        if (u == null) return NotFound();
        if (await _users.IsInRoleAsync(u, DbSeeder.AdminRole)) { TempData["Error"] = "Administrator accounts cannot be deactivated here."; return RedirectToAction(nameof(Index)); }
        u.IsActive = !u.IsActive;
        await _users.UpdateAsync(u);
        await AuditAsync(u.IsActive ? "AdminActivateMember" : "AdminDeactivateMember", u.Email);
        TempData["Success"] = u.IsActive ? "Member activated." : "Member deactivated. They can no longer log in.";
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Edit form for a member's profile (admin accounts cannot be edited here).</summary>
    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var u = await _users.FindByIdAsync(id);
        if (u == null) return NotFound();
        if (await _users.IsInRoleAsync(u, DbSeeder.AdminRole)) { TempData["Error"] = "Administrator accounts cannot be edited here."; return RedirectToAction(nameof(Index)); }
        return View(new MemberEditViewModel
        {
            Id = u.Id, FullName = u.FullName, Email = u.Email ?? "", Phone = u.PhoneNumber, City = u.City,
            Profession = u.Profession, Organization = u.Organization, DateOfBirth = u.DateOfBirth, IsActive = u.IsActive
        });
    }

    /// <summary>Saves profile changes, optional e-mail change and optional password reset.</summary>
    [HttpPost, ActionName("Edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPost(MemberEditViewModel vm)
    {
        var u = await _users.FindByIdAsync(vm.Id);
        if (u == null) return NotFound();
        if (await _users.IsInRoleAsync(u, DbSeeder.AdminRole)) { TempData["Error"] = "Administrator accounts cannot be edited here."; return RedirectToAction(nameof(Index)); }
        if (!ModelState.IsValid) return View(vm);

        // E-mail must stay unique.
        var other = await _users.FindByEmailAsync(vm.Email);
        if (other != null && other.Id != u.Id)
        {
            ModelState.AddModelError(nameof(vm.Email), "Another account already uses this e-mail.");
            return View(vm);
        }

        u.FullName = vm.FullName.Trim(); u.PhoneNumber = vm.Phone; u.City = vm.City;
        u.Profession = vm.Profession; u.Organization = vm.Organization; u.DateOfBirth = vm.DateOfBirth; u.IsActive = vm.IsActive;

        var results = new List<IdentityResult> { await _users.UpdateAsync(u) };
        if (!string.Equals(u.Email, vm.Email, StringComparison.OrdinalIgnoreCase))
        {
            results.Add(await _users.SetEmailAsync(u, vm.Email));
            results.Add(await _users.SetUserNameAsync(u, vm.Email));
        }
        if (!string.IsNullOrEmpty(vm.NewPassword))
        {
            var token = await _users.GeneratePasswordResetTokenAsync(u);
            results.Add(await _users.ResetPasswordAsync(u, token, vm.NewPassword));
        }

        var errors = results.Where(r => !r.Succeeded).SelectMany(r => r.Errors).ToList();
        if (errors.Count > 0)
        {
            foreach (var e in errors) ModelState.AddModelError(string.Empty, e.Description);
            return View(vm);
        }
        await AuditAsync("AdminEditMember", $"{u.Email} (active: {u.IsActive}, password reset: {!string.IsNullOrEmpty(vm.NewPassword)})");
        TempData["Success"] = $"Member {u.FullName} updated.";
        return RedirectToAction(nameof(Details), new { id = u.Id });
    }

    /// <summary>
    /// Permanently deletes a member together with their donations, programme interests and invitations.
    /// Queries they raised are kept (the link to the member is cleared). Runs in one transaction.
    /// </summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var u = await _users.FindByIdAsync(id);
        if (u == null) return NotFound();
        if (await _users.IsInRoleAsync(u, DbSeeder.AdminRole)) { TempData["Error"] = "Administrator accounts cannot be deleted."; return RedirectToAction(nameof(Index)); }
        if (u.Id == _users.GetUserId(User)) { TempData["Error"] = "You cannot delete your own account."; return RedirectToAction(nameof(Index)); }

        await using var tx = await _db.Database.BeginTransactionAsync();
        await _db.Donations.Where(d => d.UserId == id).ExecuteDeleteAsync();
        await _db.ProgrammeInterests.Where(i => i.UserId == id).ExecuteDeleteAsync();
        await _db.Invitations.Where(i => i.UserId == id).ExecuteDeleteAsync();
        await _db.Queries.Where(q => q.UserId == id).ExecuteUpdateAsync(set => set.SetProperty(q => q.UserId, (string?)null));
        var result = await _users.DeleteAsync(u);
        if (!result.Succeeded)
        {
            await tx.RollbackAsync();
            TempData["Error"] = "Could not delete the member: " + string.Join("; ", result.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Details), new { id });
        }
        await tx.CommitAsync();
        await AuditAsync("AdminDeleteMember", u.Email);
        TempData["Success"] = $"Member {u.FullName} and all their donations were deleted.";
        return RedirectToAction(nameof(Index));
    }
}
