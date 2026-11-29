using ClinicSpace.Domain.Locations;
using ClinicSpace.Infrastructure.Locations;
using ClinicSpace.Infrastructure.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Infrastructure.Tests.Locations;

public class LocationDevDataSeederTests
{
    [Fact]
    public async Task SeedAsync_CreatesEveryBuildingUnderItsSiteAndRegion()
    {
        using var database = new SqliteTestDatabase();
        var ct = TestContext.Current.CancellationToken;
        await using (var context = database.CreateContext())
        {
            await new LocationDevDataSeeder(context).SeedAsync(ct);
        }

        await using var verify = database.CreateContext();
        var seeded = await (
            from r in verify.Regions
            from s in r.Sites
            from b in s.Buildings
            select new DemoLocation(r.Name, s.Name, b.Name)).ToListAsync(ct);
        Assert.Equal(44, LocationDevDataSeeder.DemoLocations.Count);
        Assert.Equal(LocationDevDataSeeder.DemoLocations.Count, seeded.Count);
        foreach (var demo in LocationDevDataSeeder.DemoLocations)
        {
            Assert.Contains(demo, seeded);
        }
    }

    [Fact]
    public async Task SeedAsync_CreatesEachRegionOnce()
    {
        using var database = new SqliteTestDatabase();
        var ct = TestContext.Current.CancellationToken;
        await using (var context = database.CreateContext())
        {
            await new LocationDevDataSeeder(context).SeedAsync(ct);
        }

        await using var verify = database.CreateContext();
        Assert.Equal(11, await verify.Regions.CountAsync(ct));
    }

    [Fact]
    public async Task SeedAsync_CreatesEachSiteOnce()
    {
        using var database = new SqliteTestDatabase();
        var ct = TestContext.Current.CancellationToken;
        await using (var context = database.CreateContext())
        {
            await new LocationDevDataSeeder(context).SeedAsync(ct);
        }

        await using var verify = database.CreateContext();
        Assert.Equal(22, await verify.Sites.CountAsync(ct));
    }

    [Fact]
    public async Task SeedAsync_RunTwice_DoesNotDuplicateLocations()
    {
        using var database = new SqliteTestDatabase();
        var ct = TestContext.Current.CancellationToken;
        await using (var context = database.CreateContext())
        {
            await new LocationDevDataSeeder(context).SeedAsync(ct);
        }
        await using (var context = database.CreateContext())
        {
            await new LocationDevDataSeeder(context).SeedAsync(ct);
        }

        await using var verify = database.CreateContext();
        Assert.Equal(11, await verify.Regions.CountAsync(ct));
        Assert.Equal(22, await verify.Sites.CountAsync(ct));
        Assert.Equal(LocationDevDataSeeder.DemoLocations.Count, await verify.Buildings.CountAsync(ct));
    }

    [Fact]
    public async Task SeedAsync_WhenSomeLocationsExist_AddsOnlyTheMissingOnes()
    {
        using var database = new SqliteTestDatabase();
        var ct = TestContext.Current.CancellationToken;
        await using (var context = database.CreateContext())
        {
            context.Regions.Add(new Region
            {
                Name = "Staffordshire",
                Sites =
                [
                    new Site
                    {
                        Name = "Stafford Community Health Hub",
                        Buildings = [new Building { Name = "Alder House" }],
                    },
                ],
            });
            await context.SaveChangesAsync(ct);
        }

        await using (var context = database.CreateContext())
        {
            await new LocationDevDataSeeder(context).SeedAsync(ct);
        }

        await using var verify = database.CreateContext();
        Assert.Equal(11, await verify.Regions.CountAsync(ct));
        Assert.Equal(22, await verify.Sites.CountAsync(ct));
        Assert.Equal(LocationDevDataSeeder.DemoLocations.Count, await verify.Buildings.CountAsync(ct));
        Assert.Equal(2, await verify.Sites
            .Where(s => s.Name == "Stafford Community Health Hub")
            .SelectMany(s => s.Buildings)
            .CountAsync(ct));
    }
}
