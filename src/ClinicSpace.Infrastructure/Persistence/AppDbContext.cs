using ClinicSpace.Domain.Locations;
using ClinicSpace.Domain.Requests;
using ClinicSpace.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ClinicSpace.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser>(options)
{
    public DbSet<Region> Regions => Set<Region>();

    public DbSet<Site> Sites => Set<Site>();

    public DbSet<Building> Buildings => Set<Building>();

    public DbSet<ClinicalSpaceRequest> Requests => Set<ClinicalSpaceRequest>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        // SQLite (used by the tests) cannot ORDER BY or compare DateTimeOffset columns, so store them
        // there as sortable longs. SQL Server, which the app and migrations use, keeps datetimeoffset.
        // Compared by name so Infrastructure need not reference the SQLite provider.
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
        }
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(user =>
            user.Property(u => u.FullName).IsRequired().HasMaxLength(AppUser.FullNameMaxLength));

        builder.Entity<Region>(region =>
        {
            region.Property(r => r.Name).IsRequired().HasMaxLength(Region.NameMaxLength);
            region.HasIndex(r => r.Name).IsUnique();
        });

        builder.Entity<Site>(site =>
        {
            site.Property(s => s.Name).IsRequired().HasMaxLength(Site.NameMaxLength);
            site.HasIndex(s => new { s.RegionId, s.Name }).IsUnique();
            site.HasOne<Region>().WithMany(r => r.Sites).HasForeignKey(s => s.RegionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Building>(building =>
        {
            building.Property(b => b.Name).IsRequired().HasMaxLength(Building.NameMaxLength);
            building.HasIndex(b => new { b.SiteId, b.Name }).IsUnique();
            building.HasOne<Site>().WithMany(s => s.Buildings).HasForeignKey(b => b.SiteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ClinicalSpaceRequest>(request =>
        {
            request.ToTable("ClinicalSpaceRequests");
            request.Property(r => r.RequesterId).IsRequired();
            request.Property(r => r.CostCode).IsRequired().HasMaxLength(ClinicalSpaceRequest.CostCodeMaxLength);
            request.Property(r => r.BudgetHolderName).IsRequired()
                .HasMaxLength(ClinicalSpaceRequest.BudgetHolderNameMaxLength);
            request.Property(r => r.BudgetHolderEmail).IsRequired()
                .HasMaxLength(ClinicalSpaceRequest.BudgetHolderEmailMaxLength);
            request.Property(r => r.AdditionalRequirements)
                .HasMaxLength(ClinicalSpaceRequest.AdditionalRequirementsMaxLength);
            request.Property(r => r.ConcurrencyStamp).IsConcurrencyToken();

            request.HasOne<AppUser>().WithMany().HasForeignKey(r => r.RequesterId)
                .OnDelete(DeleteBehavior.Restrict);
            request.HasOne<Building>().WithMany().HasForeignKey(r => r.BuildingId)
                .OnDelete(DeleteBehavior.Restrict);
            request.HasOne<AppUser>().WithMany().HasForeignKey(r => r.DecidedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            request.HasIndex(r => r.Status);
        });
    }
}
