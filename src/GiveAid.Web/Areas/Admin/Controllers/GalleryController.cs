using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

/// <summary>Add and remove gallery images of the programmes conducted.</summary>
public class GalleryController : AdminBaseController
{
    private readonly ApplicationDbContext _db;
    private readonly IFileStorage _files;
    public GalleryController(ApplicationDbContext db, IFileStorage files) { _db = db; _files = files; }

    public async Task<IActionResult> Index()
    {
        await LoadProgrammesAsync();
        return View(await _db.GalleryImages.AsNoTracking().Include(g => g.Programme).OrderByDescending(g => g.UploadedOn).ToListAsync());
    }

    /// <summary>Uploads one or more images (all share the same title prefix / programme).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(string title, int? programmeId, List<IFormFile> images)
    {
        if (string.IsNullOrWhiteSpace(title)) { TempData["Error"] = "Please enter a title."; return RedirectToAction(nameof(Index)); }
        if (images == null || images.Count == 0 || images.All(i => i.Length == 0)) { TempData["Error"] = "Please choose at least one image."; return RedirectToAction(nameof(Index)); }

        int saved = 0; string? lastError = null;
        foreach (var img in images.Where(i => i.Length > 0))
        {
            var (path, error) = await _files.SaveImageAsync(img, "gallery");
            if (error != null) { lastError = $"{img.FileName}: {error}"; continue; }
            var t = title.Trim();
            _db.GalleryImages.Add(new GalleryImage
            {
                Title = images.Count > 1 ? $"{t} ({saved + 1})" : t,
                ImagePath = path!, ProgrammeId = programmeId, UploadedOn = DateTime.Now
            });
            saved++;
        }
        await _db.SaveChangesAsync();
        if (saved > 0) TempData["Success"] = $"{saved} image(s) uploaded.";
        if (lastError != null) TempData["Error"] = lastError;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var e = await _db.GalleryImages.FindAsync(id);
        if (e == null) return NotFound();
        _files.Delete(e.ImagePath);
        _db.GalleryImages.Remove(e);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Image deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadProgrammesAsync()
        => ViewBag.Programmes = new SelectList(await _db.Programmes.AsNoTracking().OrderBy(p => p.Title).ToListAsync(), "Id", "Title");
}
