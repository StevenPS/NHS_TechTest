namespace ClinicSpace.Domain.Requests;

/// <summary>Where a request is in its lifecycle. Stored as an int, so values must not change.</summary>
public enum RequestStatus
{
    Submitted = 0,
    Accepted = 1,
    Rejected = 2,
}
