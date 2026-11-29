using ClinicSpace.Api.Contracts;
using ClinicSpace.Domain.Locations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicSpace.Api.Controllers;

/// <summary>The Region → Site → Building hierarchy, one level per request, for cascading selects.</summary>
[ApiController]
[Route("api/locations")]
[Authorize]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class LocationsController(ILocationService locationService) : ControllerBase
{
    /// <summary>All regions, ordered by name.</summary>
    [HttpGet("regions")]
    [ProducesResponseType<IReadOnlyList<LocationOptionResponse>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<LocationOptionResponse>> GetRegions(CancellationToken cancellationToken) =>
        ToResponse(await locationService.GetRegionsAsync(cancellationToken));

    /// <summary>The sites in a region, ordered by name. Empty for an unknown region.</summary>
    [HttpGet("regions/{regionId:int}/sites")]
    [ProducesResponseType<IReadOnlyList<LocationOptionResponse>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<LocationOptionResponse>> GetSites(int regionId, CancellationToken cancellationToken) =>
        ToResponse(await locationService.GetSitesAsync(regionId, cancellationToken));

    /// <summary>The buildings on a site, ordered by name. Empty for an unknown site.</summary>
    [HttpGet("sites/{siteId:int}/buildings")]
    [ProducesResponseType<IReadOnlyList<LocationOptionResponse>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<LocationOptionResponse>> GetBuildings(int siteId, CancellationToken cancellationToken) =>
        ToResponse(await locationService.GetBuildingsAsync(siteId, cancellationToken));

    private static IReadOnlyList<LocationOptionResponse> ToResponse(IReadOnlyList<LocationOption> options) =>
        [.. options.Select(o => new LocationOptionResponse(o.Id, o.Name))];
}
