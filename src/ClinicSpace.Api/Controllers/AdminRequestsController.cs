using ClinicSpace.Domain.Auth;
using ClinicSpace.Domain.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicSpace.Api.Controllers;

/// <summary>
/// Administrator views over every user's requests. A single request is read through
/// <c>GET /api/requests/{id}</c>, which already lets admins see any request.
/// </summary>
[ApiController]
[Route("api/admin/requests")]
[Authorize(Roles = Roles.Admin)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class AdminRequestsController(IAdminRequestService adminRequestService) : ControllerBase
{
    /// <summary>Every request from every requester, newest first.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AdminRequestSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<AdminRequestSummaryDto>> GetAll(CancellationToken cancellationToken) =>
        await adminRequestService.GetAllAsync(cancellationToken);
}
