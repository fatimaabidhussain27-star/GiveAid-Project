using GiveAid.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Controllers;

/// <summary>About us landing page and its admin-editable sub pages.</summary>
public class AboutController : Controller
{
    private readonly ApplicationDbContext _db;
    public AboutController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
        => View(await _db.AboutPages.AsNoTracking().Where(a => a.IsActive).OrderBy(a => a.SortOrder).ToListAsync());

    public async Task<IActionResult> Page(string slug)
    {
        var page = await _db.AboutPages.AsNoTracking().FirstOrDefaultAsync(a => a.Slug == slug && a.IsActive);
        if (page == null) return NotFound();
        ViewBag.All = await _db.AboutPages.AsNoTracking().Where(a => a.IsActive).OrderBy(a => a.SortOrder).ToListAsync();
        return View(page);
    }
}
