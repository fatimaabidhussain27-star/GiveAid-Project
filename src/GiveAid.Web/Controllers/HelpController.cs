using GiveAid.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Controllers;

/// <summary>Help Centre: searchable FAQ managed by the admin.</summary>
public class HelpController : Controller
{
    private readonly ApplicationDbContext _db;
    public HelpController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? q)
    {
        var query = _db.HelpItems.AsNoTracking().Where(h => h.IsActive);
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(h => h.Question.Contains(q) || h.Answer.Contains(q));
        ViewBag.Q = q;
        return View(await query.OrderBy(h => h.SortOrder).ToListAsync());
    }
}
