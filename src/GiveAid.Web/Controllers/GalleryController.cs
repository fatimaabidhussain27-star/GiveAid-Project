using GiveAid.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Controllers;

/// <summary>Photo gallery of programmes conducted (images uploaded by the admin).</summary>
public class GalleryController : Controller
{
    private readonly ApplicationDbContext _db;
    public GalleryController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
        => View(await _db.GalleryImages.AsNoTracking().Include(g => g.Programme).OrderByDescending(g => g.UploadedOn).ToListAsync());
}
