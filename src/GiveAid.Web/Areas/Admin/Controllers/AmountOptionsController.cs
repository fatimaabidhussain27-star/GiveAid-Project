using GiveAid.Web.Data;
using GiveAid.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

/// <summary>Manage the "by amount" ranges offered on the donation form.</summary>
public class AmountOptionsController : AdminBaseController
{
    private readonly ApplicationDbContext _db;
    public AmountOptionsController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
        => View(await _db.AmountOptions.AsNoTracking().OrderBy(a => a.SortOrder).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> Create()
        => View("Form", new DonationAmountOption { SortOrder = (await _db.AmountOptions.MaxAsync(a => (int?)a.SortOrder) ?? 0) + 1 });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Label,MinAmount,MaxAmount,SortOrder,IsActive")] DonationAmountOption model)
    {
        if (model.MaxAmount != null && model.MaxAmount < model.MinAmount)
            ModelState.AddModelError(nameof(model.MaxAmount), "Maximum must be greater than or equal to the minimum.");
        if (!ModelState.IsValid) return View("Form", model);
        _db.AmountOptions.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Amount range added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var e = await _db.AmountOptions.FindAsync(id);
        return e == null ? NotFound() : View("Form", e);
    }

    [HttpPost, ActionName("Edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPost(int id)
    {
        var e = await _db.AmountOptions.FindAsync(id);
        if (e == null) return NotFound();
        if (await TryUpdateModelAsync(e, "", x => x.Label, x => x.MinAmount, x => x.MaxAmount, x => x.SortOrder, x => x.IsActive))
        {
            if (e.MaxAmount != null && e.MaxAmount < e.MinAmount)
            {
                ModelState.AddModelError(nameof(e.MaxAmount), "Maximum must be greater than or equal to the minimum.");
                return View("Form", e);
            }
            await _db.SaveChangesAsync();
            TempData["Success"] = "Amount range updated.";
            return RedirectToAction(nameof(Index));
        }
        return View("Form", e);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var e = await _db.AmountOptions.FindAsync(id);
        if (e == null) return NotFound();
        _db.AmountOptions.Remove(e);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Amount range deleted.";
        return RedirectToAction(nameof(Index));
    }
}
