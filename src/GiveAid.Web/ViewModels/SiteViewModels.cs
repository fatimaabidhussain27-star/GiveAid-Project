using System.ComponentModel.DataAnnotations;
using GiveAid.Web.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GiveAid.Web.ViewModels;

/// <summary>Data shown on the home page.</summary>
public class HomeViewModel
{
    public List<DonationCause> Causes { get; set; } = new();
    public List<DonationAmountOption> AmountOptions { get; set; } = new();
    public List<Programme> UpcomingProgrammes { get; set; } = new();
    public List<Partner> Partners { get; set; } = new();
    public List<GalleryImage> Gallery { get; set; } = new();
    public List<AboutPage> AboutPages { get; set; } = new();
    public decimal TotalRaised { get; set; }
    public int DonorCount { get; set; }
    public int NgoCount { get; set; }
    public int ProgrammeCount { get; set; }
    public int DonationCount { get; set; }
}

/// <summary>Donation form with dummy card payment. Card data is validated but never stored.</summary>
public class DonateViewModel : IValidatableObject
{
    [Display(Name = "By amount")]
    public int? AmountOptionId { get; set; }

    [Required(ErrorMessage = "Please select a cause."), Display(Name = "By cause")]
    public int? CauseId { get; set; }

    [Required, Range(1, 10000000, ErrorMessage = "Enter an amount between Rs. 1 and Rs. 10,000,000."), Display(Name = "Donation amount (Rs.)")]
    public decimal? Amount { get; set; }

    [StringLength(500), Display(Name = "Message (optional)")]
    public string? Message { get; set; }

    [Display(Name = "Donate anonymously")]
    public bool IsAnonymous { get; set; }

    // ---- Payment details (dummy gateway, but properly validated) ----
    [Required, Display(Name = "Card type")]
    public string CardType { get; set; } = "Credit Card";

    [Required, StringLength(100), Display(Name = "Name on card")]
    public string CardHolderName { get; set; } = string.Empty;

    [Required, Display(Name = "Card number")]
    public string CardNumber { get; set; } = string.Empty;

    [Required, Display(Name = "Expiry (MM/YY)")]
    public string Expiry { get; set; } = string.Empty;

    [Required, Display(Name = "CVV")]
    public string Cvv { get; set; } = string.Empty;

    // ---- Lists for the dropdowns ----
    public List<DonationCause> Causes { get; set; } = new();
    public List<DonationAmountOption> AmountOptions { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CardType != "Credit Card" && CardType != "Debit Card")
            yield return new ValidationResult("Choose Credit Card or Debit Card.", new[] { nameof(CardType) });
    }
}

public class ContactViewModel
{
    [Required, StringLength(100), Display(Name = "Your name")]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150), Display(Name = "Your email")]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string Subject { get; set; } = string.Empty;

    [Required, StringLength(3000)]
    public string Message { get; set; } = string.Empty;
}

public class InviteViewModel
{
    [Required(ErrorMessage = "Enter at least one e-mail address."), Display(Name = "Friends' e-mail addresses")]
    public string Emails { get; set; } = string.Empty;

    [StringLength(500), Display(Name = "Personal message (optional)")]
    public string? Message { get; set; }
}

public class InterestViewModel
{
    public int ProgrammeId { get; set; }

    [StringLength(500)]
    public string? Message { get; set; }
}

public class MemberDashboardViewModel
{
    public Models.ApplicationUser User { get; set; } = null!;
    public decimal TotalDonated { get; set; }
    public int DonationCount { get; set; }
    public int QueryCount { get; set; }
    public int InterestCount { get; set; }
    public int InvitationCount { get; set; }
    public List<Donation> RecentDonations { get; set; } = new();
}

/// <summary>Pager model used by the shared _Pager partial.</summary>
public class PagerViewModel
{
    public int Page { get; set; }
    public int TotalPages { get; set; }
}
