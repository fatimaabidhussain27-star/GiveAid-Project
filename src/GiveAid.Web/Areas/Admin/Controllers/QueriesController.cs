using System.Text.Encodings.Web;
using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

/// <summary>View queries from the Contact Us / Raise Query forms and reply to them by e-mail.</summary>
public class QueriesController : AdminBaseController
{
    private readonly ApplicationDbContext _db;
    private readonly IEmailService _email;
    private readonly ISiteSettingsService _settings;

    public QueriesController(ApplicationDbContext db, IEmailService email, ISiteSettingsService settings)
    {
        _db = db; _email = email; _settings = settings;
    }

    public async Task<IActionResult> Index(string? status, string? q, int page = 1)
    {
        var query = _db.Queries.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.Subject.Contains(q) || x.Name.Contains(q) || x.Email.Contains(q) || x.Message.Contains(q));
        ViewBag.Status = status; ViewBag.Q = q;
        return View(await PagedResult<Models.ContactQuery>.CreateAsync(query.OrderByDescending(x => x.CreatedOn), page, 15));
    }

    public async Task<IActionResult> Details(int id)
    {
        var e = await _db.Queries.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return e == null ? NotFound() : View(e);
    }

    /// <summary>Saves the reply, marks the query as Replied and e-mails the sender.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(QueryReplyViewModel vm)
    {
        var e = await _db.Queries.FirstOrDefaultAsync(x => x.Id == vm.Id);
        if (e == null) return NotFound();
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please type a reply (max 3000 characters).";
            return RedirectToAction(nameof(Details), new { id = vm.Id });
        }

        e.Reply = vm.Reply.Trim();
        e.Status = "Replied";
        e.RepliedOn = DateTime.Now;
        e.RepliedBy = User.Identity?.Name;
        await _db.SaveChangesAsync();

        var enc = HtmlEncoder.Default;
        var siteName = await _settings.GetAsync("SiteName", "Give-AID");
        var body = "<div style='font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:auto'>"
            + "<h2 style='color:#0f766e'>" + enc.Encode(siteName) + "</h2>"
            + "<p>Dear " + enc.Encode(e.Name) + ",</p>"
            + "<p>" + enc.Encode(e.Reply).Replace("\n", "<br/>") + "</p>"
            + "<hr/><p style='color:#777;font-size:12px'>Your query: <em>" + enc.Encode(e.Subject) + "</em></p></div>";
        var sent = await _email.SendAsync(e.Email, "Re: " + e.Subject, body);

        await AuditAsync("AdminReplyQuery", $"#{e.Id} to {e.Email}");
        TempData["Success"] = sent ? "Reply saved and e-mailed to the sender." : "Reply saved, but the e-mail could not be sent (check SMTP settings).";
        return RedirectToAction(nameof(Details), new { id = e.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var e = await _db.Queries.FindAsync(id);
        if (e == null) return NotFound();
        _db.Queries.Remove(e);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Query deleted.";
        return RedirectToAction(nameof(Index));
    }
}
