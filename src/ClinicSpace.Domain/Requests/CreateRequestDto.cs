namespace ClinicSpace.Domain.Requests;

/// <summary>
/// What a requester submits. Shape only: every rule is checked in
/// <see cref="IRequestService.CreateAsync"/>. There is deliberately no requester field;
/// the requester is always the signed-in user.
/// </summary>
public sealed record CreateRequestDto
{
    public string? CostCode { get; init; }

    public string? BudgetHolderName { get; init; }

    public string? BudgetHolderEmail { get; init; }

    public int BuildingId { get; init; }

    public DateTimeOffset Start { get; init; }

    public DateTimeOffset End { get; init; }

    public bool SinkRequired { get; init; }

    public bool ClinicalCouchRequired { get; init; }

    public string? AdditionalRequirements { get; init; }

    public bool TermsAccepted { get; init; }
}
