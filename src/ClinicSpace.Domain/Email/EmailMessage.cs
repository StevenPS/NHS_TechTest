namespace ClinicSpace.Domain.Email;

/// <summary>A plain-text email to a single recipient.</summary>
public sealed record EmailMessage(string To, string Subject, string Body);
