using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

/// <summary>Security log: who logged in / failed / got locked out, 2FA changes and every admin edit or delete.</summary>
public class AuditLogsController : AdminBaseController
{
    private readonly ApplicationDbContext _db;
    public AuditLogsController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? q, string? action, string? result, DateTime? from, DateTime? to, int page = 1)
    {
        var query = _db.AuditLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(a => (a.UserName ?? "").Contains(q) || (a.IpAddress ?? "").Contains(q) || (a.Details ?? "").Contains(q));
        if (!string.IsNullOrWhiteSpace(action)) query = query.Where(a => a.Action == action);
        if (result == "ok") query = query.Where(a => a.Success);
        if (result == "fail") query = query.Where(a => !a.Success);
        if (from != null) query = query.Where(a => a.OccurredOn >= from.Value.Date);
        if (to != null) query = query.Where(a => a.OccurredOn < to.Value.Date.AddDays(1));

        var actions = await _db.AuditLogs.AsNoTracking().Select(a => a.Action).Distinct().OrderBy(a => a).ToListAsync();
        ViewBag.Actions = new SelectList(actions, action);
        ViewBag.Q = q; ViewBag.Result = result; ViewBag.From = from?.ToString("yyyy-MM-dd"); ViewBag.To = to?.ToString("yyyy-MM-dd");

        var since = DateTime.Now.AddHours(-24);
        ViewBag.Failed24h = await _db.AuditLogs.CountAsync(a => !a.Success && a.OccurredOn >= since);
        ViewBag.Lockouts24h = await _db.AuditLogs.CountAsync(a => a.Action == "LoginLockedOut" && a.OccurredOn >= since);
        ViewBag.Logins24h = await _db.AuditLogs.CountAsync(a => a.Action.StartsWith("LoginSuccess") && a.OccurredOn >= since);

        return View(await PagedResult<AuditLog>.CreateAsync(query.OrderByDescending(a => a.OccurredOn), page, 20));
    }
}
