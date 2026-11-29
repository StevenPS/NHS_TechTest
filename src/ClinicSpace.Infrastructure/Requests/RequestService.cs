using ClinicSpace.Domain.Common;
using ClinicSpace.Domain.Requests;
using ClinicSpace.Infrastructure.Persistence;

namespace ClinicSpace.Infrastructure.Requests;

public sealed class RequestService(AppDbContext db, TimeProvider timeProvider) : IRequestService
{
    private readonly AppDbContext _db = db;
    private readonly TimeProvider _timeProvider = timeProvider;

    // TODO (Step 3, green): validate, then store with Status = Submitted.
    public Task<Result<int>> CreateAsync(string requesterId, CreateRequestDto request, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();
}
