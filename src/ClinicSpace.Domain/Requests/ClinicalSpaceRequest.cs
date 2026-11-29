using ClinicSpace.Domain.Common;

namespace ClinicSpace.Domain.Requests;

/// <summary>A requester's request for clinical space in a building.</summary>
public class ClinicalSpaceRequest : IAuditable
{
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

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public Guid ConcurrencyStamp { get; set; }
}
