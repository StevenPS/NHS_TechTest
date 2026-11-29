namespace ClinicSpace.Domain.Common;

/// <summary>An entity whose audit timestamps are set on save, not by the code that changes it.</summary>
public interface IAuditable
{
    DateTimeOffset CreatedAt { get; set; }

    DateTimeOffset? UpdatedAt { get; set; }
}
