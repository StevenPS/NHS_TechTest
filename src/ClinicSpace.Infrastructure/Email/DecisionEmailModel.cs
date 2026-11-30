using ClinicSpace.Domain.Requests;

namespace ClinicSpace.Infrastructure.Email;

/// <summary>What the requester is told when their request is accepted or rejected.</summary>
public sealed record DecisionEmailModel
{
    public int RequestId { get; init; }

    public string RequesterName { get; init; } = string.Empty;

    public string RequesterEmail { get; init; } = string.Empty;

    public string RegionName { get; init; } = string.Empty;

    public string SiteName { get; init; } = string.Empty;

    public string BuildingName { get; init; } = string.Empty;

    public DateTimeOffset Start { get; init; }

    public DateTimeOffset End { get; init; }

    /// <summary><see cref="RequestStatus.Accepted"/> or <see cref="RequestStatus.Rejected"/>.</summary>
    public RequestStatus Outcome { get; init; }
}
