using GiveAid.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Controllers;

/// <summary>"Our Partners": companies associated with the organisation, shown with logos.</summary>
public class PartnersController : Controller
{
    private readonly ApplicationDbContext _db;
    public PartnersController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
        => View(await _db.Partners.AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.SortOrder).ToListAsync());
}
