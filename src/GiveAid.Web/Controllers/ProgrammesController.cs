using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Controllers;

/// <summary>Public list of NGO programmes (Education, Health Care, Privileged Children) + "I'm interested".</summary>
public class ProgrammesController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public ProgrammesController(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db; _users = users;
    }

    public async Task<IActionResult> Index(string? category)
    {
        var q = _db.Programmes.AsNoTracking().Include(p => p.Ngo).Where(p => p.IsActive);
        if (!string.IsNullOrWhiteSpace(category)) q = q.Where(p => p.Category == category);
        ViewBag.Category = category;
        return View(await q.OrderBy(p => p.StartDate).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var p = await _db.Programmes.AsNoTracking().Include(x => x.Ngo).FirstOrDefaultAsync(x => x.Id == id && x.IsActive);
        if (p == null) return NotFound();

        var uid = _users.GetUserId(User);
        ViewBag.AlreadyInterested = uid != null && await _db.ProgrammeInterests.AnyAsync(i => i.ProgrammeId == id && i.UserId == uid);
        ViewBag.InterestCount = await _db.ProgrammeInterests.CountAsync(i => i.ProgrammeId == id);
        return View(p);
    }

    /// <summary>A logged-in member registers interest in taking part in a programme.</summary>
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Interest(InterestViewModel vm)
    {
        var p = await _db.Programmes.FirstOrDefaultAsync(x => x.Id == vm.ProgrammeId && x.IsActive);
        if (p == null) return NotFound();

        var uid = _users.GetUserId(User)!;
        if (await _db.ProgrammeInterests.AnyAsync(i => i.ProgrammeId == p.Id && i.UserId == uid))
        {
            TempData["Error"] = "You have already shown interest in this programme.";
        }
        else
        {
            _db.ProgrammeInterests.Add(new ProgrammeInterest { ProgrammeId = p.Id, UserId = uid, Message = vm.Message });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Thank you! Your interest has been sent to the programme team.";
        }
        return RedirectToAction(nameof(Details), new { id = p.Id });
    }
}
