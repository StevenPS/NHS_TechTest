using ClinicSpace.Domain.Requests;
using ClinicSpace.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Infrastructure.Requests;

public sealed class AdminRequestService(AppDbContext db) : IAdminRequestService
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
}
