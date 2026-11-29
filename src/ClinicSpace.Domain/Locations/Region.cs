namespace ClinicSpace.Domain.Locations;

/// <summary>Top level of the location hierarchy: Region → Site → Building. Names are unique.</summary>
public class Region
{
    public const int NameMaxLength = 200;

    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public List<Site> Sites { get; set; } = [];
}
