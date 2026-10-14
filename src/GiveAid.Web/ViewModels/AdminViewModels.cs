using System.ComponentModel.DataAnnotations;
using GiveAid.Web.Models;

namespace GiveAid.Web.ViewModels;

public class DashboardViewModel
{
    public decimal TotalRaised { get; set; }
    public int DonationCount { get; set; }
    public int MemberCount { get; set; }
    public int OpenQueries { get; set; }
    public int NgoCount { get; set; }
    public int ProgrammeCount { get; set; }
    public int InterestCount { get; set; }
    public decimal ThisMonth { get; set; }
    public List<string> MonthLabels { get; set; } = new();
    public List<decimal> MonthTotals { get; set; } = new();
    public List<string> CauseLabels { get; set; } = new();
    public List<decimal> CauseTotals { get; set; } = new();
    public List<Donation> RecentDonations { get; set; } = new();
    public List<ContactQuery> RecentQueries { get; set; } = new();
}

public class ReportRow
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Total { get; set; }
}

public class ReportsViewModel
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public decimal GrandTotal { get; set; }
    public int GrandCount { get; set; }
    public List<ReportRow> ByCause { get; set; } = new();
    public List<ReportRow> ByMonth { get; set; } = new();
    public List<ReportRow> TopDonors { get; set; } = new();
    public List<ReportRow> ByCardType { get; set; } = new();
    public List<ReportRow> ProgrammeInterest { get; set; } = new();
}

public class QueryReplyViewModel
{
    public int Id { get; set; }

    [Required, StringLength(3000), Display(Name = "Your reply")]
    public string Reply { get; set; } = string.Empty;
}

public class SettingsViewModel
{
    [Required, StringLength(100), Display(Name = "Site name")] public string SiteName { get; set; } = "Give-AID";
    [StringLength(200)] public string? Tagline { get; set; }
    [StringLength(30), Display(Name = "Phone")] public string? Phone { get; set; }
    [EmailAddress, StringLength(150), Display(Name = "Contact email")] public string? Email { get; set; }
    [StringLength(250)] public string? Address { get; set; }
    [StringLength(100), Display(Name = "Working hours")] public string? WorkingHours { get; set; }
    [StringLength(300), Display(Name = "Facebook URL")] public string? Facebook { get; set; }
    [StringLength(300), Display(Name = "Twitter / X URL")] public string? Twitter { get; set; }
    [StringLength(300), Display(Name = "Instagram URL")] public string? Instagram { get; set; }
    [StringLength(300), Display(Name = "YouTube URL")] public string? YouTube { get; set; }
    [StringLength(500), Display(Name = "Donation page note")] public string? DonationNote { get; set; }
    [StringLength(300), Display(Name = "Footer text")] public string? FooterText { get; set; }

    // Optional real photos that replace the built-in illustrations on the home page.
    public string? HeroImage { get; set; }
    public string? AboutImage { get; set; }
    [Display(Name = "Home page hero photo")] public IFormFile? HeroImageFile { get; set; }
    [Display(Name = "Home page about photo")] public IFormFile? AboutImageFile { get; set; }
    [Display(Name = "Remove hero photo (use illustration)")] public bool RemoveHeroImage { get; set; }
    [Display(Name = "Remove about photo (use illustration)")] public bool RemoveAboutImage { get; set; }
}

/// <summary>Model for the reusable report table partial.</summary>
public class ReportTableViewModel
{
    public string Title { get; set; } = string.Empty;
    public List<ReportRow> Rows { get; set; } = new();
    public bool ShowMoney { get; set; } = true;
    public string CountLabel { get; set; } = "Donations";
}

/// <summary>Admin form for editing a registered member.</summary>
public class MemberEditViewModel
{
    [Required]
    public string Id { get; set; } = string.Empty;

    [Required, StringLength(100), Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Phone, StringLength(30), Display(Name = "Phone number")]
    public string? Phone { get; set; }

    [StringLength(100)]
    public string? City { get; set; }

    [StringLength(100)]
    public string? Profession { get; set; }

    [StringLength(150), Display(Name = "Organization / Company")]
    public string? Organization { get; set; }

    [DataType(DataType.Date), Display(Name = "Date of birth")]
    public DateTime? DateOfBirth { get; set; }

    [Display(Name = "Account active")]
    public bool IsActive { get; set; } = true;

    /// <summary>Optional: fill only to reset the member's password.</summary>
    [DataType(DataType.Password), StringLength(100, MinimumLength = 10), Display(Name = "New password (optional)")]
    public string? NewPassword { get; set; }
}
