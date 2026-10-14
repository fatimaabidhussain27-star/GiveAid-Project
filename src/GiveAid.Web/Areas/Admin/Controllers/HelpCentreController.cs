using GiveAid.Web.Data;
using GiveAid.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

/// <summary>Manage the Help Centre questions and answers.</summary>
public class HelpCentreController : AdminBaseController
{
    private readonly ApplicationDbContext _db;
    public HelpCentreController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
        => View(await _db.HelpItems.AsNoTracking().OrderBy(h => h.SortOrder).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> Create()
        => View("Form", new HelpCentreItem { SortOrder = (await _db.HelpItems.MaxAsync(h => (int?)h.SortOrder) ?? 0) + 1 });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Question,Answer,Category,SortOrder,IsActive")] HelpCentreItem model)
    {
        if (!ModelState.IsValid) return View("Form", model);
        _db.HelpItems.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Help item added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var e = await _db.HelpItems.FindAsync(id);
        return e == null ? NotFound() : View("Form", e);
    }

    [HttpPost, ActionName("Edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPost(int id)
    {
        var e = await _db.HelpItems.FindAsync(id);
        if (e == null) return NotFound();
        if (await TryUpdateModelAsync(e, "", x => x.Question, x => x.Answer, x => x.Category, x => x.SortOrder, x => x.IsActive))
        {
            await _db.SaveChangesAsync();
            TempData["Success"] = "Help item updated.";
            return RedirectToAction(nameof(Index));
        }
        return View("Form", e);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var e = await _db.HelpItems.FindAsync(id);
        if (e == null) return NotFound();
        _db.HelpItems.Remove(e);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Help item deleted.";
        return RedirectToAction(nameof(Index));
    }
}
