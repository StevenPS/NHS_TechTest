using System.Text.Json;
using ClinicSpace.Api.Contracts;
using ClinicSpace.Domain.Auth;
using ClinicSpace.Domain.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicSpace.Api.Controllers;

/// <summary>Clinical space requests.</summary>
[ApiController]
[Route("api/requests")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class RequestsController(
    IRequestService requestService,
    ICurrentUserService currentUserService) : ControllerBase
{
    /// <summary>
    /// Submits a request for the signed-in requester. Validation errors are keyed by the camelCase
    /// JSON field name, matching the body the client sent.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = Roles.Requester)]
    [ProducesResponseType<CreatedRequestResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(CreateRequestDto request, CancellationToken cancellationToken)
    {
        var user = await currentUserService.GetAsync(User, cancellationToken);
        if (user is null)
        {
            // A valid cookie for a user that no longer exists.
            return Problem(statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await requestService.CreateAsync(user.Id, request, cancellationToken);

        if (!result.Succeeded)
        {
            return ValidationProblem(new ValidationProblemDetails(
                result.Errors.ToDictionary(e => JsonNamingPolicy.CamelCase.ConvertName(e.Key), e => e.Value)));
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value }, new CreatedRequestResponse(result.Value));
    }

    /// <summary>The signed-in requester's own requests, newest first.</summary>
    [HttpGet("mine")]
    [Authorize(Roles = Roles.Requester)]
    [ProducesResponseType<IReadOnlyList<RequestSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        var user = await currentUserService.GetAsync(User, cancellationToken);
        if (user is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized);
        }

        return Ok(await requestService.GetMyRequestsAsync(user.Id, cancellationToken));
    }

    /// <summary>
    /// A single request. Admins can see any request; requesters only their own. A request the
    /// caller may not see is a 404, the same as one that does not exist.
    /// </summary>
    [HttpGet("{id:int}")]
    [Authorize]
    [ProducesResponseType<RequestDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var user = await currentUserService.GetAsync(User, cancellationToken);
        if (user is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized);
        }

        var request = await requestService.GetByIdAsync(id, user, cancellationToken);
        return request is null ? Problem(statusCode: StatusCodes.Status404NotFound) : Ok(request);
    }
}
