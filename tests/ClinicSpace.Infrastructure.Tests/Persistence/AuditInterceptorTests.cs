using ClinicSpace.Domain.Locations;
using ClinicSpace.Domain.Requests;
using ClinicSpace.Infrastructure.Identity;
using ClinicSpace.Infrastructure.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace ClinicSpace.Infrastructure.Tests.Persistence;

public sealed class AuditInterceptorTests : IDisposable
{
    private static readonly DateTimeOffset Created = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _time = new(Created);
    private readonly SqliteTestDatabase _database;
    private readonly int _requestId;

    public AuditInterceptorTests()
    {
        _database = new SqliteTestDatabase(_time);

        // A ClinicalSpaceRequest is the auditable entity; it needs a user and a building to point at.
        var user = new AppUser { UserName = "riley.green@example.nhs.uk", Email = "riley.green@example.nhs.uk" };
        var building = new Building { Name = "Elm House" };
        var request = new ClinicalSpaceRequest
        {
            RequesterId = user.Id,
            CostCode = "CC-1234",
            BudgetHolderName = "Pat Jones",
            BudgetHolderEmail = "pat.jones@example.nhs.uk",
            Start = Created.AddDays(7),
            End = Created.AddDays(7).AddHours(3),
            TermsAcceptedAt = Created,
        };

        using var context = _database.CreateContext();
        context.Users.Add(user);
        context.Regions.Add(new Region { Name = "North", Sites = [new Site { Name = "York", Buildings = [building] }] });
        context.SaveChanges();
        request.BuildingId = building.Id;
        context.Requests.Add(request);
        context.SaveChanges();
        _requestId = request.Id;
    }

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task Add_SetsCreatedAtAndLeavesUpdatedAtEmpty()
    {
        var saved = await LoadAsync();

        Assert.Equal(Created, saved.CreatedAt);
        Assert.Null(saved.UpdatedAt);
    }

    [Fact]
    public async Task Modify_SetsUpdatedAtAndKeepsCreatedAt()
    {
        var ct = TestContext.Current.CancellationToken;
        _time.Advance(TimeSpan.FromHours(2));

        await using (var context = _database.CreateContext())
        {
            var request = await context.Requests.SingleAsync(r => r.Id == _requestId, ct);
            request.CostCode = "CC-9999";
            request.CreatedAt = DateTimeOffset.MinValue; // must be ignored
            await context.SaveChangesAsync(ct);
        }

        var saved = await LoadAsync();
        Assert.Equal(Created, saved.CreatedAt);
        Assert.Equal(Created.AddHours(2), saved.UpdatedAt);
    }

    [Fact]
    public void Modify_WithSynchronousSaveChanges_SetsUpdatedAt()
    {
        _time.Advance(TimeSpan.FromHours(1));

        using (var context = _database.CreateContext())
        {
            context.Requests.Single(r => r.Id == _requestId).CostCode = "CC-9999";
            context.SaveChanges();
        }

        using var verify = _database.CreateContext();
        Assert.Equal(Created.AddHours(1), verify.Requests.Single(r => r.Id == _requestId).UpdatedAt);
    }

    private async Task<ClinicalSpaceRequest> LoadAsync()
    {
        await using var context = _database.CreateContext();
        return await context.Requests.SingleAsync(r => r.Id == _requestId, TestContext.Current.CancellationToken);
    }
}
