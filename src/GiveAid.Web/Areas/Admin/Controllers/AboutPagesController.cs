using System.Text.RegularExpressions;
using GiveAid.Web.Data;
using GiveAid.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace GiveAid.Web.Areas.Admin.Controllers;

/// <summary>Edit the About us sub pages (What we do, Our mission, Our team, ...).</summary>
public class AboutPagesController : AdminBaseController
{
    private readonly ApplicationDbContext _db;
    private readonly IMemoryCache _cache;
    public AboutPagesController(ApplicationDbContext db, IMemoryCache cache) { _db = db; _cache = cache; }

    public async Task<IActionResult> Index()
        => View(await _db.AboutPages.AsNoTracking().OrderBy(a => a.SortOrder).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> Create()
        => View("Form", new AboutPage { SortOrder = (await _db.AboutPages.MaxAsync(a => (int?)a.SortOrder) ?? 0) + 1 });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Title,Summary,Content,IconClass,SortOrder,IsActive")] AboutPage model)
    {
        // Build a URL friendly slug from the title and make it unique.
        var slug = Regex.Replace((model.Title ?? "").ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
        if (slug.Length == 0) slug = "page";
        var unique = slug; int n = 2;
        while (await _db.AboutPages.AnyAsync(a => a.Slug == unique)) unique = $"{slug}-{n++}";
        model.Slug = unique;
        ModelState.Remove(nameof(model.Slug));

        if (!ModelState.IsValid) return View("Form", model);
        _db.AboutPages.Add(model);
        await _db.SaveChangesAsync();
        _cache.Remove(GiveAid.Web.ViewComponents.NavAboutViewComponent.CacheKey);
        TempData["Success"] = "Page created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var e = await _db.AboutPages.FindAsync(id);
        return e == null ? NotFound() : View("Form", e);
    }

    [HttpPost, ActionName("Edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPost(int id)
    {
        var e = await _db.AboutPages.FindAsync(id);
        if (e == null) return NotFound();
        if (await TryUpdateModelAsync(e, "", x => x.Title, x => x.Summary, x => x.Content, x => x.IconClass, x => x.SortOrder, x => x.IsActive))
        {
            await _db.SaveChangesAsync();
            _cache.Remove(GiveAid.Web.ViewComponents.NavAboutViewComponent.CacheKey);
            TempData["Success"] = "Page updated.";
            return RedirectToAction(nameof(Index));
        }
        return View("Form", e);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var e = await _db.AboutPages.FindAsync(id);
        if (e == null) return NotFound();
        _db.AboutPages.Remove(e);
        await _db.SaveChangesAsync();
        _cache.Remove(GiveAid.Web.ViewComponents.NavAboutViewComponent.CacheKey);
        TempData["Success"] = "Page deleted.";
        return RedirectToAction(nameof(Index));
    }
}
