using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

/// <summary>Manage programmes (Education, Health Care, Privileged Children) conducted by the NGOs.</summary>
public class ProgrammesController : AdminBaseController
{
    private readonly ApplicationDbContext _db;
    private readonly IFileStorage _files;
    public ProgrammesController(ApplicationDbContext db, IFileStorage files) { _db = db; _files = files; }

    public async Task<IActionResult> Index()
        => View(await _db.Programmes.AsNoTracking().Include(p => p.Ngo).Include(p => p.Interests)
            .OrderByDescending(p => p.StartDate).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadListsAsync();
        return View("Form", new Programme());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Title,Category,Summary,Description,Location,StartDate,EndDate,NgoId,IsActive")] Programme model, IFormFile? image)
    {
        Validate(model);
        if (!ModelState.IsValid) { await LoadListsAsync(); return View("Form", model); }
        if (image != null && image.Length > 0)
        {
            var (path, error) = await _files.SaveImageAsync(image, "programmes");
            if (error != null) { ModelState.AddModelError(string.Empty, error); await LoadListsAsync(); return View("Form", model); }
            model.ImagePath = path;
        }
        _db.Programmes.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Programme added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var e = await _db.Programmes.FindAsync(id);
        if (e == null) return NotFound();
        await LoadListsAsync();
        return View("Form", e);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, IFormFile? image)
    {
        var e = await _db.Programmes.FindAsync(id);
        if (e == null) return NotFound();
        var ok = await TryUpdateModelAsync(e, "", x => x.Title, x => x.Category, x => x.Summary, x => x.Description,
            x => x.Location, x => x.StartDate, x => x.EndDate, x => x.NgoId, x => x.IsActive);
        if (ok) Validate(e);
        if (!ok || !ModelState.IsValid) { await LoadListsAsync(); return View("Form", e); }

        if (image != null && image.Length > 0)
        {
            var (path, error) = await _files.SaveImageAsync(image, "programmes");
            if (error != null) { ModelState.AddModelError(string.Empty, error); await LoadListsAsync(); return View("Form", e); }
            _files.Delete(e.ImagePath);
            e.ImagePath = path;
        }
        await _db.SaveChangesAsync();
        TempData["Success"] = "Programme updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var e = await _db.Programmes.FindAsync(id);
        if (e == null) return NotFound();
        _files.Delete(e.ImagePath);
        _db.Programmes.Remove(e);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Programme deleted.";
        return RedirectToAction(nameof(Index));
    }

    private void Validate(Programme p)
    {
        if (!ProgrammeCategories.All.Contains(p.Category))
            ModelState.AddModelError(nameof(p.Category), "Choose a valid category.");
        if (p.EndDate != null && p.EndDate < p.StartDate)
            ModelState.AddModelError(nameof(p.EndDate), "End date cannot be before the start date.");
    }

    private async Task LoadListsAsync()
    {
        ViewBag.Ngos = new SelectList(await _db.Ngos.AsNoTracking().OrderBy(n => n.Name).ToListAsync(), "Id", "Name");
        ViewBag.Categories = new SelectList(ProgrammeCategories.All);
    }
}
