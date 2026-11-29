using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ClinicSpace.Infrastructure.Persistence;

/// <summary>Sets <see cref="Domain.Common.IAuditable"/> timestamps on save.</summary>
public sealed class AuditInterceptor(TimeProvider timeProvider) : SaveChangesInterceptor
{
    private readonly TimeProvider _timeProvider = timeProvider;

    // TODO (Step 3, green): set CreatedAt on added and UpdatedAt on modified IAuditable entries.
}
