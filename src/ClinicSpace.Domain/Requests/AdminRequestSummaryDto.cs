namespace ClinicSpace.Domain.Requests;

/// <summary>One row in an administrator's list of every user's requests.</summary>
public sealed record AdminRequestSummaryDto
{
    public int Id { get; init; }

    public string RequesterName { get; init; } = string.Empty;

    public string RequesterEmail { get; init; } = string.Empty;

    public string RegionName { get; init; } = string.Empty;

    public string SiteName { get; init; } = string.Empty;

    public string BuildingName { get; init; } = string.Empty;

    public DateTimeOffset Start { get; init; }

    public DateTimeOffset End { get; init; }

    public RequestStatus Status { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}
