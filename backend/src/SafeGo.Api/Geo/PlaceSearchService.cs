using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using SafeGo.Api.Dtos;

namespace SafeGo.Api.Geo;

/// <summary>
/// Place search and reverse geocoding.
///
/// Order of work (fastest first), so the picker always has something to show:
///   1. <see cref="LocalPlaces"/> — 33 verified landmarks, O(1)-ish, no network.
///   2. Nominatim (official OpenStreetMap search) — polite 1 request/second
///      gate, 6 s timeout, cached for 10 minutes.
///   3. Photon (OpenStreetMap search by Komoot) — used only when Nominatim
///      times out, so a slow public endpoint cannot empty the list.
///
/// Both services are free and need no API key.
/// </summary>
public class PlaceSearchService
{
    private const string NominatimSearchUrl = "https://nominatim.openstreetmap.org/search";
    private const string NominatimReverseUrl = "https://nominatim.openstreetmap.org/reverse";
    private const string PhotonSearchUrl = "https://photon.komoot.io/api/";
    private const string UserAgent = "SafeGo-UniProject/1.0 (student project)";

    private const int MaxLimit = 12;

    // Nominatim's usage policy allows at most one request per second.
    private static readonly TimeSpan NominatimMinGap = TimeSpan.FromMilliseconds(1000);

    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan EmptyCacheTtl = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan ReverseCacheTtl = TimeSpan.FromMinutes(30);

    private readonly HttpClient _nominatim;
    private readonly HttpClient _photon;
    private readonly ILogger<PlaceSearchService> _logger;
    private readonly ConcurrentDictionary<string, CacheEntry> _cache = new();

    // Serialises Nominatim calls and keeps them at least one second apart.
    private readonly SemaphoreSlim _nominatimGate = new(1, 1);
    private DateTime _lastNominatimCall = DateTime.MinValue;

    // Photon has no published limit; 300 ms between calls is polite.
    private readonly SemaphoreSlim _photonGate = new(1, 1);
    private DateTime _lastPhotonCall = DateTime.MinValue;

    public PlaceSearchService(IHttpClientFactory httpClientFactory, ILogger<PlaceSearchService> logger)
    {
        _logger = logger;

        _nominatim = httpClientFactory.CreateClient();
        _nominatim.Timeout = TimeSpan.FromSeconds(6);
        _nominatim.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);

        _photon = httpClientFactory.CreateClient();
        _photon.Timeout = TimeSpan.FromSeconds(4);
        _photon.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
    }

    /// <summary>
    /// Returns matching places. <paramref name="localOnly"/> answers from the
    /// built-in index immediately (used for typeahead), with no network call.
    /// </summary>
    public async Task<IReadOnlyList<PlaceSuggestionDto>> SearchAsync(
        string? query,
        int limit,
        string? country,
        bool localOnly,
        CancellationToken cancellationToken)
    {
        string trimmed = (query ?? string.Empty).Trim();
        int bounded = Math.Clamp(limit <= 0 ? 8 : limit, 1, MaxLimit);

        var local = LocalPlaces.Match(trimmed, bounded);

        // Empty box: the featured list. Typeahead: the local matches.
        if (trimmed.Length == 0)
            return local.Count > 0 ? local : LocalPlaces.Featured(bounded);
        if (localOnly)
            return local;

        string countryCode = (country ?? string.Empty).Trim().ToLowerInvariant();
        string cacheKey = $"{trimmed.ToLowerInvariant()}|{bounded}|{countryCode}";

        if (_cache.TryGetValue(cacheKey, out var cached) && cached.ExpiresAt > DateTime.UtcNow)
            return cached.Items;

        var remote = await SearchRemoteAsync(trimmed, bounded, countryCode, cancellationToken);

        var merged = Merge(local, remote, bounded);

        // Curated landmarks that match the query come first (they are places a
        // traveller actually names), then a name that starts with the query,
        // then the geocoder's own ranking.
        var localPoints = local.Select(p => (p.Lat, p.Lng)).ToHashSet();
        merged = merged
            .OrderByDescending(p => localPoints.Contains((p.Lat, p.Lng)))
            .ThenByDescending(p => p.Name.StartsWith(trimmed, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var ttl = remote.Count > 0 ? CacheTtl : EmptyCacheTtl;
        _cache[cacheKey] = new CacheEntry(merged, DateTime.UtcNow.Add(ttl));

        return merged;
    }

    /// <summary>
    /// Turns a GPS coordinate into a readable name, e.g. "G-11 Markaz, Islamabad".
    /// Falls back to the nearest known landmark, then to the raw coordinates.
    /// The returned Lat/Lng are always the exact input coordinate.
    /// </summary>
    public async Task<PlaceSuggestionDto> ReverseAsync(
        double lat, double lng, CancellationToken cancellationToken)
    {
        string cacheKey = FormattableString.Invariant($"rev|{lat:F4}|{lng:F4}");

        if (_cache.TryGetValue(cacheKey, out var cached) && cached.ExpiresAt > DateTime.UtcNow)
            return cached.Items[0];

        var remote = await ReverseNominatimAsync(lat, lng, cancellationToken);
        if (remote is not null)
        {
            _cache[cacheKey] = new CacheEntry(new[] { remote }, DateTime.UtcNow.Add(ReverseCacheTtl));
            return remote;
        }

        var nearest = LocalPlaces.Nearest(lat, lng, maxMetres: 3000);
        var fallback = new PlaceSuggestionDto
        {
            Name = nearest?.Name ?? "My location",
            Label = nearest?.Label ?? FormattableString.Invariant($"{lat:F5}, {lng:F5}"),
            Lat = lat,
            Lng = lng,
        };

        return fallback;
    }

    // ------------------------------------------------------------------
    // Remote providers
    // ------------------------------------------------------------------

    private async Task<List<PlaceSuggestionDto>> SearchRemoteAsync(
        string query, int limit, string countryCode, CancellationToken cancellationToken)
    {
        // Both public geocoders run at the same time; the first useful answer
        // wins, so one slow endpoint can never hold the picker hostage.
        var nominatimTask = SafeAsync(
            () => NominatimWithWorldwideFallbackAsync(query, limit, countryCode, cancellationToken),
            "Nominatim");

        var photonTask = SafeAsync(
            () => SearchPhotonAsync(query, limit, countryCode, cancellationToken),
            "Photon");

        var first = await Task.WhenAny(nominatimTask, photonTask);
        var firstResults = await first;

        if (firstResults.Count > 0)
            return firstResults;

        var second = first == nominatimTask ? photonTask : nominatimTask;
        return await second;
    }

    /// <summary>Home country first; if that finds nothing, the whole world once.</summary>
    private async Task<List<PlaceSuggestionDto>> NominatimWithWorldwideFallbackAsync(
        string query, int limit, string countryCode, CancellationToken cancellationToken)
    {
        try
        {
            var home = await SearchNominatimAsync(query, limit, countryCode, cancellationToken);
            if (home.Count > 0 || countryCode.Length == 0)
                return home;
        }
        catch (Exception ex) when (IsTransient(ex))
        {
            _logger.LogWarning(ex, "Nominatim (home country) failed for '{Query}'.", query);
            if (countryCode.Length == 0)
                throw;
        }

        return await SearchNominatimAsync(query, limit, string.Empty, cancellationToken);
    }

    private async Task<List<PlaceSuggestionDto>> SafeAsync(
        Func<Task<List<PlaceSuggestionDto>>> call, string provider)
    {
        try
        {
            return await call();
        }
        catch (Exception ex) when (IsTransient(ex))
        {
            _logger.LogWarning(ex, "{Provider} failed; using the other source.", provider);
            return new List<PlaceSuggestionDto>();
        }
    }

    private async Task<List<PlaceSuggestionDto>> SearchNominatimAsync(
        string query, int limit, string countryCode, CancellationToken cancellationToken)
    {
        string countryFilter = countryCode.Length == 0
            ? string.Empty
            : $"&countrycodes={Uri.EscapeDataString(countryCode)}";

        string url = $"{NominatimSearchUrl}?format=jsonv2&limit={limit}&accept-language=en" +
                     $"&q={Uri.EscapeDataString(query)}{countryFilter}";

        using var response = await NominatimGetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        var items = new List<PlaceSuggestionDto>();
        foreach (var element in document.RootElement.EnumerateArray())
        {
            if (!TryReadStringNumber(element, "lat", out double lat)
                || !TryReadStringNumber(element, "lon", out double lng))
                continue;

            string label = element.TryGetProperty("display_name", out var displayName)
                ? displayName.GetString() ?? string.Empty
                : string.Empty;

            items.Add(new PlaceSuggestionDto
            {
                Name = ShortName(label, query),
                Label = label,
                Lat = lat,
                Lng = lng,
            });
        }

        return items;
    }

    private async Task<List<PlaceSuggestionDto>> SearchPhotonAsync(
        string query, int limit, string countryCode, CancellationToken cancellationToken)
    {
        string url = $"{PhotonSearchUrl}?q={Uri.EscapeDataString(query)}&limit={limit}&lang=en";

        using var response = await PhotonGetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        var items = new List<PlaceSuggestionDto>();
        if (!document.RootElement.TryGetProperty("features", out var features))
            return items;

        foreach (var feature in features.EnumerateArray())
        {
            if (!feature.TryGetProperty("properties", out var props)
                || !feature.TryGetProperty("geometry", out var geometry)
                || !geometry.TryGetProperty("coordinates", out var coords)
                || coords.GetArrayLength() < 2)
                continue;

            // Photon filters by country code in the response, not the request.
            if (countryCode.Length > 0)
            {
                string? cc = props.TryGetProperty("countrycode", out var ccElement)
                    ? ccElement.GetString()
                    : null;
                if (!string.Equals(cc, countryCode, StringComparison.OrdinalIgnoreCase))
                    continue;
            }

            double lng = coords[0].GetDouble();
            double lat = coords[1].GetDouble();

            items.Add(new PlaceSuggestionDto
            {
                Name = PhotonName(props, query),
                Label = PhotonLabel(props, query),
                Lat = lat,
                Lng = lng,
            });
        }

        return items;
    }

    private async Task<PlaceSuggestionDto?> ReverseNominatimAsync(
        double lat, double lng, CancellationToken cancellationToken)
    {
        string url = FormattableString.Invariant(
            $"{NominatimReverseUrl}?format=jsonv2&zoom=17&accept-language=en&lat={lat:F6}&lon={lng:F6}");

        try
        {
            using var response = await NominatimGetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            if (!document.RootElement.TryGetProperty("display_name", out var displayName))
                return null;

            string label = displayName.GetString() ?? string.Empty;
            if (label.Length == 0)
                return null;

            string name = document.RootElement.TryGetProperty("name", out var nameElement)
                && !string.IsNullOrWhiteSpace(nameElement.GetString())
                    ? nameElement.GetString()!
                    : ShortName(label, "My location");

            return new PlaceSuggestionDto { Name = name, Label = label, Lat = lat, Lng = lng };
        }
        catch (Exception ex) when (IsTransient(ex))
        {
            _logger.LogWarning(ex, "Reverse geocoding failed; using the nearest known place.");
            return null;
        }
    }

    // Nominatim asks for at most one call per second and a real User-Agent.
    private async Task<HttpResponseMessage> NominatimGetAsync(string url, CancellationToken cancellationToken)
    {
        await _nominatimGate.WaitAsync(cancellationToken);
        try
        {
            var wait = NominatimMinGap - (DateTime.UtcNow - _lastNominatimCall);
            if (wait > TimeSpan.Zero)
                await Task.Delay(wait, cancellationToken);

            _lastNominatimCall = DateTime.UtcNow;
            return await _nominatim.GetAsync(url, cancellationToken);
        }
        finally
        {
            _nominatimGate.Release();
        }
    }

    // Photon has no published limit; a short gap keeps us a good citizen.
    private async Task<HttpResponseMessage> PhotonGetAsync(string url, CancellationToken cancellationToken)
    {
        await _photonGate.WaitAsync(cancellationToken);
        try
        {
            var wait = TimeSpan.FromMilliseconds(300) - (DateTime.UtcNow - _lastPhotonCall);
            if (wait > TimeSpan.Zero)
                await Task.Delay(wait, cancellationToken);

            _lastPhotonCall = DateTime.UtcNow;
            return await _photon.GetAsync(url, cancellationToken);
        }
        finally
        {
            _photonGate.Release();
        }
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    // Curated landmarks that match the query keep the top slots; geocoder
    // results fill the rest. Local entries are real places a traveller names,
    // whereas a raw geocoder often returns shops inside them.
    private static List<PlaceSuggestionDto> Merge(
        List<PlaceSuggestionDto> local,
        List<PlaceSuggestionDto> remote,
        int limit)
    {
        var merged = new List<PlaceSuggestionDto>(limit);

        foreach (var item in local.Concat(remote))
        {
            if (merged.Count == limit)
                break;

            bool duplicate = merged.Any(existing =>
                LocalPlaces.Haversine(existing.Lat, existing.Lng, item.Lat, item.Lng) < 60
                || string.Equals(existing.Name, item.Name, StringComparison.OrdinalIgnoreCase));

            if (!duplicate)
                merged.Add(item);
        }

        return merged;
    }

    // Nominatim returns lat/lon as strings, not numbers.
    private static bool TryReadStringNumber(JsonElement element, string property, out double value)
    {
        value = 0;
        return element.TryGetProperty(property, out var node)
            && double.TryParse(node.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private static string PhotonName(JsonElement props, string query)
    {
        foreach (var key in new[] { "name", "street", "city", "district", "state", "country" })
        {
            if (props.TryGetProperty(key, out var node) && !string.IsNullOrWhiteSpace(node.GetString()))
                return node.GetString()!;
        }

        return query;
    }

    private static string PhotonLabel(JsonElement props, string query)
    {
        var parts = new List<string>();
        foreach (var key in new[] { "name", "street", "district", "city", "state", "country" })
        {
            if (!props.TryGetProperty(key, out var node))
                continue;

            string? value = node.GetString();
            if (!string.IsNullOrWhiteSpace(value) && !parts.Contains(value))
                parts.Add(value);
        }

        return parts.Count > 0 ? string.Join(", ", parts) : query;
    }

    // "G-11 Markaz, G-11, Islamabad, ..." -> "G-11 Markaz"
    private static string ShortName(string label, string query)
    {
        if (string.IsNullOrWhiteSpace(label))
            return query;

        int comma = label.IndexOf(',');
        return comma > 0 ? label[..comma].Trim() : label.Trim();
    }

    private static bool IsTransient(Exception ex)
        => ex is HttpRequestException or TaskCanceledException or JsonException or OperationCanceledException;

    private sealed record CacheEntry(IReadOnlyList<PlaceSuggestionDto> Items, DateTime ExpiresAt);
}
