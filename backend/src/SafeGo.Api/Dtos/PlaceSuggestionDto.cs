namespace SafeGo.Api.Dtos;

/// <summary>One place returned by GET /api/geo/search.</summary>
public class PlaceSuggestionDto
{
    /// <summary>Short label shown in the picker, e.g. "G-11 Markaz".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Full Nominatim display name (street, city, country).</summary>
    public string Label { get; set; } = string.Empty;

    public double Lat { get; set; }
    public double Lng { get; set; }
}
