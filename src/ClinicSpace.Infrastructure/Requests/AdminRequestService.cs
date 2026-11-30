using ClinicSpace.Domain.Requests;
using ClinicSpace.Infrastructure.Persistence;

namespace ClinicSpace.Infrastructure.Requests;

public sealed class AdminRequestService(AppDbContext db) : IAdminRequestService
{
    // TODO (Step 5, green): project every request with requester and location names, newest first.
    public Task<IReadOnlyList<AdminRequestSummaryDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        _ = db;
        throw new NotImplementedException();
    }
}
