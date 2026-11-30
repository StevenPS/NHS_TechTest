using ClinicSpace.Domain.Email;
using ClinicSpace.Domain.Requests;
using ClinicSpace.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ClinicSpace.Infrastructure.Requests;

public sealed class AdminRequestService(
    AppDbContext db,
    TimeProvider timeProvider,
    IEmailSender emailSender,
    ILogger<AdminRequestService> logger) : IAdminRequestService
{
    public async Task<IReadOnlyList<AdminRequestSummaryDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await (
                from r in db.Requests
                join u in db.Users on r.RequesterId equals u.Id
                join b in db.Buildings on r.BuildingId equals b.Id
                join s in db.Sites on b.SiteId equals s.Id
                join g in db.Regions on s.RegionId equals g.Id
                // Id order is CreatedAt order; see RequestService.GetMyRequestsAsync.
                orderby r.Id descending
                select new AdminRequestSummaryDto
                {
                    Id = r.Id,
                    RequesterName = u.FullName,
                    RequesterEmail = u.Email ?? string.Empty,
                    RegionName = g.Name,
                    SiteName = s.Name,
                    BuildingName = b.Name,
                    Start = r.Start,
                    End = r.End,
                    Status = r.Status,
                    CreatedAt = r.CreatedAt,
                })
            .ToListAsync(cancellationToken);

    // TODO (Step 6, green): check Submitted + stamp, record the decision, save, then email the requester.
    public Task<DecisionOutcome> DecideAsync(
        int id,
        RequestDecision decision,
        Guid concurrencyStamp,
        string adminId,
        CancellationToken cancellationToken = default)
    {
        _ = (timeProvider, emailSender, logger);
        throw new NotImplementedException();
    }
}
