using ClinicSpace.Domain.Locations;
using ClinicSpace.Domain.Requests;
using ClinicSpace.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser>(options)
{
    public DbSet<Region> Regions => Set<Region>();

    public DbSet<Site> Sites => Set<Site>();

    public DbSet<Building> Buildings => Set<Building>();

    public DbSet<ClinicalSpaceRequest> Requests => Set<ClinicalSpaceRequest>();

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
    }
}
