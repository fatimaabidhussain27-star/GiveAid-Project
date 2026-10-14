using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

/// <summary>Manage "Our Partners" (companies with logos).</summary>
public class PartnersController : AdminBaseController
{
    private readonly ApplicationDbContext _db;
    private readonly IFileStorage _files;
    public PartnersController(ApplicationDbContext db, IFileStorage files) { _db = db; _files = files; }

    public async Task<IActionResult> Index()
        => View(await _db.Partners.AsNoTracking().OrderBy(p => p.SortOrder).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> Create()
        => View("Form", new Partner { SortOrder = (await _db.Partners.MaxAsync(p => (int?)p.SortOrder) ?? 0) + 1 });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Description,WebsiteUrl,SortOrder,IsActive")] Partner model, IFormFile? logo)
    {
        if (!ModelState.IsValid) return View("Form", model);
        if (logo != null && logo.Length > 0)
        {
            var (path, error) = await _files.SaveImageAsync(logo, "partners");
            if (error != null) { ModelState.AddModelError(string.Empty, error); return View("Form", model); }
            model.LogoPath = path;
        }
        _db.Partners.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Partner added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var e = await _db.Partners.FindAsync(id);
        return e == null ? NotFound() : View("Form", e);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, IFormFile? logo)
    {
        var e = await _db.Partners.FindAsync(id);
        if (e == null) return NotFound();
        if (!await TryUpdateModelAsync(e, "", x => x.Name, x => x.Description, x => x.WebsiteUrl, x => x.SortOrder, x => x.IsActive))
            return View("Form", e);

        if (logo != null && logo.Length > 0)
        {
            var (path, error) = await _files.SaveImageAsync(logo, "partners");
            if (error != null) { ModelState.AddModelError(string.Empty, error); return View("Form", e); }
            _files.Delete(e.LogoPath);
            e.LogoPath = path;
        }
        await _db.SaveChangesAsync();
        TempData["Success"] = "Partner updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var e = await _db.Partners.FindAsync(id);
        if (e == null) return NotFound();
        _files.Delete(e.LogoPath);
        _db.Partners.Remove(e);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Partner deleted.";
        return RedirectToAction(nameof(Index));
    }
}
