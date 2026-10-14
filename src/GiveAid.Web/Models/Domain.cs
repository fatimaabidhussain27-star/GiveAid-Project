using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GiveAid.Web.Models;

/// <summary>Donation cause (Children, Disabled, Education, Elderly, Employment, Environment, Health, Women, Youth...).</summary>
public class DonationCause
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    /// <summary>Bootstrap Icons class, e.g. "bi-heart-pulse".</summary>
    [Display(Name = "Icon class"), StringLength(50)]
    public string? IconClass { get; set; } = "bi-heart";

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Sort order")]
    public int SortOrder { get; set; }

    public ICollection<Donation> Donations { get; set; } = new List<Donation>();
}

/// <summary>"By amount" range offered on the donation form (e.g. Rs. 501 - 1,500).</summary>
public class DonationAmountOption
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    public string Label { get; set; } = string.Empty;

    [Display(Name = "Minimum (Rs.)"), Column(TypeName = "decimal(18,2)"), Range(1, 100000000)]
    public decimal MinAmount { get; set; }

    [Display(Name = "Maximum (Rs.) - leave empty for no cap"), Column(TypeName = "decimal(18,2)")]
    public decimal? MaxAmount { get; set; }

    [Display(Name = "Sort order")]
    public int SortOrder { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}

/// <summary>A (dummy gateway) donation transaction. Full card number / CVV are NEVER stored.</summary>
public class Donation
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public int CauseId { get; set; }
    public DonationCause? Cause { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    [StringLength(30)]
    public string CardType { get; set; } = "Credit Card";

    [StringLength(30)]
    public string CardBrand { get; set; } = "Card";

    [StringLength(100)]
    public string CardHolderName { get; set; } = string.Empty;

    /// <summary>Only the last four digits are retained for the receipt.</summary>
    [StringLength(4)]
    public string CardLast4 { get; set; } = string.Empty;

    [StringLength(30)]
    public string TransactionRef { get; set; } = string.Empty;

    [StringLength(20)]
    public string Status { get; set; } = "Success";

    [StringLength(500)]
    public string? Message { get; set; }

    public bool IsAnonymous { get; set; }

    public DateTime DonatedOn { get; set; } = DateTime.Now;
}

/// <summary>Company associated with the organisation, listed with its logo on "Our Partners".</summary>
public class Partner
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    [Display(Name = "Website URL"), StringLength(300), Url]
    public string? WebsiteUrl { get; set; }

    public string? LogoPath { get; set; }

    [Display(Name = "Sort order")]
    public int SortOrder { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}

/// <summary>Associated NGO whose details are added by the admin.</summary>
public class Ngo
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Focus area"), StringLength(100)]
    public string? FocusArea { get; set; }

    [Required, StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Address { get; set; }

    [StringLength(100)]
    public string? City { get; set; }

    [StringLength(30), Phone]
    public string? Phone { get; set; }

    [StringLength(150), EmailAddress]
    public string? Email { get; set; }

    [Display(Name = "Website URL"), StringLength(300), Url]
    public string? WebsiteUrl { get; set; }

    public string? LogoPath { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public DateTime AddedOn { get; set; } = DateTime.Now;

    public ICollection<Programme> Programmes { get; set; } = new List<Programme>();
}

/// <summary>Allowed programme categories (spec: Education, Health Care, Privileged children).</summary>
public static class ProgrammeCategories
{
    public static readonly string[] All = { "Education", "Health Care", "Privileged Children" };
}

/// <summary>Programme / event conducted by an NGO.</summary>
public class Programme
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(40)]
    public string Category { get; set; } = "Education";

    [Required, StringLength(300)]
    public string Summary { get; set; } = string.Empty;

    [Required, StringLength(4000)]
    public string Description { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Location { get; set; }

    [Display(Name = "Start date"), DataType(DataType.Date)]
    public DateTime StartDate { get; set; } = DateTime.Today.AddDays(14);

    [Display(Name = "End date"), DataType(DataType.Date)]
    public DateTime? EndDate { get; set; }

    public string? ImagePath { get; set; }

    [Display(Name = "Organising NGO")]
    public int? NgoId { get; set; }
    public Ngo? Ngo { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public ICollection<ProgrammeInterest> Interests { get; set; } = new List<ProgrammeInterest>();
}

/// <summary>A member's interest in taking part in an upcoming programme.</summary>
public class ProgrammeInterest
{
    public int Id { get; set; }
    public int ProgrammeId { get; set; }
    public Programme? Programme { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    [StringLength(500)]
    public string? Message { get; set; }

    public DateTime CreatedOn { get; set; } = DateTime.Now;
}

/// <summary>Gallery image of a programme, uploaded by the admin.</summary>
public class GalleryImage
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string ImagePath { get; set; } = string.Empty;

    public int? ProgrammeId { get; set; }
    public Programme? Programme { get; set; }

    public DateTime UploadedOn { get; set; } = DateTime.Now;
}

/// <summary>Editable "About us" sub page (What we do, Our mission, Our team ...).</summary>
public class AboutPage
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Slug { get; set; } = string.Empty;

    [Required, StringLength(120)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string Summary { get; set; } = string.Empty;

    /// <summary>HTML content edited by the admin.</summary>
    [Required]
    public string Content { get; set; } = string.Empty;

    [Display(Name = "Icon class"), StringLength(50)]
    public string? IconClass { get; set; } = "bi-info-circle";

    [Display(Name = "Sort order")]
    public int SortOrder { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}

/// <summary>Help Centre question &amp; answer.</summary>
public class HelpCentreItem
{
    public int Id { get; set; }

    [Required, StringLength(250)]
    public string Question { get; set; } = string.Empty;

    [Required, StringLength(3000)]
    public string Answer { get; set; } = string.Empty;

    [StringLength(60)]
    public string? Category { get; set; }

    [Display(Name = "Sort order")]
    public int SortOrder { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}

/// <summary>Query raised by a visitor / member (Contact Us + Raise Query); admin replies to it.</summary>
public class ContactQuery
{
    public int Id { get; set; }

    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(150), EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string Subject { get; set; } = string.Empty;

    [Required, StringLength(3000)]
    public string Message { get; set; } = string.Empty;

    /// <summary>Open or Replied.</summary>
    [StringLength(20)]
    public string Status { get; set; } = "Open";

    [StringLength(3000)]
    public string? Reply { get; set; }

    public DateTime? RepliedOn { get; set; }

    [StringLength(100)]
    public string? RepliedBy { get; set; }

    public DateTime CreatedOn { get; set; } = DateTime.Now;
}

/// <summary>Invitation e-mail a member sent to a friend to join the cause.</summary>
public class Invitation
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    [Required, StringLength(150)]
    public string FriendEmail { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Message { get; set; }

    public bool Delivered { get; set; }

    public DateTime SentOn { get; set; } = DateTime.Now;
}

/// <summary>Key/value site settings (contact details, tagline, donation note...). Editable by the admin.</summary>
public class SiteSetting
{
    [Key, StringLength(80)]
    public string Key { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Value { get; set; }
}

/// <summary>Security / admin audit trail entry (logins, lock-outs, 2FA changes, admin edits and deletes).</summary>
public class AuditLog
{
    public int Id { get; set; }

    public DateTime OccurredOn { get; set; } = DateTime.Now;

    [Required, StringLength(60)]
    public string Action { get; set; } = string.Empty;

    [StringLength(450)]
    public string? UserId { get; set; }

    [StringLength(150)]
    public string? UserName { get; set; }

    [StringLength(64)]
    public string? IpAddress { get; set; }

    [StringLength(300)]
    public string? UserAgent { get; set; }

    [StringLength(500)]
    public string? Details { get; set; }

    public bool Success { get; set; } = true;
}
