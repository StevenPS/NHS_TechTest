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

        // There is no GET for a single request yet; the location is where it will live.
        return Created($"/api/requests/{result.Value}", new CreatedRequestResponse(result.Value));
    }
}
