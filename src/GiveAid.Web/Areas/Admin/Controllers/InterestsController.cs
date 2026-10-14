using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

/// <summary>Members who expressed interest in taking part in upcoming programmes.</summary>
public class InterestsController : AdminBaseController
{
    private readonly ApplicationDbContext _db;
    public InterestsController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(int? programmeId, int page = 1)
    {
        var q = _db.ProgrammeInterests.AsNoTracking().Include(i => i.Programme).Include(i => i.User).AsQueryable();
        if (programmeId != null) q = q.Where(i => i.ProgrammeId == programmeId);
        ViewBag.Programmes = new SelectList(await _db.Programmes.AsNoTracking().OrderBy(p => p.Title).ToListAsync(), "Id", "Title", programmeId);
        return View(await PagedResult<ProgrammeInterest>.CreateAsync(q.OrderByDescending(i => i.CreatedOn), page, 15));
    }
}
