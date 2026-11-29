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
}
