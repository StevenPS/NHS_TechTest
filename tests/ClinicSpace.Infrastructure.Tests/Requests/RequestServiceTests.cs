using ClinicSpace.Domain.Auth;
using ClinicSpace.Domain.Common;
using ClinicSpace.Domain.Locations;
using ClinicSpace.Domain.Requests;
using ClinicSpace.Infrastructure.Identity;
using ClinicSpace.Infrastructure.Requests;
using ClinicSpace.Infrastructure.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace ClinicSpace.Infrastructure.Tests.Requests;

public sealed class RequestServiceTests : IDisposable
{
    private const int UnknownBuildingId = 999_999;
    private const int UnknownRequestId = 999_999;

    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _time = new(Now);
    private readonly SqliteTestDatabase _database;
    private readonly AppUser _requester = NewUser("riley.green@example.nhs.uk", "Riley Green");
    private readonly AppUser _otherUser = NewUser("alex.evans@example.nhs.uk", "Alex Evans");
    private readonly AppUser _admin = NewUser("sam.patel@example.nhs.uk", "Sam Patel");
    private readonly Building _building = new() { Name = "Elm House" };
    private int _seeded;

    public RequestServiceTests()
    {
        _database = new SqliteTestDatabase(_time);

        using var context = _database.CreateContext();
        context.Users.AddRange(_requester, _otherUser, _admin);
        context.Regions.Add(new Region
        {
            Name = "North",
            Sites = [new Site { Name = "York", Buildings = [_building] }],
        });
        context.SaveChanges();
    }

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task CreateAsync_ValidRequest_PersistsItAsSubmitted()
    {
        var dto = ValidDto() with
        {
            SinkRequired = true,
            ClinicalCouchRequired = false,
            AdditionalRequirements = "Wheelchair access",
        };

        var result = await CreateAsync(_requester.Id, dto);

        Assert.True(result.Succeeded);
        var saved = await FindAsync(result.Value);
        Assert.Equal(RequestStatus.Submitted, saved.Status);
        Assert.Equal(dto.CostCode, saved.CostCode);
        Assert.Equal(dto.BudgetHolderName, saved.BudgetHolderName);
        Assert.Equal(dto.BudgetHolderEmail, saved.BudgetHolderEmail);
        Assert.Equal(_building.Id, saved.BuildingId);
        Assert.Equal(dto.Start, saved.Start);
        Assert.Equal(dto.End, saved.End);
        Assert.True(saved.SinkRequired);
        Assert.False(saved.ClinicalCouchRequired);
        Assert.Equal("Wheelchair access", saved.AdditionalRequirements);
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_StampsCreatedAtAndTermsAcceptedAtWithTheCurrentTime()
    {
        var result = await CreateAsync(_requester.Id, ValidDto());

        var saved = await FindAsync(result.Value);
        Assert.Equal(Now, saved.CreatedAt);
        Assert.Equal(Now, saved.TermsAcceptedAt);
        Assert.Null(saved.UpdatedAt);
    }

    [Fact]
    public async Task CreateAsync_SetsTheRequesterToTheCurrentUser()
    {
        // CreateRequestDto has no requester field, so the only source is the id the caller
        // passes in from the signed-in user.
        var result = await CreateAsync(_otherUser.Id, ValidDto());

        var saved = await FindAsync(result.Value);
        Assert.Equal(_otherUser.Id, saved.RequesterId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-60)]
    public async Task CreateAsync_EndNotAfterStart_IsRejected(int endMinutesAfterStart)
    {
        var dto = ValidDto();
        dto = dto with { End = dto.Start.AddMinutes(endMinutesAfterStart) };

        var result = await CreateAsync(_requester.Id, dto);

        AssertRejectedOnlyFor(result, nameof(CreateRequestDto.End));
        await AssertNothingSavedAsync();
    }

    [Fact]
    public async Task CreateAsync_StartInThePast_IsRejected()
    {
        var dto = ValidDto() with { Start = Now.AddMinutes(-1), End = Now.AddHours(1) };

        var result = await CreateAsync(_requester.Id, dto);

        AssertRejectedOnlyFor(result, nameof(CreateRequestDto.Start));
        await AssertNothingSavedAsync();
    }

    [Fact]
    public async Task CreateAsync_StartInThePast_UsesTheInjectedClock()
    {
        var dto = ValidDto();
        _time.SetUtcNow(dto.Start.AddMinutes(1));

        var result = await CreateAsync(_requester.Id, dto);

        AssertRejectedOnlyFor(result, nameof(CreateRequestDto.Start));
    }

    [Fact]
    public async Task CreateAsync_UnknownBuilding_IsRejected()
    {
        var result = await CreateAsync(_requester.Id, ValidDto() with { BuildingId = UnknownBuildingId });

        AssertRejectedOnlyFor(result, nameof(CreateRequestDto.BuildingId));
        await AssertNothingSavedAsync();
    }

    [Fact]
    public async Task CreateAsync_TermsNotAccepted_IsRejected()
    {
        var result = await CreateAsync(_requester.Id, ValidDto() with { TermsAccepted = false });

        AssertRejectedOnlyFor(result, nameof(CreateRequestDto.TermsAccepted));
        await AssertNothingSavedAsync();
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("@example.nhs.uk")]
    [InlineData("budget.holder@")]
    [InlineData("budget@holder@example.nhs.uk")]
    public async Task CreateAsync_InvalidBudgetHolderEmail_IsRejected(string email)
    {
        var result = await CreateAsync(_requester.Id, ValidDto() with { BudgetHolderEmail = email });

        AssertRejectedOnlyFor(result, nameof(CreateRequestDto.BudgetHolderEmail));
        await AssertNothingSavedAsync();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_MissingCostCode_IsRejected(string? value)
    {
        var result = await CreateAsync(_requester.Id, ValidDto() with { CostCode = value });

        AssertRejectedOnlyFor(result, nameof(CreateRequestDto.CostCode));
        await AssertNothingSavedAsync();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_MissingBudgetHolderName_IsRejected(string? value)
    {
        var result = await CreateAsync(_requester.Id, ValidDto() with { BudgetHolderName = value });

        AssertRejectedOnlyFor(result, nameof(CreateRequestDto.BudgetHolderName));
        await AssertNothingSavedAsync();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_MissingBudgetHolderEmail_IsRejected(string? value)
    {
        var result = await CreateAsync(_requester.Id, ValidDto() with { BudgetHolderEmail = value });

        AssertRejectedOnlyFor(result, nameof(CreateRequestDto.BudgetHolderEmail));
        await AssertNothingSavedAsync();
    }

    [Theory]
    [InlineData(nameof(CreateRequestDto.CostCode))]
    [InlineData(nameof(CreateRequestDto.BudgetHolderName))]
    [InlineData(nameof(CreateRequestDto.BudgetHolderEmail))]
    [InlineData(nameof(CreateRequestDto.AdditionalRequirements))]
    public async Task CreateAsync_FieldLongerThanItsMaximum_IsRejected(string field)
    {
        var dto = field switch
        {
            nameof(CreateRequestDto.CostCode) =>
                ValidDto() with { CostCode = new string('C', ClinicalSpaceRequest.CostCodeMaxLength + 1) },
            nameof(CreateRequestDto.BudgetHolderName) =>
                ValidDto() with { BudgetHolderName = new string('N', ClinicalSpaceRequest.BudgetHolderNameMaxLength + 1) },
            nameof(CreateRequestDto.BudgetHolderEmail) =>
                ValidDto() with { BudgetHolderEmail = EmailOfLength(ClinicalSpaceRequest.BudgetHolderEmailMaxLength + 1) },
            nameof(CreateRequestDto.AdditionalRequirements) =>
                ValidDto() with { AdditionalRequirements = new string('R', ClinicalSpaceRequest.AdditionalRequirementsMaxLength + 1) },
            _ => throw new ArgumentOutOfRangeException(nameof(field)),
        };

        var result = await CreateAsync(_requester.Id, dto);

        AssertRejectedOnlyFor(result, field);
        await AssertNothingSavedAsync();
    }

    [Fact]
    public async Task CreateAsync_FieldsAtTheirMaximumLength_AreAccepted()
    {
        var dto = ValidDto() with
        {
            CostCode = new string('C', ClinicalSpaceRequest.CostCodeMaxLength),
            BudgetHolderName = new string('N', ClinicalSpaceRequest.BudgetHolderNameMaxLength),
            BudgetHolderEmail = EmailOfLength(ClinicalSpaceRequest.BudgetHolderEmailMaxLength),
            AdditionalRequirements = new string('R', ClinicalSpaceRequest.AdditionalRequirementsMaxLength),
        };

        var result = await CreateAsync(_requester.Id, dto);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task CreateAsync_SeveralInvalidFields_ReturnsAnErrorForEachField()
    {
        var dto = new CreateRequestDto
        {
            CostCode = "",
            BudgetHolderName = "",
            BudgetHolderEmail = "not-an-email",
            BuildingId = UnknownBuildingId,
            Start = Now.AddHours(-2),
            End = Now.AddHours(-3),
            TermsAccepted = false,
        };

        var result = await CreateAsync(_requester.Id, dto);

        Assert.False(result.Succeeded);
        Assert.Equal(
            new[]
            {
                nameof(CreateRequestDto.BudgetHolderEmail),
                nameof(CreateRequestDto.BudgetHolderName),
                nameof(CreateRequestDto.BuildingId),
                nameof(CreateRequestDto.CostCode),
                nameof(CreateRequestDto.End),
                nameof(CreateRequestDto.Start),
                nameof(CreateRequestDto.TermsAccepted),
            },
            result.Errors.Keys.Order());
        Assert.All(result.Errors.Values, messages => Assert.NotEmpty(messages));
        await AssertNothingSavedAsync();
    }

    [Fact]
    public async Task GetMyRequestsAsync_ReturnsOnlyTheCallersRequests()
    {
        var mine = await SeedRequestAsync(_requester);
        await SeedRequestAsync(_otherUser);
        var alsoMine = await SeedRequestAsync(_requester);

        var requests = await GetMyRequestsAsync(_requester.Id);

        Assert.Equal(new[] { mine.Id, alsoMine.Id }.Order(), requests.Select(r => r.Id).Order());
    }

    [Fact]
    public async Task GetMyRequestsAsync_ReturnsNewestFirst()
    {
        // SeedRequestAsync moves the clock on after each save, so each request is newer than the last.
        var oldest = await SeedRequestAsync(_requester);
        var middle = await SeedRequestAsync(_requester);
        var newest = await SeedRequestAsync(_requester);

        var requests = await GetMyRequestsAsync(_requester.Id);

        Assert.Equal([newest.Id, middle.Id, oldest.Id], requests.Select(r => r.Id));
    }

    [Fact]
    public async Task GetMyRequestsAsync_IncludesLocationNamesAndStatus()
    {
        var seeded = await SeedRequestAsync(_requester);

        var summary = Assert.Single(await GetMyRequestsAsync(_requester.Id));

        Assert.Equal(
            new RequestSummaryDto
            {
                Id = seeded.Id,
                RegionName = "North",
                SiteName = "York",
                BuildingName = "Elm House",
                Start = seeded.Start,
                End = seeded.End,
                Status = RequestStatus.Submitted,
                CreatedAt = seeded.CreatedAt,
            },
            summary);
    }

    [Fact]
    public async Task GetMyRequestsAsync_NoRequests_ReturnsEmpty()
    {
        await SeedRequestAsync(_otherUser);

        Assert.Empty(await GetMyRequestsAsync(_requester.Id));
    }

    [Fact]
    public async Task GetByIdAsync_Owner_ReturnsTheFullRequest()
    {
        var seeded = await SeedRequestAsync(_requester);

        var detail = await GetByIdAsync(seeded.Id, Viewer(_requester, Roles.Requester));

        Assert.Equal(
            new RequestDetailDto
            {
                Id = seeded.Id,
                RequesterName = "Riley Green",
                RequesterEmail = "riley.green@example.nhs.uk",
                CostCode = seeded.CostCode,
                BudgetHolderName = seeded.BudgetHolderName,
                BudgetHolderEmail = seeded.BudgetHolderEmail,
                RegionName = "North",
                SiteName = "York",
                BuildingName = "Elm House",
                Start = seeded.Start,
                End = seeded.End,
                SinkRequired = seeded.SinkRequired,
                ClinicalCouchRequired = seeded.ClinicalCouchRequired,
                AdditionalRequirements = seeded.AdditionalRequirements,
                Status = RequestStatus.Submitted,
                TermsAcceptedAt = seeded.TermsAcceptedAt,
                CreatedAt = seeded.CreatedAt,
                UpdatedAt = null,
                ConcurrencyStamp = seeded.ConcurrencyStamp,
            },
            detail);
    }

    [Fact]
    public async Task GetByIdAsync_AnotherRequester_ReturnsNull()
    {
        // Null, not a "forbidden" result: another requester must not learn the request exists.
        var seeded = await SeedRequestAsync(_requester);

        var detail = await GetByIdAsync(seeded.Id, Viewer(_otherUser, Roles.Requester));

        Assert.Null(detail);
    }

    [Fact]
    public async Task GetByIdAsync_Admin_CanViewAnyRequest()
    {
        var seeded = await SeedRequestAsync(_requester);

        var detail = await GetByIdAsync(seeded.Id, Viewer(_admin, Roles.Admin));

        Assert.NotNull(detail);
        Assert.Equal(seeded.Id, detail.Id);
        Assert.Equal("Riley Green", detail.RequesterName);
    }

    [Fact]
    public async Task GetByIdAsync_Decided_IncludesWhoDecidedAndWhen()
    {
        var seeded = await SeedRequestAsync(_requester);
        var decidedAt = Now.AddHours(1);
        await using (var context = _database.CreateContext())
        {
            var request = await context.Requests.SingleAsync(r => r.Id == seeded.Id, TestContext.Current.CancellationToken);
            request.Status = RequestStatus.Accepted;
            request.DecidedByUserId = _admin.Id;
            request.DecidedAt = decidedAt;
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var detail = await GetByIdAsync(seeded.Id, Viewer(_requester, Roles.Requester));

        Assert.NotNull(detail);
        Assert.Equal(RequestStatus.Accepted, detail.Status);
        Assert.Equal("Sam Patel", detail.DecidedByName);
        Assert.Equal(decidedAt, detail.DecidedAt);
    }

    [Fact]
    public async Task GetByIdAsync_NotDecided_HasNoDecisionDetails()
    {
        var seeded = await SeedRequestAsync(_requester);

        var detail = await GetByIdAsync(seeded.Id, Viewer(_requester, Roles.Requester));

        Assert.NotNull(detail);
        Assert.Null(detail.DecidedByName);
        Assert.Null(detail.DecidedAt);
    }

    [Fact]
    public async Task GetByIdAsync_UnknownId_ReturnsNull()
    {
        var detail = await GetByIdAsync(UnknownRequestId, Viewer(_admin, Roles.Admin));

        Assert.Null(detail);
    }

    private CreateRequestDto ValidDto() => new()
    {
        CostCode = "CC-1234",
        BudgetHolderName = "Pat Jones",
        BudgetHolderEmail = "pat.jones@example.nhs.uk",
        BuildingId = _building.Id,
        Start = Now.AddDays(7),
        End = Now.AddDays(7).AddHours(3),
        TermsAccepted = true,
    };

    private async Task<Result<int>> CreateAsync(string requesterId, CreateRequestDto dto)
    {
        await using var context = _database.CreateContext();
        return await new RequestService(context, _time)
            .CreateAsync(requesterId, dto, TestContext.Current.CancellationToken);
    }

    private async Task<IReadOnlyList<RequestSummaryDto>> GetMyRequestsAsync(string requesterId)
    {
        await using var context = _database.CreateContext();
        return await new RequestService(context, _time)
            .GetMyRequestsAsync(requesterId, TestContext.Current.CancellationToken);
    }

    private async Task<RequestDetailDto?> GetByIdAsync(int id, CurrentUser viewer)
    {
        await using var context = _database.CreateContext();
        return await new RequestService(context, _time)
            .GetByIdAsync(id, viewer, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Stores a request directly, bypassing <see cref="RequestService.CreateAsync"/>, then moves the
    /// clock on a minute so the next one is newer. Each request gets distinct values.
    /// </summary>
    private async Task<ClinicalSpaceRequest> SeedRequestAsync(AppUser requester)
    {
        var n = ++_seeded;
        var start = Now.AddDays(n);
        var request = new ClinicalSpaceRequest
        {
            RequesterId = requester.Id,
            CostCode = $"CC-{n:0000}",
            BudgetHolderName = $"Budget Holder {n}",
            BudgetHolderEmail = $"budget.holder{n}@example.nhs.uk",
            BuildingId = _building.Id,
            Start = start,
            End = start.AddHours(2),
            SinkRequired = n % 2 == 0,
            ClinicalCouchRequired = n % 2 == 1,
            AdditionalRequirements = $"Requirement {n}",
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

    private static CurrentUser Viewer(AppUser user, string role) => new(user.Id, user.FullName, user.Email!, role);

    private async Task<ClinicalSpaceRequest> FindAsync(int id)
    {
        await using var context = _database.CreateContext();
        return await context.Requests.SingleAsync(r => r.Id == id, TestContext.Current.CancellationToken);
    }

    private async Task AssertNothingSavedAsync()
    {
        await using var context = _database.CreateContext();
        Assert.False(await context.Requests.AnyAsync(TestContext.Current.CancellationToken));
    }

    private static void AssertRejectedOnlyFor(Result<int> result, string field)
    {
        Assert.False(result.Succeeded);
        var (key, messages) = Assert.Single(result.Errors);
        Assert.Equal(field, key);
        Assert.NotEmpty(messages);
    }

    private static string EmailOfLength(int length)
    {
        const string domain = "@example.nhs.uk";
        return new string('e', length - domain.Length) + domain;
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
