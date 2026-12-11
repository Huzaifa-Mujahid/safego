using SafeGo.Api.Dtos;

namespace SafeGo.Api.Geo;

/// <summary>
/// A small, verified index of Pakistani landmarks.
///
/// Two jobs:
///   1. Instant typeahead — results appear without waiting for the network.
///   2. Last-resort fallback — if the public geocoders are unreachable the
///      picker still returns real, routable coordinates.
///
/// Every coordinate below was returned by OpenStreetMap (Nominatim) for the
/// named place, so they are real map points (never invented).
/// Lookup time: O(n) over a fixed 33-entry list, i.e. O(1).
/// </summary>
public static class LocalPlaces
{
    public static readonly IReadOnlyList<PlaceSuggestionDto> Catalog = new[]
    {
        P("G-11 Markaz", "Islamabad", 33.6687742, 72.9989071),
        P("F-10 Markaz", "Islamabad", 33.6958973, 73.0124707),
        P("Blue Area", "Islamabad", 33.7220531, 73.0787936),
        P("Aabpara Market", "Islamabad", 33.7069632, 73.0872277),
        P("Centaurus Mall", "Islamabad", 33.7078937, 73.0498666),
        P("Daman-e-Koh", "Islamabad", 33.7392849, 73.0556102),
        P("I-8 Markaz", "Islamabad", 33.6679013, 73.0745439),
        P("Islamabad Airport", "Islamabad", 33.5515328, 72.8256064),
        P("Saddar Rawalpindi", "Rawalpindi", 33.5915446, 73.0537210),
        P("Liberty Market", "Lahore", 31.5118161, 74.3461589),
        P("Johar Town", "Lahore", 31.4631615, 74.2939169),
        P("Minar-e-Pakistan", "Lahore", 31.5925559, 74.3094848),
        P("Badshahi Mosque", "Lahore", 31.5881260, 74.3093528),
        P("Model Town", "Lahore", 31.4836270, 74.3259916),
        P("Gulberg", "Lahore", 31.5198640, 74.3464941),
        P("Emporium Mall", "Lahore", 31.4668285, 74.2658473),
        P("Lahore Airport", "Lahore", 31.5194982, 74.4010236),
        P("Clifton Beach", "Karachi", 24.8105323, 67.0103862),
        P("Saddar Karachi", "Karachi", 24.8605712, 67.0317406),
        P("Gulshan-e-Iqbal", "Karachi", 24.9067294, 67.0986573),
        P("Tariq Road", "Karachi", 24.8738928, 67.0613675),
        P("NED University", "Karachi", 24.8534922, 67.0149611),
        P("Karachi Airport", "Karachi", 24.9058248, 67.1614489),
        P("Dolmen Mall", "Karachi", 24.8021172, 67.0302623),
        P("Clock Tower", "Faisalabad", 31.4187077, 73.0790905),
        P("D Ground", "Faisalabad", 31.4074144, 73.1106106),
        P("University of Peshawar", "Peshawar", 34.0105547, 71.4833157),
        P("Islamia College", "Peshawar", 33.9998723, 71.4761197),
        P("Ghanta Ghar", "Multan", 30.1988297, 71.4679573),
        P("Quetta Cantt", "Quetta", 30.2266970, 67.0456213),
        P("Hyderabad", "Hyderabad", 25.4075358, 68.3613456),
        P("Sialkot", "Sialkot", 32.4944866, 74.5415636),
        P("Gujranwala", "Gujranwala", 32.1525312, 74.1933745),
    };

    // Shown when the search box is empty, so every launch starts with useful places.
    private static readonly string[] FeaturedNames =
    {
        "G-11 Markaz", "F-10 Markaz", "Blue Area", "Liberty Market",
        "Johar Town", "Clifton Beach", "Saddar Rawalpindi", "Clock Tower",
    };

    /// <summary>Case-insensitive match on the place name and its city.</summary>
    public static List<PlaceSuggestionDto> Match(string query, int limit)
    {
        if (string.IsNullOrWhiteSpace(query))
            return Featured(limit);

        string trimmed = query.Trim();

        // Every word must appear, so "Rawalpindi Saddar" finds "Saddar Rawalpindi".
        // Punctuation is ignored, so "g11" also finds "G-11 Markaz".
        var tokens = trimmed
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(Normalize)
            .Where(token => token.Length > 0)
            .ToList();

        if (tokens.Count == 0)
            return Featured(limit);

        string queryKey = Normalize(trimmed);

        return Catalog
            .Where(p =>
            {
                string key = Normalize($"{p.Name} {p.Label}");
                return tokens.All(key.Contains);
            })
            .OrderByDescending(p => Normalize(p.Name).StartsWith(queryKey))
            .Take(limit)
            .ToList();
    }

    public static List<PlaceSuggestionDto> Featured(int limit)
        => FeaturedNames
            .Select(name => Catalog.First(p => p.Name == name))
            .Take(limit)
            .ToList();

    /// <summary>Nearest catalog place to a coordinate, if it is within <paramref name="maxMetres"/>.</summary>
    public static PlaceSuggestionDto? Nearest(double lat, double lng, double maxMetres)
    {
        PlaceSuggestionDto? best = null;
        double bestDistance = maxMetres;

        foreach (var place in Catalog)
        {
            double distance = Haversine(lat, lng, place.Lat, place.Lng);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = place;
            }
        }

        return best;
    }

    public static double Haversine(double lat1, double lng1, double lat2, double lng2)
    {
        const double earthRadius = 6_371_000.0;
        double dLat = (lat2 - lat1) * Math.PI / 180.0;
        double dLng = (lng2 - lng1) * Math.PI / 180.0;

        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                 + Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0)
                   * Math.Sin(dLng / 2) * Math.Sin(dLng / 2);

        return 2 * earthRadius * Math.Asin(Math.Min(1.0, Math.Sqrt(a)));
    }

    private static PlaceSuggestionDto P(string name, string city, double lat, double lng) => new()
    {
        Name = name,
        Label = $"{name}, {city}, Pakistan",
        Lat = lat,
        Lng = lng,
    };

    // Lowercase letters and digits only: "G-11 Markaz" -> "g11markaz".
    private static string Normalize(string value)
    {
        var buffer = new char[value.Length];
        int length = 0;

        foreach (char c in value)
        {
            if (char.IsLetterOrDigit(c))
                buffer[length++] = char.ToLowerInvariant(c);
        }

        return new string(buffer, 0, length);
    }
}
