using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.Models;

/// <summary>Registered member of the Give-AID website (extends ASP.NET Core Identity user).</summary>
public class ApplicationUser : IdentityUser
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Professional data requested at registration (spec: personal + professional data).</summary>
    [StringLength(100)]
    public string? Profession { get; set; }

    [StringLength(150)]
    public string? Organization { get; set; }

    [StringLength(100)]
    public string? City { get; set; }

    public DateTime? DateOfBirth { get; set; }

    public DateTime RegisteredOn { get; set; } = DateTime.Now;

    /// <summary>Admin can deactivate a member; inactive members cannot log in.</summary>
    public bool IsActive { get; set; } = true;

    public ICollection<Donation> Donations { get; set; } = new List<Donation>();
}
