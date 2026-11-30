using ClinicSpace.Domain.Locations;
using ClinicSpace.Domain.Requests;
using ClinicSpace.Infrastructure.Identity;
using ClinicSpace.Infrastructure.Requests;
using ClinicSpace.Infrastructure.Tests.TestSupport;
using Microsoft.Extensions.Time.Testing;

namespace ClinicSpace.Infrastructure.Tests.Requests;

public sealed class AdminRequestServiceTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _time = new(Now);
    private readonly SqliteTestDatabase _database;
    private readonly AppUser _riley = NewUser("riley.green@example.nhs.uk", "Riley Green");
    private readonly AppUser _alex = NewUser("alex.evans@example.nhs.uk", "Alex Evans");
    private readonly Building _elmHouse = new() { Name = "Elm House" };
    private readonly Building _harbourView = new() { Name = "Harbour View" };
    private int _seeded;

    public AdminRequestServiceTests()
    {
        _database = new SqliteTestDatabase(_time);

        using var context = _database.CreateContext();
        context.Users.AddRange(_riley, _alex);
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

    private async Task<IReadOnlyList<AdminRequestSummaryDto>> GetAllAsync()
    {
        await using var context = _database.CreateContext();
        return await new AdminRequestService(context).GetAllAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Stores a request directly, then moves the clock on a minute so the next one is newer.
    /// Each request gets distinct values.
    /// </summary>
    private async Task<ClinicalSpaceRequest> SeedRequestAsync(AppUser requester, Building building)
    {
        var n = ++_seeded;
        var start = Now.AddDays(n);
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
            Status = RequestStatus.Submitted,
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
