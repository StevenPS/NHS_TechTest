using ClinicSpace.Domain.Locations;
using ClinicSpace.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Infrastructure.Locations;

/// <summary>A row from the Buildings sheet of the exercise data spreadsheet.</summary>
public sealed record DemoLocation(string Region, string Site, string Building);

/// <summary>
/// Creates the Region → Site → Building hierarchy for local development. Safe to run on every start:
/// it only adds what is missing and never changes existing locations.
/// </summary>
public sealed class LocationDevDataSeeder(AppDbContext context)
{
    /// <summary>The rows from <c>docs/Practical Exercise Data - Applications Developer B6.xlsx</c> (Buildings sheet).</summary>
    public static IReadOnlyList<DemoLocation> DemoLocations { get; } =
    [
        new("Staffordshire", "Stafford Community Health Hub", "Alder House"),
        new("Staffordshire", "Stafford Community Health Hub", "Birch House"),
        new("Staffordshire", "Cannock Wellbeing Campus", "Cedar House"),
        new("Staffordshire", "Cannock Wellbeing Campus", "Hawthorn House"),
        new("Shropshire", "Shrewsbury Integrated Care Centre", "Rowan House"),
        new("Shropshire", "Shrewsbury Integrated Care Centre", "Willow House"),
        new("Shropshire", "Oswestry Community Clinic", "Sycamore House"),
        new("Shropshire", "Oswestry Community Clinic", "Beech House"),
        new("West Midlands", "Birmingham South Health Centre", "Chestnut House"),
        new("West Midlands", "Birmingham South Health Centre", "Linden House"),
        new("West Midlands", "Dudley Community Hospital Site", "Maple House"),
        new("West Midlands", "Dudley Community Hospital Site", "Oak House"),
        new("Worcestershire", "Worcester Riverside Clinic", "Ash House"),
        new("Worcestershire", "Worcester Riverside Clinic", "Elm House"),
        new("Worcestershire", "Redditch Health & Wellbeing Centre", "Juniper House"),
        new("Worcestershire", "Redditch Health & Wellbeing Centre", "Yew House"),
        new("Warwickshire", "Nuneaton Wellbeing Hub", "Hazel House"),
        new("Warwickshire", "Nuneaton Wellbeing Hub", "Ivy House"),
        new("Warwickshire", "Leamington Spa Community Clinic", "Heather House"),
        new("Warwickshire", "Leamington Spa Community Clinic", "Bracken House"),
        new("Derbyshire", "Derby City Health Hub", "Fern House"),
        new("Derbyshire", "Derby City Health Hub", "Meadow House"),
        new("Derbyshire", "Chesterfield Community Clinic", "Brook House"),
        new("Derbyshire", "Chesterfield Community Clinic", "Riverside House"),
        new("Nottinghamshire", "Nottingham North Community Centre", "Hilltop House"),
        new("Nottinghamshire", "Nottingham North Community Centre", "Parkview House"),
        new("Nottinghamshire", "Mansfield Health Hub", "Orchard House"),
        new("Nottinghamshire", "Mansfield Health Hub", "Rosewood House"),
        new("Leicestershire", "Leicester Central Clinic", "Stonebridge House"),
        new("Leicestershire", "Leicester Central Clinic", "Kingsgate House"),
        new("Leicestershire", "Loughborough Health Campus", "Queensgate House"),
        new("Leicestershire", "Loughborough Health Campus", "Regent House"),
        new("Northamptonshire", "Northampton East Clinic", "Victoria House"),
        new("Northamptonshire", "Northampton East Clinic", "Churchill House"),
        new("Northamptonshire", "Kettering Community Health Hub", "Cavendish House"),
        new("Northamptonshire", "Kettering Community Health Hub", "Lichfield House"),
        new("Lincolnshire", "Lincoln City Clinic", "Tamworth House"),
        new("Lincolnshire", "Lincoln City Clinic", "Trent House"),
        new("Lincolnshire", "Boston Community Health Centre", "Severn House"),
        new("Lincolnshire", "Boston Community Health Centre", "Avon House"),
        new("Herefordshire", "Hereford Community Clinic", "Meridian House"),
        new("Herefordshire", "Hereford Community Clinic", "Northgate House"),
        new("Herefordshire", "Ross-on-Wye Health Hub", "Southgate House"),
        new("Herefordshire", "Ross-on-Wye Health Hub", "Westfield House"),
    ];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        // The whole hierarchy is small, so load it once and add the missing pieces in memory.
        var regions = await context.Regions
            .Include(r => r.Sites)
            .ThenInclude(s => s.Buildings)
            .ToListAsync(cancellationToken);

        foreach (var demo in DemoLocations)
        {
            var region = regions.SingleOrDefault(r => r.Name == demo.Region);
            if (region is null)
            {
                region = new Region { Name = demo.Region };
                regions.Add(region);
                context.Regions.Add(region);
            }

            var site = region.Sites.SingleOrDefault(s => s.Name == demo.Site);
            if (site is null)
            {
                site = new Site { Name = demo.Site };
                region.Sites.Add(site);
            }

            if (!site.Buildings.Any(b => b.Name == demo.Building))
            {
                site.Buildings.Add(new Building { Name = demo.Building });
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
