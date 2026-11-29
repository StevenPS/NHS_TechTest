namespace ClinicSpace.Domain.Locations;

/// <summary>Reads the Region → Site → Building hierarchy one level at a time, for cascading selects.</summary>
public interface ILocationService
{
    /// <summary>All regions, ordered by name.</summary>
    Task<IReadOnlyList<LocationOption>> GetRegionsAsync(CancellationToken cancellationToken = default);

    /// <summary>The sites in a region, ordered by name. Empty when the region does not exist.</summary>
    Task<IReadOnlyList<LocationOption>> GetSitesAsync(int regionId, CancellationToken cancellationToken = default);

    /// <summary>The buildings on a site, ordered by name. Empty when the site does not exist.</summary>
    Task<IReadOnlyList<LocationOption>> GetBuildingsAsync(int siteId, CancellationToken cancellationToken = default);
}
