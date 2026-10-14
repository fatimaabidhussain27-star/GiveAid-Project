using GiveAid.Web.Data;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

/// <summary>Admin home: key figures, charts, latest donations and queries.</summary>
public class DashboardController : AdminBaseController
{
    private readonly ApplicationDbContext _db;
    public DashboardController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var ok = _db.Donations.Where(d => d.Status == "Success");
        var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var sixMonthsAgo = monthStart.AddMonths(-5);

        var adminRoleId = await _db.Roles.Where(r => r.Name == DbSeeder.AdminRole).Select(r => r.Id).FirstOrDefaultAsync();

        var vm = new DashboardViewModel
        {
            TotalRaised = await ok.SumAsync(d => (decimal?)d.Amount) ?? 0m,
            DonationCount = await ok.CountAsync(),
            MemberCount = await _db.Users.CountAsync(u => !_db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == adminRoleId)),
            OpenQueries = await _db.Queries.CountAsync(q => q.Status == "Open"),
            NgoCount = await _db.Ngos.CountAsync(),
            ProgrammeCount = await _db.Programmes.CountAsync(),
            InterestCount = await _db.ProgrammeInterests.CountAsync(),
            ThisMonth = await ok.Where(d => d.DonatedOn >= monthStart).SumAsync(d => (decimal?)d.Amount) ?? 0m,
            RecentDonations = await _db.Donations.AsNoTracking().Include(d => d.User).Include(d => d.Cause)
                .OrderByDescending(d => d.DonatedOn).Take(8).ToListAsync(),
            RecentQueries = await _db.Queries.AsNoTracking().OrderByDescending(q => q.CreatedOn).Take(5).ToListAsync()
        };

        // Monthly totals for the last six months (fill missing months with 0).
        var monthly = await ok.Where(d => d.DonatedOn >= sixMonthsAgo)
            .GroupBy(d => new { d.DonatedOn.Year, d.DonatedOn.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(x => x.Amount) }).ToListAsync();
        for (int i = 0; i < 6; i++)
        {
            var m = sixMonthsAgo.AddMonths(i);
            vm.MonthLabels.Add(m.ToString("MMM yyyy"));
            vm.MonthTotals.Add(monthly.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month)?.Total ?? 0m);
        }

        // Totals by cause for the doughnut chart.
        var byCause = await ok.GroupBy(d => d.Cause!.Name)
            .Select(g => new { Name = g.Key, Total = g.Sum(x => x.Amount) })
            .OrderByDescending(x => x.Total).ToListAsync();
        vm.CauseLabels = byCause.Select(x => x.Name).ToList();
        vm.CauseTotals = byCause.Select(x => x.Total).ToList();

        return View(vm);
    }
}
