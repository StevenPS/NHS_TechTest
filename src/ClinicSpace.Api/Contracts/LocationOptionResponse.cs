namespace ClinicSpace.Api.Contracts;

/// <summary>A region, site or building as one choice in a select.</summary>
public sealed record LocationOptionResponse(int Id, string Name);
