namespace ClinicSpace.Api.Contracts;

/// <summary>
/// Body of an accept or reject call: the request's <c>concurrencyStamp</c> as the admin last saw it,
/// so a change made by someone else in the meantime is a 409 rather than silently overwritten.
/// </summary>
public sealed record DecideRequestBody(Guid ConcurrencyStamp);
