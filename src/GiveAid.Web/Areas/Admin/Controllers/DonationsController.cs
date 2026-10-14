using System.Text;
using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

/// <summary>Donation transactions: search/filter, details and CSV export.</summary>
public class DonationsController : AdminBaseController
{
    private readonly ApplicationDbContext _db;
    public DonationsController(ApplicationDbContext db) => _db = db;

    private IQueryable<Donation> Filter(string? q, int? causeId, DateTime? from, DateTime? to)
    {
        var query = _db.Donations.AsNoTracking().Include(d => d.User).Include(d => d.Cause).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(d => d.TransactionRef.Contains(q) || d.User!.FullName.Contains(q) || (d.User!.Email ?? "").Contains(q));
        if (causeId != null) query = query.Where(d => d.CauseId == causeId);
        if (from != null) query = query.Where(d => d.DonatedOn >= from.Value.Date);
        if (to != null) query = query.Where(d => d.DonatedOn < to.Value.Date.AddDays(1));
        return query;
    }

    public async Task<IActionResult> Index(string? q, int? causeId, DateTime? from, DateTime? to, int page = 1)
    {
        var query = Filter(q, causeId, from, to);
        ViewBag.Total = await query.SumAsync(d => (decimal?)d.Amount) ?? 0m;
        ViewBag.Causes = new SelectList(await _db.Causes.AsNoTracking().OrderBy(c => c.Name).ToListAsync(), "Id", "Name", causeId);
        ViewBag.Q = q; ViewBag.From = from?.ToString("yyyy-MM-dd"); ViewBag.To = to?.ToString("yyyy-MM-dd");
        return View(await PagedResult<Donation>.CreateAsync(query.OrderByDescending(d => d.DonatedOn), page, 15));
    }

    public async Task<IActionResult> Details(int id)
    {
        var d = await _db.Donations.AsNoTracking().Include(x => x.User).Include(x => x.Cause).FirstOrDefaultAsync(x => x.Id == id);
        return d == null ? NotFound() : View(d);
    }


    private static readonly string[] Statuses = { "Success", "Pending", "Failed", "Refunded" };
    private static readonly string[] CardTypes = { "Credit Card", "Debit Card" };

    /// <summary>Fills the dropdowns used by the Edit form.</summary>
    private async Task LoadEditListsAsync(int selectedCauseId)
    {
        ViewBag.Causes = new SelectList(await _db.Causes.AsNoTracking().OrderBy(c => c.Name).ToListAsync(), "Id", "Name", selectedCauseId);
        ViewBag.Statuses = new SelectList(Statuses);
        ViewBag.CardTypes = new SelectList(CardTypes);
    }

    /// <summary>Edit form for a donation (amount, cause, status, card type, message, anonymous).</summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var d = await _db.Donations.Include(x => x.User).Include(x => x.Cause).FirstOrDefaultAsync(x => x.Id == id);
        if (d == null) return NotFound();
        await LoadEditListsAsync(d.CauseId);
        return View(d);
    }

    /// <summary>Saves the edited donation. Card number / CVV are never stored, so they cannot be edited.</summary>
    [HttpPost, ActionName("Edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPost(int id)
    {
        var d = await _db.Donations.FirstOrDefaultAsync(x => x.Id == id);
        if (d == null) return NotFound();

        var ok = await TryUpdateModelAsync(d, "", x => x.Amount, x => x.CauseId, x => x.Status, x => x.CardType, x => x.Message, x => x.IsAnonymous);

        if (d.Amount <= 0 || d.Amount > 10000000)
            ModelState.AddModelError(nameof(d.Amount), "Amount must be between Rs. 1 and Rs. 10,000,000.");
        if (!Statuses.Contains(d.Status))
            ModelState.AddModelError(nameof(d.Status), "Choose a valid status.");
        if (!CardTypes.Contains(d.CardType))
            ModelState.AddModelError(nameof(d.CardType), "Choose a valid card type.");
        if (!await _db.Causes.AnyAsync(c => c.Id == d.CauseId))
            ModelState.AddModelError(nameof(d.CauseId), "Choose a valid cause.");

        if (!ok || !ModelState.IsValid)
        {
            await _db.Entry(d).Reference(x => x.User).LoadAsync();
            await LoadEditListsAsync(d.CauseId);
            return View(d);
        }

        d.Amount = Math.Round(d.Amount, 2);
        await _db.SaveChangesAsync();
        await AuditAsync("AdminEditDonation", $"{d.TransactionRef}: Rs. {d.Amount}, status {d.Status}");
        TempData["Success"] = $"Donation {d.TransactionRef} updated.";
        return RedirectToAction(nameof(Details), new { id = d.Id });
    }

    /// <summary>Deletes a donation. returnUserId sends the admin back to the member page when used from there.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string? returnUserId)
    {
        var d = await _db.Donations.FirstOrDefaultAsync(x => x.Id == id);
        if (d == null) return NotFound();
        _db.Donations.Remove(d);
        await _db.SaveChangesAsync();
        await AuditAsync("AdminDeleteDonation", $"{d.TransactionRef}: Rs. {d.Amount}");
        TempData["Success"] = $"Donation {d.TransactionRef} deleted.";
        if (!string.IsNullOrEmpty(returnUserId))
            return RedirectToAction("Details", "Members", new { id = returnUserId });
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Exports the filtered donations as CSV (opens in Excel).</summary>
    public async Task<IActionResult> Export(string? q, int? causeId, DateTime? from, DateTime? to)
    {
        var rows = await Filter(q, causeId, from, to).OrderByDescending(d => d.DonatedOn).ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("Reference,Date,Member,Email,Cause,Amount (Rs.),Card type,Card brand,Card last 4,Status");
        foreach (var d in rows)
        {
            sb.AppendLine(string.Join(",",
                Csv(d.TransactionRef), Csv(d.DonatedOn.ToString("yyyy-MM-dd HH:mm")), Csv(d.User?.FullName), Csv(d.User?.Email),
                Csv(d.Cause?.Name), d.Amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                Csv(d.CardType), Csv(d.CardBrand), Csv(d.CardLast4), Csv(d.Status)));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", $"donations-{DateTime.Now:yyyyMMdd-HHmm}.csv");
    }

    /// <summary>Escapes a CSV cell and neutralises spreadsheet formula injection.</summary>
    private static string Csv(string? v)
    {
        v ??= "";
        if (v.Length > 0 && "=+-@".Contains(v[0])) v = "'" + v;
        return "\"" + v.Replace("\"", "\"\"") + "\"";
    }
}
