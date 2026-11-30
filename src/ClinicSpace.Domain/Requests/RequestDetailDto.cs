namespace ClinicSpace.Domain.Requests;

/// <summary>
/// Everything about a single request. <see cref="ConcurrencyStamp"/> is sent back when the request
/// is accepted or rejected, so a change made by someone else in the meantime is detected.
/// </summary>
public sealed record RequestDetailDto
{
    public int Id { get; init; }

    public string RequesterName { get; init; } = string.Empty;

    public string RequesterEmail { get; init; } = string.Empty;

    public string CostCode { get; init; } = string.Empty;

    public string BudgetHolderName { get; init; } = string.Empty;

    public string BudgetHolderEmail { get; init; } = string.Empty;

    public string RegionName { get; init; } = string.Empty;

    public string SiteName { get; init; } = string.Empty;

    public string BuildingName { get; init; } = string.Empty;

    public DateTimeOffset Start { get; init; }

    public DateTimeOffset End { get; init; }

    public bool SinkRequired { get; init; }

    public bool ClinicalCouchRequired { get; init; }

    public string? AdditionalRequirements { get; init; }

    public RequestStatus Status { get; init; }

    public DateTimeOffset TermsAcceptedAt { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? UpdatedAt { get; init; }

    /// <summary>The administrator who accepted or rejected the request; null until decided.</summary>
    public string? DecidedByName { get; init; }

    /// <summary>When the request was accepted or rejected; null until decided.</summary>
    public DateTimeOffset? DecidedAt { get; init; }

    public Guid ConcurrencyStamp { get; init; }
}
