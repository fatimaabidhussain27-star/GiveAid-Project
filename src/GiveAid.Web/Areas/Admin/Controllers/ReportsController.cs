using GiveAid.Web.Data;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

/// <summary>Donation and participation reports for a date range.</summary>
public class ReportsController : AdminBaseController
{
    private readonly ApplicationDbContext _db;
    public ReportsController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(DateTime? from, DateTime? to)
    {
        var f = (from ?? DateTime.Today.AddMonths(-6)).Date;
        var t = (to ?? DateTime.Today).Date;
        if (t < f) (f, t) = (t, f);
        var end = t.AddDays(1);

        var q = _db.Donations.AsNoTracking().Where(d => d.Status == "Success" && d.DonatedOn >= f && d.DonatedOn < end);

        var vm = new ReportsViewModel
        {
            From = f, To = t,
            GrandTotal = await q.SumAsync(d => (decimal?)d.Amount) ?? 0m,
            GrandCount = await q.CountAsync(),
            ByCause = await q.GroupBy(d => d.Cause!.Name)
                .Select(g => new ReportRow { Label = g.Key, Count = g.Count(), Total = g.Sum(x => x.Amount) })
                .OrderByDescending(r => r.Total).ToListAsync(),
            ByCardType = await q.GroupBy(d => d.CardType)
                .Select(g => new ReportRow { Label = g.Key, Count = g.Count(), Total = g.Sum(x => x.Amount) })
                .OrderByDescending(r => r.Total).ToListAsync(),
            TopDonors = await q.GroupBy(d => d.User!.FullName)
                .Select(g => new ReportRow { Label = g.Key, Count = g.Count(), Total = g.Sum(x => x.Amount) })
                .OrderByDescending(r => r.Total).Take(10).ToListAsync(),
            ProgrammeInterest = await _db.ProgrammeInterests.AsNoTracking()
                .GroupBy(i => i.Programme!.Title)
                .Select(g => new ReportRow { Label = g.Key, Count = g.Count(), Total = 0 })
                .OrderByDescending(r => r.Count).ToListAsync()
        };

        var monthly = await q.GroupBy(d => new { d.DonatedOn.Year, d.DonatedOn.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count(), Total = g.Sum(x => x.Amount) })
            .OrderBy(x => x.Year).ThenBy(x => x.Month).ToListAsync();
        vm.ByMonth = monthly.Select(x => new ReportRow
        {
            Label = new DateTime(x.Year, x.Month, 1).ToString("MMMM yyyy"), Count = x.Count, Total = x.Total
        }).ToList();

        return View(vm);
    }
}
