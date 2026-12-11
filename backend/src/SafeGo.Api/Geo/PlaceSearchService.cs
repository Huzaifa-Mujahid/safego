using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using SafeGo.Api.Dtos;

namespace SafeGo.Api.Geo;

/// <summary>
/// Forward geocoding (name -> coordinates) through OpenStreetMap Nominatim.
/// Free and key-less; the public instance asks for a descriptive User-Agent
/// and at most one request per second, so results are cached for 10 minutes.
/// Time: one HTTP round-trip (~0.4–1.5 s) on a cache miss, O(1) afterwards.
/// </summary>
public class PlaceSearchService
{
    private const string SearchUrl = "https://nominatim.openstreetmap.org/search";
    private const int MaxLimit = 10;
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(10);

    private readonly HttpClient _http;
    private readonly ILogger<PlaceSearchService> _logger;
    private readonly ConcurrentDictionary<string, CacheEntry> _cache = new();

    // Curated coordinates (verified against Nominatim) so the picker still has
    // usable places when the public service is rate-limited or offline.
    private static readonly PlaceSuggestionDto[] Fallback =
    {
        new() { Name = "G-11 Markaz", Label = "G-11 Markaz, Islamabad, Pakistan", Lat = 33.6687742, Lng = 72.9989071 },
        new() { Name = "F-10 Markaz", Label = "F-10 Markaz, Islamabad, Pakistan", Lat = 33.6958973, Lng = 73.0124707 },
        new() { Name = "Blue Area", Label = "Blue Area, Islamabad, Pakistan", Lat = 33.7121124, Lng = 73.0624237 },
        new() { Name = "Aabpara Market", Label = "Aabpara Market, Islamabad, Pakistan", Lat = 33.7069632, Lng = 73.0872277 },
        new() { Name = "Centaurus Mall", Label = "Centaurus Mall, Islamabad, Pakistan", Lat = 33.7078937, Lng = 73.0498666 },
        new() { Name = "Daman-e-Koh", Label = "Daman-e-Koh, Islamabad, Pakistan", Lat = 33.7392849, Lng = 73.0556102 },
    };

    public PlaceSearchService(IHttpClientFactory httpClientFactory, ILogger<PlaceSearchService> logger)
    {
        _http = httpClientFactory.CreateClient();
        _http.Timeout = TimeSpan.FromSeconds(10);
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("SafeGo-UniProject/1.0 (student project)");
        _logger = logger;
    }

    /// <summary>
    /// Returns matching places for <paramref name="query"/>. An empty query
    /// returns the curated list so the picker is never blank.
    /// </summary>
    public async Task<IReadOnlyList<PlaceSuggestionDto>> SearchAsync(
        string? query, int limit, string? country, CancellationToken cancellationToken)
    {
        string trimmed = (query ?? string.Empty).Trim();
        int bounded = Math.Clamp(limit <= 0 ? 6 : limit, 1, MaxLimit);

        if (trimmed.Length == 0)
            return Fallback.Take(bounded).ToList();

        string countryCode = (country ?? string.Empty).Trim().ToLowerInvariant();
        string cacheKey = $"{trimmed.ToLowerInvariant()}|{bounded}|{countryCode}";
        if (_cache.TryGetValue(cacheKey, out var cached) && cached.ExpiresAt > DateTime.UtcNow)
            return cached.Items;

        // countrycodes keeps "G-11" from matching Argentina; en gives readable labels.
        string countryFilter = countryCode.Length == 0
            ? string.Empty
            : $"&countrycodes={Uri.EscapeDataString(countryCode)}";

        string url = $"{SearchUrl}?format=jsonv2&limit={bounded}&accept-language=en" +
                     $"&q={Uri.EscapeDataString(trimmed)}{countryFilter}";

        try
        {
            using var response = await _http.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            var items = new List<PlaceSuggestionDto>();
            foreach (var element in document.RootElement.EnumerateArray())
            {
                if (!TryReadPoint(element, out double lat, out double lng))
                    continue;

                string label = element.TryGetProperty("display_name", out var displayName)
                    ? displayName.GetString() ?? string.Empty
                    : string.Empty;

                items.Add(new PlaceSuggestionDto
                {
                    Name = ShortName(label, trimmed),
                    Label = label,
                    Lat = lat,
                    Lng = lng,
                });
            }

            _cache[cacheKey] = new CacheEntry(items, DateTime.UtcNow.Add(CacheTtl));
            return items;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "Place search failed for '{Query}'; using curated places.", trimmed);
            return Fallback
                .Where(p => p.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase)
                         || p.Label.Contains(trimmed, StringComparison.OrdinalIgnoreCase))
                .Take(bounded)
                .ToList();
        }
    }

    // Nominatim returns lat/lon as strings, not numbers.
    private static bool TryReadPoint(JsonElement element, out double lat, out double lng)
    {
        lat = 0;
        lng = 0;

        if (!element.TryGetProperty("lat", out var latElement)
            || !element.TryGetProperty("lon", out var lngElement))
            return false;

        return double.TryParse(latElement.GetString(), NumberStyles.Float,
                   CultureInfo.InvariantCulture, out lat)
            && double.TryParse(lngElement.GetString(), NumberStyles.Float,
                   CultureInfo.InvariantCulture, out lng);
    }

    // "G-11 Markaz, G-11, Islamabad, ..." -> "G-11 Markaz"
    private static string ShortName(string label, string query)
    {
        if (string.IsNullOrWhiteSpace(label))
            return query;

        int comma = label.IndexOf(',');
        return comma > 0 ? label[..comma].Trim() : label.Trim();
    }

    private sealed record CacheEntry(IReadOnlyList<PlaceSuggestionDto> Items, DateTime ExpiresAt);
}
