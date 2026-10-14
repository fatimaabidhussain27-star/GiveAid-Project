using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

/// <summary>Add and maintain the details of associated NGOs.</summary>
public class NgosController : AdminBaseController
{
    private readonly ApplicationDbContext _db;
    private readonly IFileStorage _files;
    public NgosController(ApplicationDbContext db, IFileStorage files) { _db = db; _files = files; }

    public async Task<IActionResult> Index()
        => View(await _db.Ngos.AsNoTracking().Include(n => n.Programmes).OrderBy(n => n.Name).ToListAsync());

    [HttpGet]
    public IActionResult Create() => View("Form", new Ngo());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,FocusArea,Description,Address,City,Phone,Email,WebsiteUrl,IsActive")] Ngo model, IFormFile? logo)
    {
        if (!ModelState.IsValid) return View("Form", model);
        if (logo != null && logo.Length > 0)
        {
            var (path, error) = await _files.SaveImageAsync(logo, "ngos");
            if (error != null) { ModelState.AddModelError(string.Empty, error); return View("Form", model); }
            model.LogoPath = path;
        }
        model.AddedOn = DateTime.Now;
        _db.Ngos.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = "NGO added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var e = await _db.Ngos.FindAsync(id);
        return e == null ? NotFound() : View("Form", e);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, IFormFile? logo)
    {
        var e = await _db.Ngos.FindAsync(id);
        if (e == null) return NotFound();
        if (!await TryUpdateModelAsync(e, "", x => x.Name, x => x.FocusArea, x => x.Description, x => x.Address, x => x.City,
                x => x.Phone, x => x.Email, x => x.WebsiteUrl, x => x.IsActive))
            return View("Form", e);

        if (logo != null && logo.Length > 0)
        {
            var (path, error) = await _files.SaveImageAsync(logo, "ngos");
            if (error != null) { ModelState.AddModelError(string.Empty, error); return View("Form", e); }
            _files.Delete(e.LogoPath);
            e.LogoPath = path;
        }
        await _db.SaveChangesAsync();
        TempData["Success"] = "NGO updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var e = await _db.Ngos.FindAsync(id);
        if (e == null) return NotFound();
        _files.Delete(e.LogoPath);
        _db.Ngos.Remove(e);           // programmes keep existing (FK set to null)
        await _db.SaveChangesAsync();
        TempData["Success"] = "NGO deleted.";
        return RedirectToAction(nameof(Index));
    }
}
