using GiveAid.Web.Data;
using GiveAid.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

/// <summary>Manage the donation causes (Children, Disabled, Education, ...).</summary>
public class CausesController : AdminBaseController
{
    private readonly ApplicationDbContext _db;
    public CausesController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        ViewBag.Counts = await _db.Donations.GroupBy(d => d.CauseId)
            .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
        return View(await _db.Causes.AsNoTracking().OrderBy(c => c.SortOrder).ThenBy(c => c.Name).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Create()
        => View("Form", new DonationCause { SortOrder = (await _db.Causes.MaxAsync(c => (int?)c.SortOrder) ?? 0) + 1 });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Description,IconClass,SortOrder,IsActive")] DonationCause model)
    {
        if (await _db.Causes.AnyAsync(c => c.Name == model.Name))
            ModelState.AddModelError(nameof(model.Name), "A cause with this name already exists.");
        if (!ModelState.IsValid) return View("Form", model);

        _db.Causes.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Cause added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var e = await _db.Causes.FindAsync(id);
        return e == null ? NotFound() : View("Form", e);
    }

    [HttpPost, ActionName("Edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPost(int id)
    {
        var e = await _db.Causes.FindAsync(id);
        if (e == null) return NotFound();
        if (await TryUpdateModelAsync(e, "", x => x.Name, x => x.Description, x => x.IconClass, x => x.SortOrder, x => x.IsActive))
        {
            if (await _db.Causes.AnyAsync(c => c.Name == e.Name && c.Id != id))
            {
                ModelState.AddModelError(nameof(e.Name), "A cause with this name already exists.");
                return View("Form", e);
            }
            await _db.SaveChangesAsync();
            TempData["Success"] = "Cause updated.";
            return RedirectToAction(nameof(Index));
        }
        return View("Form", e);
    }

    /// <summary>Causes that already have donations are deactivated instead of deleted, to keep the history.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var e = await _db.Causes.FindAsync(id);
        if (e == null) return NotFound();
        if (await _db.Donations.AnyAsync(d => d.CauseId == id))
        {
            e.IsActive = false;
            TempData["Success"] = "This cause has donations, so it was deactivated instead of deleted.";
        }
        else
        {
            _db.Causes.Remove(e);
            TempData["Success"] = "Cause deleted.";
        }
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
