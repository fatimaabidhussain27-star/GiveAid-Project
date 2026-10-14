using GiveAid.Web.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Data;

/// <summary>EF Core context for the Give-AID database (EProjectDb on SQL Server Express).</summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<DonationCause> Causes { get; set; } = null!;
    public DbSet<DonationAmountOption> AmountOptions { get; set; } = null!;
    public DbSet<Donation> Donations { get; set; } = null!;
    public DbSet<Partner> Partners { get; set; } = null!;
    public DbSet<Ngo> Ngos { get; set; } = null!;
    public DbSet<Programme> Programmes { get; set; } = null!;
    public DbSet<ProgrammeInterest> ProgrammeInterests { get; set; } = null!;
    public DbSet<GalleryImage> GalleryImages { get; set; } = null!;
    public DbSet<AboutPage> AboutPages { get; set; } = null!;
    public DbSet<HelpCentreItem> HelpItems { get; set; } = null!;
    public DbSet<ContactQuery> Queries { get; set; } = null!;
    public DbSet<Invitation> Invitations { get; set; } = null!;
    public DbSet<SiteSetting> SiteSettings { get; set; } = null!;
    public DbSet<AuditLog> AuditLogs { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // Donations keep history: never cascade-delete them from users or causes.
        b.Entity<Donation>().HasOne(d => d.User).WithMany(u => u.Donations)
            .HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Donation>().HasOne(d => d.Cause).WithMany(c => c.Donations)
            .HasForeignKey(d => d.CauseId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Donation>().HasIndex(d => d.TransactionRef).IsUnique();
        b.Entity<Donation>().HasIndex(d => d.DonatedOn);

        b.Entity<DonationCause>().HasIndex(c => c.Name).IsUnique();
        b.Entity<AboutPage>().HasIndex(a => a.Slug).IsUnique();

        // One interest per member per programme.
        b.Entity<ProgrammeInterest>().HasIndex(i => new { i.ProgrammeId, i.UserId }).IsUnique();
        b.Entity<ProgrammeInterest>().HasOne(i => i.User).WithMany()
            .HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ProgrammeInterest>().HasOne(i => i.Programme).WithMany(p => p.Interests)
            .HasForeignKey(i => i.ProgrammeId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<Programme>().HasOne(p => p.Ngo).WithMany(n => n.Programmes)
            .HasForeignKey(p => p.NgoId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<GalleryImage>().HasOne(g => g.Programme).WithMany()
            .HasForeignKey(g => g.ProgrammeId).OnDelete(DeleteBehavior.SetNull);

        b.Entity<ContactQuery>().HasOne(q => q.User).WithMany()
            .HasForeignKey(q => q.UserId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<AuditLog>().HasIndex(a => a.OccurredOn);
        b.Entity<AuditLog>().HasIndex(a => a.Action);

        b.Entity<Invitation>().HasOne(i => i.User).WithMany()
            .HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
