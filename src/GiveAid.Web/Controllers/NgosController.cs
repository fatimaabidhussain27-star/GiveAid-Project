using GiveAid.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Controllers;

/// <summary>List of the other NGOs associated with Give-AID.</summary>
public class NgosController : Controller
{
    private readonly ApplicationDbContext _db;
    public NgosController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
        => View(await _db.Ngos.AsNoTracking().Include(n => n.Programmes).Where(n => n.IsActive).OrderBy(n => n.Name).ToListAsync());
}
