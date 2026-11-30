using ClinicSpace.Domain.Common;

namespace ClinicSpace.Domain.Requests;

/// <summary>
/// Administrator-only views over every user's requests. Callers must already have checked the
/// caller is an admin; this service does not filter by viewer.
/// </summary>
public interface IAdminRequestService
{
    /// <summary>
    /// Requests from every requester, with the requester's name and email. Only requests with
    /// <paramref name="status"/> are returned when it is given. <paramref name="sort"/> is one of
    /// <see cref="AdminRequestSort.All"/>; null means <see cref="AdminRequestSort.Default"/> (newest
    /// first). An unknown status or sort is invalid, with the error keyed <c>Status</c> or <c>Sort</c>.
    /// </summary>
    Task<Result<IReadOnlyList<AdminRequestSummaryDto>>> GetAllAsync(
        RequestStatus? status = null,
        string? sort = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Accepts or rejects the <see cref="RequestStatus.Submitted"/> request with <paramref name="id"/>,
    /// recording <paramref name="adminId"/> as the decider, then emails the requester the outcome.
    /// <paramref name="concurrencyStamp"/> is the stamp the admin saw; if the request has changed since,
    /// the result is <see cref="DecisionOutcome.Conflict"/>. The email is sent after the decision is
    /// saved, and a failure to send is logged without undoing the decision.
    /// </summary>
    Task<DecisionOutcome> DecideAsync(
        int id,
        RequestDecision decision,
        Guid concurrencyStamp,
        string adminId,
        CancellationToken cancellationToken = default);
}
