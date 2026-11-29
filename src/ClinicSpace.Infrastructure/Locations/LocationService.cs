using ClinicSpace.Domain.Locations;
using ClinicSpace.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Infrastructure.Locations;

public sealed class LocationService(AppDbContext db) : ILocationService
{
    public async Task<IReadOnlyList<LocationOption>> GetRegionsAsync(CancellationToken cancellationToken = default) =>
        await db.Regions
            .OrderBy(r => r.Name)
            .Select(r => new LocationOption(r.Id, r.Name))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LocationOption>> GetSitesAsync(int regionId, CancellationToken cancellationToken = default) =>
        await db.Sites
            .Where(s => s.RegionId == regionId)
            .OrderBy(s => s.Name)
            .Select(s => new LocationOption(s.Id, s.Name))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LocationOption>> GetBuildingsAsync(int siteId, CancellationToken cancellationToken = default) =>
        await db.Buildings
            .Where(b => b.SiteId == siteId)
            .OrderBy(b => b.Name)
            .Select(b => new LocationOption(b.Id, b.Name))
            .ToListAsync(cancellationToken);
}
