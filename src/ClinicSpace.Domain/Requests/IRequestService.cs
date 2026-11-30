using ClinicSpace.Domain.Auth;
using ClinicSpace.Domain.Common;

namespace ClinicSpace.Domain.Requests;

public interface IRequestService
{
    /// <summary>
    /// Validates <paramref name="request"/> and stores it as <see cref="RequestStatus.Submitted"/>
    /// for <paramref name="requesterId"/>. Returns the new request's id, or the validation errors
    /// keyed by <see cref="CreateRequestDto"/> property name.
    /// </summary>
    Task<Result<int>> CreateAsync(string requesterId, CreateRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>The requests submitted by <paramref name="requesterId"/>, newest first.</summary>
    Task<IReadOnlyList<RequestSummaryDto>> GetMyRequestsAsync(string requesterId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The request with <paramref name="id"/>, if <paramref name="viewer"/> may see it: an admin can see
    /// any request, a requester only their own. Returns null both when the request does not exist and
    /// when the viewer may not see it, so callers cannot tell the two apart.
    /// </summary>
    Task<RequestDetailDto?> GetByIdAsync(int id, CurrentUser viewer, CancellationToken cancellationToken = default);
}
