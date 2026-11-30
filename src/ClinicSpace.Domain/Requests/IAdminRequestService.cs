namespace ClinicSpace.Domain.Requests;

/// <summary>
/// Administrator-only views over every user's requests. Callers must already have checked the
/// caller is an admin; this service does not filter by viewer.
/// </summary>
public interface IAdminRequestService
{
    /// <summary>Every request from every requester, with the requester's name and email, newest first.</summary>
    Task<IReadOnlyList<AdminRequestSummaryDto>> GetAllAsync(CancellationToken cancellationToken = default);
}
