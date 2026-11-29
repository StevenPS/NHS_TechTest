using ClinicSpace.Domain.Locations;
using ClinicSpace.Infrastructure.Locations;
using ClinicSpace.Infrastructure.Persistence;
using ClinicSpace.Infrastructure.Tests.TestSupport;

namespace ClinicSpace.Infrastructure.Tests.Locations;

public sealed class LocationServiceTests : IDisposable
{
    private const int UnknownId = 999_999;

    private readonly SqliteTestDatabase _database = new();
    private readonly Region _north;
    private readonly Region _south;

    public LocationServiceTests()
    {
        // Added out of alphabetical order so the tests show the service sorts by name.
        _south = new Region
        {
            Name = "South",
            Sites =
            [
                new Site
                {
                    Name = "Southampton",
                    Buildings = [new Building { Name = "Elm House" }],
                },
            ],
        };
        _north = new Region
        {
            Name = "North",
            Sites =
            [
                new Site
                {
                    Name = "York",
                    Buildings = [new Building { Name = "Pine House" }, new Building { Name = "Ash House" }],
                },
                new Site { Name = "Leeds" },
            ],
        };

        using var context = _database.CreateContext();
        context.Regions.AddRange(_south, _north);
        context.SaveChanges();
    }

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task GetRegionsAsync_ReturnsAllRegionsOrderedByName()
    {
        await using var context = _database.CreateContext();

        var regions = await Service(context).GetRegionsAsync(TestContext.Current.CancellationToken);

        Assert.Equal([new LocationOption(_north.Id, "North"), new LocationOption(_south.Id, "South")], regions);
    }

    [Fact]
    public async Task GetSitesAsync_ReturnsOnlyThatRegionsSitesOrderedByName()
    {
        await using var context = _database.CreateContext();

        var sites = await Service(context).GetSitesAsync(_north.Id, TestContext.Current.CancellationToken);

        Assert.Equal(["Leeds", "York"], sites.Select(s => s.Name));
    }

    [Fact]
    public async Task GetSitesAsync_WhenRegionUnknown_ReturnsEmpty()
    {
        await using var context = _database.CreateContext();

        var sites = await Service(context).GetSitesAsync(UnknownId, TestContext.Current.CancellationToken);

        Assert.Empty(sites);
    }

    [Fact]
    public async Task GetBuildingsAsync_ReturnsOnlyThatSitesBuildingsOrderedByName()
    {
        await using var context = _database.CreateContext();
        var york = _north.Sites.Single(s => s.Name == "York");

        var buildings = await Service(context).GetBuildingsAsync(york.Id, TestContext.Current.CancellationToken);

        Assert.Equal(["Ash House", "Pine House"], buildings.Select(b => b.Name));
    }

    [Fact]
    public async Task GetBuildingsAsync_WhenSiteUnknown_ReturnsEmpty()
    {
        await using var context = _database.CreateContext();

        var buildings = await Service(context).GetBuildingsAsync(UnknownId, TestContext.Current.CancellationToken);

        Assert.Empty(buildings);
    }

    private static LocationService Service(AppDbContext context) => new(context);
}
