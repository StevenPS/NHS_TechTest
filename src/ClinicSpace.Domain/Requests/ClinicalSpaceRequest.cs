using ClinicSpace.Domain.Common;

namespace ClinicSpace.Domain.Requests;

/// <summary>A requester's request for clinical space in a building.</summary>
public class ClinicalSpaceRequest : IAuditable
{
    public const int CostCodeMaxLength = 50;
    public const int BudgetHolderNameMaxLength = 200;
    public const int BudgetHolderEmailMaxLength = 256;
    public const int AdditionalRequirementsMaxLength = 2000;

    public int Id { get; set; }

    /// <summary>The user who submitted the request (an AspNetUsers id).</summary>
    public string RequesterId { get; set; } = string.Empty;

    public string CostCode { get; set; } = string.Empty;

    public string BudgetHolderName { get; set; } = string.Empty;

    public string BudgetHolderEmail { get; set; } = string.Empty;

    public int BuildingId { get; set; }

    public DateTimeOffset Start { get; set; }

    public DateTimeOffset End { get; set; }

    public bool SinkRequired { get; set; }

    public bool ClinicalCouchRequired { get; set; }

    public string? AdditionalRequirements { get; set; }

    public DateTimeOffset TermsAcceptedAt { get; set; }

    public RequestStatus Status { get; set; }

    /// <summary>The administrator who accepted or rejected the request (an AspNetUsers id); null until decided.</summary>
    public string? DecidedByUserId { get; set; }

    /// <summary>When the request was accepted or rejected; null until decided.</summary>
    public DateTimeOffset? DecidedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>Optimistic concurrency token. Replace it with a new value whenever the request changes.</summary>
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
}
