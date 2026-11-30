using ClinicSpace.Domain.Common;
using ClinicSpace.Domain.Locations;
using ClinicSpace.Domain.Requests;
using ClinicSpace.Infrastructure.Email;
using ClinicSpace.Infrastructure.Identity;
using ClinicSpace.Infrastructure.Persistence;
using ClinicSpace.Infrastructure.Requests;
using ClinicSpace.Infrastructure.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace ClinicSpace.Infrastructure.Tests.Requests;

public sealed class AdminRequestServiceTests : IDisposable
{
    private const int UnknownRequestId = 999_999;

    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _time = new(Now);
    private readonly FakeEmailSender _email = new();
    private readonly SqliteTestDatabase _database;
    private readonly AppUser _riley = NewUser("riley.green@example.nhs.uk", "Riley Green");
    private readonly AppUser _alex = NewUser("alex.evans@example.nhs.uk", "Alex Evans");
    private readonly AppUser _admin = NewUser("sam.patel@example.nhs.uk", "Sam Patel");
    private readonly Building _elmHouse = new() { Name = "Elm House" };
    private readonly Building _harbourView = new() { Name = "Harbour View" };
    private int _seeded;

    public AdminRequestServiceTests()
    {
        _database = new SqliteTestDatabase(_time);

        using var context = _database.CreateContext();
        context.Users.AddRange(_riley, _alex, _admin);
        context.Regions.AddRange(
            new Region
            {
                Name = "North",
                Sites = [new Site { Name = "York", Buildings = [_elmHouse] }],
            },
            new Region
            {
                Name = "South",
                Sites = [new Site { Name = "Brighton", Buildings = [_harbourView] }],
            });
        context.SaveChanges();
    }

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task GetAllAsync_ReturnsRequestsFromEveryRequester()
    {
        var fromRiley = await SeedRequestAsync(_riley, _elmHouse);
        var fromAlex = await SeedRequestAsync(_alex, _harbourView);

        var requests = await GetAllAsync();

        Assert.Equal(new[] { fromRiley.Id, fromAlex.Id }.Order(), requests.Select(r => r.Id).Order());
    }

    [Fact]
    public async Task GetAllAsync_ReturnsNewestFirstAcrossRequesters()
    {
        // SeedRequestAsync moves the clock on after each save, so each request is newer than the last.
        var oldest = await SeedRequestAsync(_riley, _elmHouse);
        var middle = await SeedRequestAsync(_alex, _harbourView);
        var newest = await SeedRequestAsync(_riley, _harbourView);

        var requests = await GetAllAsync();

        Assert.Equal([newest.Id, middle.Id, oldest.Id], requests.Select(r => r.Id));
    }

    [Fact]
    public async Task GetAllAsync_IncludesRequesterLocationAndStatus()
    {
        var fromRiley = await SeedRequestAsync(_riley, _elmHouse);
        var fromAlex = await SeedRequestAsync(_alex, _harbourView);

        var requests = await GetAllAsync();

        Assert.Equal(
            new[]
            {
                new AdminRequestSummaryDto
                {
                    Id = fromAlex.Id,
                    RequesterName = "Alex Evans",
                    RequesterEmail = "alex.evans@example.nhs.uk",
                    RegionName = "South",
                    SiteName = "Brighton",
                    BuildingName = "Harbour View",
                    Start = fromAlex.Start,
                    End = fromAlex.End,
                    Status = RequestStatus.Submitted,
                    CreatedAt = fromAlex.CreatedAt,
                },
                new AdminRequestSummaryDto
                {
                    Id = fromRiley.Id,
                    RequesterName = "Riley Green",
                    RequesterEmail = "riley.green@example.nhs.uk",
                    RegionName = "North",
                    SiteName = "York",
                    BuildingName = "Elm House",
                    Start = fromRiley.Start,
                    End = fromRiley.End,
                    Status = RequestStatus.Submitted,
                    CreatedAt = fromRiley.CreatedAt,
                },
            },
            requests);
    }

    [Fact]
    public async Task GetAllAsync_NoRequests_ReturnsEmpty()
    {
        Assert.Empty(await GetAllAsync());
    }

    [Theory]
    [InlineData(RequestStatus.Submitted)]
    [InlineData(RequestStatus.Accepted)]
    [InlineData(RequestStatus.Rejected)]
    public async Task GetAllAsync_WithStatus_ReturnsOnlyRequestsWithThatStatus(RequestStatus status)
    {
        var submitted = await SeedRequestAsync(_riley, _elmHouse);
        var accepted = await SeedRequestAsync(_alex, _harbourView, RequestStatus.Accepted);
        var rejected = await SeedRequestAsync(_riley, _harbourView, RequestStatus.Rejected);
        var accepted2 = await SeedRequestAsync(_riley, _elmHouse, RequestStatus.Accepted);
        var expected = status switch
        {
            RequestStatus.Submitted => new[] { submitted.Id },
            RequestStatus.Accepted => [accepted2.Id, accepted.Id],
            _ => [rejected.Id],
        };

        var requests = await GetAllAsync(status);

        Assert.Equal(expected, requests.Select(r => r.Id));
    }

    [Fact]
    public async Task GetAllAsync_WithStatusNoneMatch_ReturnsEmpty()
    {
        await SeedRequestAsync(_riley, _elmHouse);

        Assert.Empty(await GetAllAsync(RequestStatus.Accepted));
    }

    [Fact]
    public async Task GetAllAsync_WithoutStatus_ReturnsEveryStatus()
    {
        await SeedRequestAsync(_riley, _elmHouse);
        await SeedRequestAsync(_alex, _harbourView, RequestStatus.Accepted);
        await SeedRequestAsync(_riley, _harbourView, RequestStatus.Rejected);

        var requests = await GetAllAsync(status: null);

        Assert.Equal(
            [RequestStatus.Rejected, RequestStatus.Accepted, RequestStatus.Submitted],
            requests.Select(r => r.Status));
    }

    [Fact]
    public async Task GetAllAsync_UndefinedStatus_IsInvalid()
    {
        var result = await GetAllResultAsync((RequestStatus)99, null);

        Assert.False(result.Succeeded);
        Assert.Contains("Status", result.Errors.Keys);
    }

    [Theory]
    [InlineData(AdminRequestSort.SubmittedDescending, new[] { 3, 2, 1 })]
    [InlineData(AdminRequestSort.SubmittedAscending, new[] { 1, 2, 3 })]
    [InlineData(AdminRequestSort.StartAscending, new[] { 2, 3, 1 })]
    [InlineData(AdminRequestSort.StartDescending, new[] { 1, 3, 2 })]
    public async Task GetAllAsync_WithSort_OrdersRequests(string sort, int[] expectedSeedOrder)
    {
        // Submitted in order 1, 2, 3; starting in order 2, 3, 1.
        var seeded = new[]
        {
            await SeedRequestAsync(_riley, _elmHouse, startInDays: 30),
            await SeedRequestAsync(_alex, _harbourView, startInDays: 10),
            await SeedRequestAsync(_riley, _harbourView, startInDays: 20),
        };

        var requests = await GetAllAsync(sort: sort);

        Assert.Equal(expectedSeedOrder.Select(n => seeded[n - 1].Id), requests.Select(r => r.Id));
    }

    [Fact]
    public async Task GetAllAsync_WithoutSort_IsNewestSubmittedFirst()
    {
        var older = await SeedRequestAsync(_riley, _elmHouse, startInDays: 10);
        var newer = await SeedRequestAsync(_alex, _harbourView, startInDays: 20);

        var requests = await GetAllAsync(sort: null);

        Assert.Equal([newer.Id, older.Id], requests.Select(r => r.Id));
    }

    [Fact]
    public async Task GetAllAsync_SortByStartWithTheSameStart_BreaksTiesBySubmittedOrder()
    {
        var first = await SeedRequestAsync(_riley, _elmHouse, startInDays: 10);
        var second = await SeedRequestAsync(_alex, _harbourView, startInDays: 10);

        Assert.Equal([first.Id, second.Id], (await GetAllAsync(sort: AdminRequestSort.StartAscending)).Select(r => r.Id));
        Assert.Equal([second.Id, first.Id], (await GetAllAsync(sort: AdminRequestSort.StartDescending)).Select(r => r.Id));
    }

    [Fact]
    public async Task GetAllAsync_WithStatusAndSort_FiltersThenSorts()
    {
        var acceptedLater = await SeedRequestAsync(_riley, _elmHouse, RequestStatus.Accepted, startInDays: 30);
        await SeedRequestAsync(_alex, _harbourView, startInDays: 5);
        var acceptedSooner = await SeedRequestAsync(_alex, _elmHouse, RequestStatus.Accepted, startInDays: 10);

        var requests = await GetAllAsync(RequestStatus.Accepted, AdminRequestSort.StartAscending);

        Assert.Equal([acceptedSooner.Id, acceptedLater.Id], requests.Select(r => r.Id));
    }

    [Theory]
    [InlineData("name")]
    [InlineData("createdAt")]
    [InlineData("Start")]
    [InlineData("--start")]
    [InlineData("+start")]
    [InlineData(" start")]
    [InlineData("")]
    public async Task GetAllAsync_UnknownSort_IsInvalid(string sort)
    {
        await SeedRequestAsync(_riley, _elmHouse);

        var result = await GetAllResultAsync(null, sort);

        Assert.False(result.Succeeded);
        Assert.Null(result.Value);
        var message = Assert.Single(Assert.Contains("Sort", result.Errors));
        Assert.All(AdminRequestSort.All, value => Assert.Contains(value, message));
    }

    [Theory]
    [InlineData(RequestDecision.Accept, RequestStatus.Accepted)]
    [InlineData(RequestDecision.Reject, RequestStatus.Rejected)]
    public async Task DecideAsync_Submitted_RecordsTheDecision(RequestDecision decision, RequestStatus expectedStatus)
    {
        var request = await SeedRequestAsync(_riley, _elmHouse);
        var decidedAt = _time.GetUtcNow();

        var outcome = await DecideAsync(request.Id, decision, request.ConcurrencyStamp);

        Assert.Equal(DecisionOutcome.Decided, outcome);
        var saved = await FindAsync(request.Id);
        Assert.Equal(expectedStatus, saved.Status);
        Assert.Equal(_admin.Id, saved.DecidedByUserId);
        Assert.Equal(decidedAt, saved.DecidedAt);
        Assert.Equal(decidedAt, saved.UpdatedAt);
        Assert.Equal(request.CreatedAt, saved.CreatedAt);
    }

    [Fact]
    public async Task DecideAsync_Submitted_ReplacesTheConcurrencyStamp()
    {
        var request = await SeedRequestAsync(_riley, _elmHouse);

        await DecideAsync(request.Id, RequestDecision.Accept, request.ConcurrencyStamp);

        Assert.NotEqual(request.ConcurrencyStamp, (await FindAsync(request.Id)).ConcurrencyStamp);
    }

    [Theory]
    [InlineData(RequestDecision.Accept, RequestStatus.Accepted)]
    [InlineData(RequestDecision.Reject, RequestStatus.Rejected)]
    public async Task DecideAsync_Submitted_EmailsTheRequesterOnce(RequestDecision decision, RequestStatus expectedStatus)
    {
        var request = await SeedRequestAsync(_riley, _elmHouse);

        await DecideAsync(request.Id, decision, request.ConcurrencyStamp);

        // EmailTemplateBuilderTests cover the wording; this checks the service passes the right details.
        var email = Assert.Single(_email.Sent);
        Assert.Equal(
            EmailTemplateBuilder.BuildDecision(new DecisionEmailModel
            {
                RequestId = request.Id,
                RequesterName = "Riley Green",
                RequesterEmail = "riley.green@example.nhs.uk",
                RegionName = "North",
                SiteName = "York",
                BuildingName = "Elm House",
                Start = request.Start,
                End = request.End,
                Outcome = expectedStatus,
            }),
            email);
    }

    [Fact]
    public async Task DecideAsync_EmailFails_KeepsTheDecision()
    {
        var request = await SeedRequestAsync(_riley, _elmHouse);
        _email.FailWith = new IOException("Disk full");

        var outcome = await DecideAsync(request.Id, RequestDecision.Accept, request.ConcurrencyStamp);

        Assert.Equal(DecisionOutcome.Decided, outcome);
        Assert.Equal(RequestStatus.Accepted, (await FindAsync(request.Id)).Status);
    }

    [Theory]
    [InlineData(RequestStatus.Accepted, RequestDecision.Reject)]
    [InlineData(RequestStatus.Rejected, RequestDecision.Accept)]
    [InlineData(RequestStatus.Accepted, RequestDecision.Accept)]
    public async Task DecideAsync_AlreadyDecided_ConflictsAndChangesNothing(RequestStatus current, RequestDecision decision)
    {
        var request = await SeedRequestAsync(_riley, _elmHouse, current);

        var outcome = await DecideAsync(request.Id, decision, request.ConcurrencyStamp);

        Assert.Equal(DecisionOutcome.Conflict, outcome);
        Assert.Empty(_email.Sent);
        var saved = await FindAsync(request.Id);
        Assert.Equal(current, saved.Status);
        Assert.Null(saved.DecidedByUserId);
        Assert.Null(saved.UpdatedAt);
    }

    [Fact]
    public async Task DecideAsync_StaleConcurrencyStamp_ConflictsAndChangesNothing()
    {
        var request = await SeedRequestAsync(_riley, _elmHouse);

        var outcome = await DecideAsync(request.Id, RequestDecision.Accept, Guid.NewGuid());

        Assert.Equal(DecisionOutcome.Conflict, outcome);
        Assert.Empty(_email.Sent);
        var saved = await FindAsync(request.Id);
        Assert.Equal(RequestStatus.Submitted, saved.Status);
        Assert.Null(saved.DecidedByUserId);
        Assert.Null(saved.DecidedAt);
    }

    [Fact]
    public async Task DecideAsync_SecondDecisionWithTheSameStamp_Conflicts()
    {
        // Two admins open the same request; the first to decide wins.
        var request = await SeedRequestAsync(_riley, _elmHouse);
        await DecideAsync(request.Id, RequestDecision.Accept, request.ConcurrencyStamp);

        var outcome = await DecideAsync(request.Id, RequestDecision.Reject, request.ConcurrencyStamp);

        Assert.Equal(DecisionOutcome.Conflict, outcome);
        Assert.Equal(RequestStatus.Accepted, (await FindAsync(request.Id)).Status);
        Assert.Single(_email.Sent);
    }

    [Fact]
    public async Task DecideAsync_UnknownId_IsNotFound()
    {
        var outcome = await DecideAsync(UnknownRequestId, RequestDecision.Accept, Guid.NewGuid());

        Assert.Equal(DecisionOutcome.NotFound, outcome);
        Assert.Empty(_email.Sent);
    }

    /// <summary>Lists requests, failing the test if the query is rejected.</summary>
    private async Task<IReadOnlyList<AdminRequestSummaryDto>> GetAllAsync(
        RequestStatus? status = null, string? sort = null)
    {
        var result = await GetAllResultAsync(status, sort);
        Assert.True(result.Succeeded, string.Join("; ", result.Errors.SelectMany(e => e.Value)));
        return result.Value!;
    }

    private async Task<Result<IReadOnlyList<AdminRequestSummaryDto>>> GetAllResultAsync(
        RequestStatus? status, string? sort)
    {
        await using var context = _database.CreateContext();
        return await CreateService(context).GetAllAsync(status, sort, TestContext.Current.CancellationToken);
    }

    private async Task<DecisionOutcome> DecideAsync(int id, RequestDecision decision, Guid concurrencyStamp)
    {
        await using var context = _database.CreateContext();
        return await CreateService(context)
            .DecideAsync(id, decision, concurrencyStamp, _admin.Id, TestContext.Current.CancellationToken);
    }

    private AdminRequestService CreateService(AppDbContext context) =>
        new(context, _time, _email, NullLogger<AdminRequestService>.Instance);

    private async Task<ClinicalSpaceRequest> FindAsync(int id)
    {
        await using var context = _database.CreateContext();
        return await context.Requests.AsNoTracking()
            .SingleAsync(r => r.Id == id, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Stores a request directly, then moves the clock on a minute so the next one is newer.
    /// Each request gets distinct values; by default each also starts a day after the last.
    /// </summary>
    private async Task<ClinicalSpaceRequest> SeedRequestAsync(
        AppUser requester,
        Building building,
        RequestStatus status = RequestStatus.Submitted,
        int? startInDays = null)
    {
        var n = ++_seeded;
        var start = Now.AddDays(startInDays ?? n);
        var request = new ClinicalSpaceRequest
        {
            RequesterId = requester.Id,
            CostCode = $"CC-{n:0000}",
            BudgetHolderName = $"Budget Holder {n}",
            BudgetHolderEmail = $"budget.holder{n}@example.nhs.uk",
            BuildingId = building.Id,
            Start = start,
            End = start.AddHours(2),
            TermsAcceptedAt = _time.GetUtcNow(),
            Status = status,
        };

        await using (var context = _database.CreateContext())
        {
            context.Requests.Add(request);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        _time.Advance(TimeSpan.FromMinutes(1));
        return request;
    }

    private static AppUser NewUser(string email, string fullName) => new()
    {
        UserName = email,
        NormalizedUserName = email.ToUpperInvariant(),
        Email = email,
        NormalizedEmail = email.ToUpperInvariant(),
        FullName = fullName,
    };
}
