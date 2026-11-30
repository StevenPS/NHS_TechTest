using ClinicSpace.Domain.Auth;
using ClinicSpace.Domain.Common;
using ClinicSpace.Domain.Requests;
using ClinicSpace.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Infrastructure.Requests;

public sealed class RequestService(AppDbContext db, TimeProvider timeProvider) : IRequestService
{
    public async Task<Result<int>> CreateAsync(
        string requesterId, CreateRequestDto request, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var errors = new Dictionary<string, string[]>();

        void Fail(string field, string message) => errors[field] = [message];

        RequireText(request.CostCode, nameof(CreateRequestDto.CostCode), "Cost code",
            ClinicalSpaceRequest.CostCodeMaxLength, Fail);
        RequireText(request.BudgetHolderName, nameof(CreateRequestDto.BudgetHolderName), "Budget holder name",
            ClinicalSpaceRequest.BudgetHolderNameMaxLength, Fail);
        if (RequireText(request.BudgetHolderEmail, nameof(CreateRequestDto.BudgetHolderEmail), "Budget holder email",
                ClinicalSpaceRequest.BudgetHolderEmailMaxLength, Fail)
            && !IsEmailAddress(request.BudgetHolderEmail!))
        {
            Fail(nameof(CreateRequestDto.BudgetHolderEmail), "Enter a valid email address for the budget holder.");
        }

        if (request.AdditionalRequirements?.Length > ClinicalSpaceRequest.AdditionalRequirementsMaxLength)
        {
            Fail(nameof(CreateRequestDto.AdditionalRequirements),
                $"Additional requirements must be {ClinicalSpaceRequest.AdditionalRequirementsMaxLength} characters or fewer.");
        }

        if (!await db.Buildings.AnyAsync(b => b.Id == request.BuildingId, cancellationToken))
        {
            Fail(nameof(CreateRequestDto.BuildingId), "Choose a building.");
        }

        if (request.Start < now)
        {
            Fail(nameof(CreateRequestDto.Start), "Start must be in the future.");
        }

        if (request.End <= request.Start)
        {
            Fail(nameof(CreateRequestDto.End), "End must be after the start.");
        }

        if (!request.TermsAccepted)
        {
            Fail(nameof(CreateRequestDto.TermsAccepted), "You must accept the terms and conditions.");
        }

        if (errors.Count > 0)
        {
            return Result<int>.Invalid(errors);
        }

        var entity = new ClinicalSpaceRequest
        {
            RequesterId = requesterId,
            CostCode = request.CostCode!,
            BudgetHolderName = request.BudgetHolderName!,
            BudgetHolderEmail = request.BudgetHolderEmail!,
            BuildingId = request.BuildingId,
            Start = request.Start,
            End = request.End,
            SinkRequired = request.SinkRequired,
            ClinicalCouchRequired = request.ClinicalCouchRequired,
            AdditionalRequirements = request.AdditionalRequirements,
            TermsAcceptedAt = now,
            Status = RequestStatus.Submitted,
        };

        db.Requests.Add(entity);
        await db.SaveChangesAsync(cancellationToken);

        return Result<int>.Success(entity.Id);
    }

    public async Task<IReadOnlyList<RequestSummaryDto>> GetMyRequestsAsync(
        string requesterId, CancellationToken cancellationToken = default) =>
        await (
                from r in db.Requests
                where r.RequesterId == requesterId
                join b in db.Buildings on r.BuildingId equals b.Id
                join s in db.Sites on b.SiteId equals s.Id
                join g in db.Regions on s.RegionId equals g.Id
                // Ids are issued in insert order, which is CreatedAt order, and unlike DateTimeOffset
                // they can be sorted on by every provider (SQLite cannot ORDER BY a DateTimeOffset).
                orderby r.Id descending
                select new RequestSummaryDto
                {
                    Id = r.Id,
                    RegionName = g.Name,
                    SiteName = s.Name,
                    BuildingName = b.Name,
                    Start = r.Start,
                    End = r.End,
                    Status = r.Status,
                    CreatedAt = r.CreatedAt,
                })
            .ToListAsync(cancellationToken);

    public async Task<RequestDetailDto?> GetByIdAsync(
        int id, CurrentUser viewer, CancellationToken cancellationToken = default)
    {
        var canSeeAll = viewer.Role == Roles.Admin;

        return await (
                from r in db.Requests
                where r.Id == id && (canSeeAll || r.RequesterId == viewer.Id)
                join u in db.Users on r.RequesterId equals u.Id
                join b in db.Buildings on r.BuildingId equals b.Id
                join s in db.Sites on b.SiteId equals s.Id
                join g in db.Regions on s.RegionId equals g.Id
                join d in db.Users on r.DecidedByUserId equals d.Id into deciders
                from d in deciders.DefaultIfEmpty()
                select new RequestDetailDto
                {
                    Id = r.Id,
                    RequesterName = u.FullName,
                    RequesterEmail = u.Email ?? string.Empty,
                    CostCode = r.CostCode,
                    BudgetHolderName = r.BudgetHolderName,
                    BudgetHolderEmail = r.BudgetHolderEmail,
                    RegionName = g.Name,
                    SiteName = s.Name,
                    BuildingName = b.Name,
                    Start = r.Start,
                    End = r.End,
                    SinkRequired = r.SinkRequired,
                    ClinicalCouchRequired = r.ClinicalCouchRequired,
                    AdditionalRequirements = r.AdditionalRequirements,
                    Status = r.Status,
                    TermsAcceptedAt = r.TermsAcceptedAt,
                    CreatedAt = r.CreatedAt,
                    UpdatedAt = r.UpdatedAt,
                    DecidedByName = d == null ? null : d.FullName,
                    DecidedAt = r.DecidedAt,
                    ConcurrencyStamp = r.ConcurrencyStamp,
                })
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <summary>Checks a required, length-limited text field. Returns true when it passed.</summary>
    private static bool RequireText(
        string? value, string field, string label, int maxLength, Action<string, string> fail)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            fail(field, $"{label} is required.");
            return false;
        }

        if (value.Length > maxLength)
        {
            fail(field, $"{label} must be {maxLength} characters or fewer.");
            return false;
        }

        return true;
    }

    /// <summary>
    /// A deliberately simple check: one '@' with text either side and no whitespace. Whether the
    /// mailbox exists is not something a format check can tell.
    /// </summary>
    private static bool IsEmailAddress(string value)
    {
        var at = value.IndexOf('@');
        return at > 0
            && at == value.LastIndexOf('@')
            && at < value.Length - 1
            && !value.Any(char.IsWhiteSpace);
    }
}
