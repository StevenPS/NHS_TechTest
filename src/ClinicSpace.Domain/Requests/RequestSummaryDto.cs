namespace ClinicSpace.Domain.Requests;

/// <summary>One row in a requester's list of their own requests.</summary>
public sealed record RequestSummaryDto
{
    public int Id { get; init; }

    public string RegionName { get; init; } = string.Empty;

    public string SiteName { get; init; } = string.Empty;

    public string BuildingName { get; init; } = string.Empty;

    public DateTimeOffset Start { get; init; }

    public DateTimeOffset End { get; init; }

    public RequestStatus Status { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}
