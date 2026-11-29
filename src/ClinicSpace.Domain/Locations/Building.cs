namespace ClinicSpace.Domain.Locations;

/// <summary>A building on a site (<see cref="SiteId"/>). Names are unique within the site.</summary>
public class Building
{
    public const int NameMaxLength = 200;

    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int SiteId { get; set; }
}
