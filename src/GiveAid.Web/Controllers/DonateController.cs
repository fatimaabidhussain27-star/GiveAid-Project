using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Controllers;

/// <summary>Donation workflow: choose amount range + cause, pay with a (dummy) card, get a receipt.</summary>
public class DonateController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public DonateController(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db; _users = users;
    }

    /// <summary>Donation form. Visitors can view it; paying requires a logged-in member.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(int? causeId, int? amountId, decimal? amount)
    {
        var vm = new DonateViewModel { CauseId = causeId, AmountOptionId = amountId, Amount = amount };
        if (amount == null && amountId != null)
        {
            // Pre-fill the amount with the minimum of the chosen range.
            var opt = await _db.AmountOptions.AsNoTracking().FirstOrDefaultAsync(a => a.Id == amountId);
            if (opt != null) vm.Amount = opt.MinAmount;
        }
        await FillListsAsync(vm);
        return View(vm);
    }

    /// <summary>Validates the donation and card details, records the transaction and redirects to the receipt.</summary>
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(DonateViewModel vm)
    {
        // ---- Cause must exist and be active ----
        var cause = vm.CauseId == null ? null : await _db.Causes.FirstOrDefaultAsync(c => c.Id == vm.CauseId && c.IsActive);
        if (cause == null) ModelState.AddModelError(nameof(vm.CauseId), "Please select a valid cause.");

        // ---- Amount must be inside the chosen range ----
        if (vm.AmountOptionId != null && vm.Amount != null)
        {
            var opt = await _db.AmountOptions.AsNoTracking().FirstOrDefaultAsync(a => a.Id == vm.AmountOptionId && a.IsActive);
            if (opt == null) ModelState.AddModelError(nameof(vm.AmountOptionId), "Invalid amount range.");
            else if (vm.Amount < opt.MinAmount || (opt.MaxAmount != null && vm.Amount > opt.MaxAmount))
                ModelState.AddModelError(nameof(vm.Amount), $"Amount must be within the selected range ({opt.Label}).");
        }

        // ---- Card validation (Luhn, expiry, CVV) ----
        var digits = CardValidator.Normalize(vm.CardNumber);
        var brand = CardValidator.DetectBrand(digits);
        if (!CardValidator.IsValidLuhn(digits))
            ModelState.AddModelError(nameof(vm.CardNumber), "Enter a valid card number.");
        if (!CardValidator.IsValidExpiry(vm.Expiry))
            ModelState.AddModelError(nameof(vm.Expiry), "Enter a valid, unexpired date as MM/YY.");
        if (!CardValidator.IsValidCvv(vm.Cvv, brand))
            ModelState.AddModelError(nameof(vm.Cvv), brand == "American Express" ? "CVV must be 4 digits." : "CVV must be 3 digits.");

        if (!ModelState.IsValid)
        {
            // Never send card details back to the browser.
            ModelState.Remove(nameof(vm.CardNumber)); ModelState.Remove(nameof(vm.Cvv));
            vm.CardNumber = string.Empty; vm.Cvv = string.Empty;
            await FillListsAsync(vm);
            return View(vm);
        }

        var userId = _users.GetUserId(User)!;
        var donation = new Donation
        {
            UserId = userId,
            CauseId = cause!.Id,
            Amount = Math.Round(vm.Amount!.Value, 2),
            CardType = vm.CardType,
            CardBrand = brand,
            CardHolderName = vm.CardHolderName.Trim(),
            CardLast4 = digits.Substring(digits.Length - 4),   // only the last 4 digits are kept
            Message = vm.Message,
            IsAnonymous = vm.IsAnonymous,
            Status = "Success",                                 // dummy gateway always approves valid cards
            DonatedOn = DateTime.Now,
            TransactionRef = await NewReferenceAsync()
        };
        _db.Donations.Add(donation);
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Receipt), new { id = donation.Id });
    }

    /// <summary>Printable receipt. Only the donor or an admin can open it.</summary>
    [Authorize]
    public async Task<IActionResult> Receipt(int id)
    {
        var d = await _db.Donations.AsNoTracking().Include(x => x.Cause).Include(x => x.User)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (d == null) return NotFound();
        if (d.UserId != _users.GetUserId(User) && !User.IsInRole(DbSeeder.AdminRole)) return Forbid();
        return View(d);
    }

    private async Task FillListsAsync(DonateViewModel vm)
    {
        vm.Causes = await _db.Causes.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.SortOrder).ToListAsync();
        vm.AmountOptions = await _db.AmountOptions.AsNoTracking().Where(a => a.IsActive).OrderBy(a => a.SortOrder).ToListAsync();
    }

    /// <summary>Generates a unique, readable transaction reference such as GA-250131-48213.</summary>
    private async Task<string> NewReferenceAsync()
    {
        string reference;
        do
        {
            reference = $"GA-{DateTime.Now:yyMMdd}-{Random.Shared.Next(10000, 99999)}";
        } while (await _db.Donations.AnyAsync(d => d.TransactionRef == reference));
        return reference;
    }
}
