namespace ClinicSpace.Domain.Requests;

/// <summary>The result of <see cref="IAdminRequestService.DecideAsync"/>.</summary>
public enum DecisionOutcome
{
    /// <summary>The decision was saved.</summary>
    Decided,

    /// <summary>No request has that id.</summary>
    NotFound,

    /// <summary>
    /// The request was already decided, or changed since the caller loaded it (a stale
    /// concurrency stamp). Nothing was saved and no email was sent.
    /// </summary>
    Conflict,
}
