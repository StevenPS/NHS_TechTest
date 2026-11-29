namespace ClinicSpace.Domain.Locations;

/// <summary>A site within a region (<see cref="RegionId"/>). Names are unique within the region.</summary>
public class Site
{
    public const int NameMaxLength = 200;

    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int RegionId { get; set; }

    public List<Building> Buildings { get; set; } = [];
}
