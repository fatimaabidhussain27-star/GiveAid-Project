using System.Diagnostics;
using GiveAid.Web.Data;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Controllers;

/// <summary>Home page, error pages.</summary>
public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;
    public HomeController(ApplicationDbContext db) => _db = db;

    /// <summary>Landing page: hero + donation widget, causes, programmes, partners, gallery.</summary>
    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;
        var vm = new HomeViewModel
        {
            Causes = await _db.Causes.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.SortOrder).ToListAsync(),
            AmountOptions = await _db.AmountOptions.AsNoTracking().Where(a => a.IsActive).OrderBy(a => a.SortOrder).ToListAsync(),
            UpcomingProgrammes = await _db.Programmes.AsNoTracking().Include(p => p.Ngo)
                .Where(p => p.IsActive && ((p.EndDate ?? p.StartDate) >= today))
                .OrderBy(p => p.StartDate).Take(3).ToListAsync(),
            Partners = await _db.Partners.AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.SortOrder).Take(8).ToListAsync(),
            Gallery = await _db.GalleryImages.AsNoTracking().OrderByDescending(g => g.UploadedOn).Take(6).ToListAsync(),
            AboutPages = await _db.AboutPages.AsNoTracking().Where(a => a.IsActive).OrderBy(a => a.SortOrder).Take(4).ToListAsync(),
            TotalRaised = await _db.Donations.Where(d => d.Status == "Success").SumAsync(d => (decimal?)d.Amount) ?? 0m,
            DonationCount = await _db.Donations.CountAsync(d => d.Status == "Success"),
            DonorCount = await _db.Donations.Where(d => d.Status == "Success").Select(d => d.UserId).Distinct().CountAsync(),
            NgoCount = await _db.Ngos.CountAsync(n => n.IsActive),
            ProgrammeCount = await _db.Programmes.CountAsync(p => p.IsActive)
        };
        return View(vm);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });

    /// <summary>Friendly 404 / 403 / other status code page.</summary>
    public IActionResult StatusPage(int code)
    {
        Response.StatusCode = code;
        ViewBag.Code = code;
        return View();
    }
}
