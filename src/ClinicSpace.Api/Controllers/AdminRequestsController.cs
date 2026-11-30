using System.Text.Json;
using ClinicSpace.Api.Contracts;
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
public sealed class AdminRequestsController(
    IAdminRequestService adminRequestService,
    ICurrentUserService currentUserService) : ControllerBase
{
    /// <summary>
    /// Every request from every requester. <paramref name="status"/> (Submitted, Accepted or Rejected)
    /// filters by status; <paramref name="sort"/> is submitted, -submitted (the default, newest first),
    /// start or -start. An unknown value is a 400.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AdminRequestSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAll(
        [FromQuery] RequestStatus? status, [FromQuery] string? sort, CancellationToken cancellationToken)
    {
        var result = await adminRequestService.GetAllAsync(status, sort, cancellationToken);

        return result.Succeeded
            ? Ok(result.Value)
            : ValidationProblem(new ValidationProblemDetails(
                result.Errors.ToDictionary(e => JsonNamingPolicy.CamelCase.ConvertName(e.Key), e => e.Value)));
    }

    /// <summary>Accepts a submitted request and emails the requester.</summary>
    [HttpPost("{id:int}/accept")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Accept(int id, DecideRequestBody body, CancellationToken cancellationToken) =>
        DecideAsync(id, RequestDecision.Accept, body, cancellationToken);

    /// <summary>Rejects a submitted request and emails the requester.</summary>
    [HttpPost("{id:int}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Reject(int id, DecideRequestBody body, CancellationToken cancellationToken) =>
        DecideAsync(id, RequestDecision.Reject, body, cancellationToken);

    private async Task<IActionResult> DecideAsync(
        int id, RequestDecision decision, DecideRequestBody body, CancellationToken cancellationToken)
    {
        var admin = await currentUserService.GetAsync(User, cancellationToken);
        if (admin is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized);
        }

        var outcome = await adminRequestService.DecideAsync(
            id, decision, body.ConcurrencyStamp, admin.Id, cancellationToken);

        return outcome switch
        {
            DecisionOutcome.Decided => NoContent(),
            DecisionOutcome.NotFound => Problem(statusCode: StatusCodes.Status404NotFound),
            DecisionOutcome.Conflict => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "This request has already been decided or was changed by someone else.",
                detail: "Reload the request to see its current status."),
            _ => throw new InvalidOperationException($"Unexpected decision outcome {outcome}."),
        };
    }
}
