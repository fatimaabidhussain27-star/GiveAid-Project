using GiveAid.Web.Data;
using GiveAid.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace GiveAid.Web.ViewComponents;

/// <summary>Renders the "About us" dropdown items from the editable About pages (cached 5 minutes).</summary>
public class NavAboutViewComponent : ViewComponent
{
    public const string CacheKey = "nav-about";
    private readonly ApplicationDbContext _db;
    private readonly IMemoryCache _cache;
    public NavAboutViewComponent(ApplicationDbContext db, IMemoryCache cache) { _db = db; _cache = cache; }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var pages = await _cache.GetOrCreateAsync(CacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            return await _db.AboutPages.AsNoTracking().Where(a => a.IsActive).OrderBy(a => a.SortOrder).ToListAsync();
        });
        return View(pages ?? new List<AboutPage>());
    }
}
