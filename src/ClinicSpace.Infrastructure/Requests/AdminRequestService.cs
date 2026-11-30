using ClinicSpace.Domain.Common;
using ClinicSpace.Domain.Email;
using ClinicSpace.Domain.Requests;
using ClinicSpace.Infrastructure.Email;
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
    public async Task<Result<IReadOnlyList<AdminRequestSummaryDto>>> GetAllAsync(
        RequestStatus? status = null,
        string? sort = null,
        CancellationToken cancellationToken = default) =>
        Result<IReadOnlyList<AdminRequestSummaryDto>>.Success(await (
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
            .ToListAsync(cancellationToken));

    public async Task<DecisionOutcome> DecideAsync(
        int id,
        RequestDecision decision,
        Guid concurrencyStamp,
        string adminId,
        CancellationToken cancellationToken = default)
    {
        var status = decision switch
        {
            RequestDecision.Accept => RequestStatus.Accepted,
            RequestDecision.Reject => RequestStatus.Rejected,
            _ => throw new ArgumentOutOfRangeException(nameof(decision), decision, null),
        };

        var request = await db.Requests.SingleOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (request is null)
        {
            return DecisionOutcome.NotFound;
        }

        if (request.Status != RequestStatus.Submitted || request.ConcurrencyStamp != concurrencyStamp)
        {
            return DecisionOutcome.Conflict;
        }

        request.Status = status;
        request.DecidedByUserId = adminId;
        request.DecidedAt = timeProvider.GetUtcNow();
        request.ConcurrencyStamp = Guid.NewGuid();

        try
        {
            // The stamp is a concurrency token, so this also fails if another admin decided the
            // request between the read above and this save.
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return DecisionOutcome.Conflict;
        }

        await NotifyRequesterAsync(id);
        return DecisionOutcome.Decided;
    }

    /// <summary>
    /// Emails the requester the decision. The decision is already saved, so a failure here is logged
    /// rather than thrown, and the email is not cancelled if the caller goes away. A production system
    /// would write an outbox row in the same transaction instead; see the README trade-offs.
    /// </summary>
    private async Task NotifyRequesterAsync(int id)
    {
        try
        {
            var model = await (
                    from r in db.Requests
                    where r.Id == id
                    join u in db.Users on r.RequesterId equals u.Id
                    join b in db.Buildings on r.BuildingId equals b.Id
                    join s in db.Sites on b.SiteId equals s.Id
                    join g in db.Regions on s.RegionId equals g.Id
                    select new DecisionEmailModel
                    {
                        RequestId = r.Id,
                        RequesterName = u.FullName,
                        RequesterEmail = u.Email ?? string.Empty,
                        RegionName = g.Name,
                        SiteName = s.Name,
                        BuildingName = b.Name,
                        Start = r.Start,
                        End = r.End,
                        Outcome = r.Status,
                    })
                .SingleAsync(CancellationToken.None);

            await emailSender.SendAsync(EmailTemplateBuilder.BuildDecision(model), CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Request {RequestId} was decided but the requester could not be emailed", id);
        }
    }
}
