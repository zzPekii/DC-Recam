using CampSingle.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CampSingle.DataAccess.Data;

public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // Tables
    public DbSet<Agent> Agents => Set<Agent>();

    public DbSet<PhotographyCompany> PhotographyCompanies
        => Set<PhotographyCompany>();

    public DbSet<ListingCase> ListingCases => Set<ListingCase>();

    public DbSet<CaseContact> CaseContacts => Set<CaseContact>();

    public DbSet<MediaAsset> MediaAssets => Set<MediaAsset>();

    public DbSet<AgentListingCase> AgentListingCases
        => Set<AgentListingCase>();

    public DbSet<AgentPhotographyCompany> AgentPhotographyCompanies
        => Set<AgentPhotographyCompany>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ApplicationUser
        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false);

            entity.Property(e => e.CreatedAt)
                .IsRequired();
        });

        // Agent
        modelBuilder.Entity<Agent>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.AgentFirstName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.AgentLastName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.AvatarUrl)
                .HasMaxLength(2048);

            entity.Property(e => e.CompanyName)
                .HasMaxLength(200);

            entity.HasOne(e => e.User)
                .WithOne(u => u.Agent)
                .HasForeignKey<Agent>(e => e.Id)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // PhotographyCompany
        modelBuilder.Entity<PhotographyCompany>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.PhotographyCompanyName)
                .IsRequired()
                .HasMaxLength(200);

            entity.HasOne(e => e.User)
                .WithOne(u => u.PhotographyCompany)
                .HasForeignKey<PhotographyCompany>(e => e.Id)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ListingCase
        modelBuilder.Entity<ListingCase>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Title)
                .IsRequired()
                .HasMaxLength(255);

            entity.Property(e => e.Description)
                .HasColumnType("text");

            entity.Property(e => e.Street)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.City)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.State)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.Postcode)
                .IsRequired()
                .HasMaxLength(20);

            entity.Property(e => e.Longitude)
                .HasPrecision(11, 8);

            entity.Property(e => e.Latitude)
                .HasPrecision(10, 8);

            entity.Property(e => e.Price)
                .HasPrecision(18, 2);

            entity.Property(e => e.CreatedAt)
                .IsRequired();

            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false);

            entity.Property(e => e.PropertyType)
                .HasConversion<int>();

            entity.Property(e => e.SaleCategory)
                .HasConversion<int>();

            entity.Property(e => e.ListCaseStatus)
                .HasConversion<int>();

            entity.HasOne(e => e.User)
                .WithMany(u => u.ListingCases)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => e.UserId);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_ListingCase_Price",
                    "\"Price\" >= 0");

                t.HasCheckConstraint(
                    "CK_ListingCase_Rooms",
                    "\"Bedrooms\" >= 0 AND " +
                    "\"Bathrooms\" >= 0 AND \"Garages\" >= 0");

                t.HasCheckConstraint(
                    "CK_ListingCase_FloorArea",
                    "\"FloorArea\" >= 0");

                t.HasCheckConstraint(
                    "CK_ListingCase_Latitude",
                    "\"Latitude\" BETWEEN -90 AND 90");

                t.HasCheckConstraint(
                    "CK_ListingCase_Longitude",
                    "\"Longitude\" BETWEEN -180 AND 180");
            });
        });

        // CaseContact
        modelBuilder.Entity<CaseContact>(entity =>
        {
            entity.HasKey(e => e.ContactId);

            entity.Property(e => e.FirstName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.LastName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.CompanyName)
                .HasMaxLength(200);

            entity.Property(e => e.ProfileUrl)
                .HasMaxLength(2048);

            entity.Property(e => e.Email)
                .HasMaxLength(256);

            entity.Property(e => e.PhoneNumber)
                .HasMaxLength(30);

            entity.HasOne(e => e.ListingCase)
                .WithMany(l => l.CaseContacts)
                .HasForeignKey(e => e.ListingCaseId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // MediaAsset
        modelBuilder.Entity<MediaAsset>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.MediaType)
                .HasConversion<int>();

            entity.Property(e => e.MediaUrl)
                .IsRequired()
                .HasMaxLength(2048);

            entity.Property(e => e.UploadedAt)
                .IsRequired();

            entity.Property(e => e.IsSelect)
                .HasDefaultValue(false);

            entity.Property(e => e.IsHero)
                .HasDefaultValue(false);

            entity.Property(e => e.IsDeleted)
                .HasDefaultValue(false);

            entity.HasOne(e => e.ListingCase)
                .WithMany(l => l.MediaAssets)
                .HasForeignKey(e => e.ListingCaseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.User)
                .WithMany(u => u.MediaAssets)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // AgentListingCase: composite key
        modelBuilder.Entity<AgentListingCase>(entity =>
        {
            entity.HasKey(e => new
            {
                e.AgentId,
                e.ListingCaseId
            });

            entity.HasOne(e => e.Agent)
                .WithMany(a => a.AgentListingCases)
                .HasForeignKey(e => e.AgentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ListingCase)
                .WithMany(l => l.AgentListingCases)
                .HasForeignKey(e => e.ListingCaseId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // AgentPhotographyCompany: composite key
        modelBuilder.Entity<AgentPhotographyCompany>(entity =>
        {
            entity.HasKey(e => new
            {
                e.AgentId,
                e.PhotographyCompanyId
            });

            entity.HasOne(e => e.Agent)
                .WithMany(a => a.AgentPhotographyCompanies)
                .HasForeignKey(e => e.AgentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.PhotographyCompany)
                .WithMany(p => p.AgentPhotographyCompanies)
                .HasForeignKey(e => e.PhotographyCompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
