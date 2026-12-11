using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using SafeGo.Core.Graph;
using SafeGo.Core.Models;
using SafeGo.Core.Routing;

namespace SafeGo.Api.Geo;

/// <summary>Result of planning one real-world route.</summary>
public record RoutePlan(
    IReadOnlyList<GeoPoint> Geometry,
    int DistanceMeters,
    int EtaMinutes,
    int Nodes,
    int Edges,
    long AlgorithmMs,
    string Source);

/// <summary>
/// Plans a walking route between two real coordinates.
///
/// Geometry comes from OpenStreetMap (through the public OSRM demo server),
/// which returns up to three real road alternatives. Each alternative is
/// sampled into graph nodes, the alternatives are merged into ONE weighted
/// graph, and our own <see cref="RouteFinder"/> (Dijkstra, O((V+E) log V))
/// picks the cheapest path. The map therefore draws real streets while the
/// decision is still made by SafeGo's algorithm — no Google Directions call.
/// </summary>
public class RoadRouteService
{
    private const string OsrmRouteUrl = "https://router.project-osrm.org/route/v1/foot";

    // Keeps the Dijkstra graph small enough to solve in milliseconds.
    private const int MaxNodesPerAlternative = 90;

    // 4.86 km/h walking pace, in metres per minute.
    private const double WalkingMetresPerMinute = 81.0;

    // Two sampled road points closer than this can be joined by a shortcut edge.
    private const double ProximityMetres = 70.0;

    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(15);

    private readonly HttpClient _http;
    private readonly ILogger<RoadRouteService> _logger;
    private readonly ConcurrentDictionary<string, CacheEntry> _cache = new();

    public RoadRouteService(IHttpClientFactory httpClientFactory, ILogger<RoadRouteService> logger)
    {
        _http = httpClientFactory.CreateClient();
        _http.Timeout = TimeSpan.FromSeconds(15);
        // The OSRM demo server rejects requests without a User-Agent (403).
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("SafeGo-UniProject/1.0 (student project)");
        _logger = logger;
    }

    /// <summary>
    /// Returns a real road route from <paramref name="from"/> to <paramref name="to"/>.
    /// Falls back to a straight line when OSRM is unreachable, so the demo never
    /// breaks completely.
    /// </summary>
    public async Task<RoutePlan> PlanAsync(GeoPoint from, GeoPoint to, CancellationToken cancellationToken)
    {
        string cacheKey = FormattableString.Invariant(
            $"{from.Lat:F4},{from.Lng:F4}->{to.Lat:F4},{to.Lng:F4}");

        if (_cache.TryGetValue(cacheKey, out var cached) && cached.ExpiresAt > DateTime.UtcNow)
            return cached.Plan;

        List<List<GeoPoint>> alternatives;
        try
        {
            alternatives = await FetchAlternativesAsync(from, to, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "OSRM route failed; using straight-line fallback.");
            return StraightLinePlan(from, to);
        }

        if (alternatives.Count == 0)
            return StraightLinePlan(from, to);

        RoutePlan plan = SolveWithDijkstra(from, to, alternatives);
        _cache[cacheKey] = new CacheEntry(plan, DateTime.UtcNow.Add(CacheTtl));
        return plan;
    }

    /// <summary>Asks OSRM for up to three real road alternatives (GeoJSON geometry).</summary>
    private async Task<List<List<GeoPoint>>> FetchAlternativesAsync(
        GeoPoint from, GeoPoint to, CancellationToken cancellationToken)
    {
        string url = string.Create(CultureInfo.InvariantCulture,
            $"{OsrmRouteUrl}/{from.Lng:F6},{from.Lat:F6};{to.Lng:F6},{to.Lat:F6}?alternatives=3&overview=full&geometries=geojson&steps=false");

        using var response = await _http.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        var root = document.RootElement;
        var routes = new List<List<GeoPoint>>();

        if (!root.TryGetProperty("code", out var code) || code.GetString() != "Ok")
            return routes;
        if (!root.TryGetProperty("routes", out var routesElement))
            return routes;

        foreach (var route in routesElement.EnumerateArray())
        {
            if (!route.TryGetProperty("geometry", out var geometry)
                || !geometry.TryGetProperty("coordinates", out var coordinates))
                continue;

            var points = new List<GeoPoint>();
            foreach (var pair in coordinates.EnumerateArray())
            {
                if (pair.GetArrayLength() < 2)
                    continue;

                // GeoJSON order is [longitude, latitude].
                points.Add(new GeoPoint(pair[1].GetDouble(), pair[0].GetDouble()));
            }

            if (points.Count >= 2)
                routes.Add(points);
        }

        return routes;
    }

    /// <summary>
    /// Merges every alternative into one weighted graph and runs Dijkstra on it.
    /// Weight = road distance in metres (haversine between consecutive samples).
    /// </summary>
    private static RoutePlan SolveWithDijkstra(
        GeoPoint from, GeoPoint to, List<List<GeoPoint>> alternatives)
    {
        var graph = new RoadGraph();
        var lookup = new Dictionary<string, GeoPoint>(StringComparer.Ordinal);

        // Synthetic endpoints so every alternative connects to the same source/sink.
        const string startKey = "START";
        const string endKey = "END";
        lookup[startKey] = from;
        lookup[endKey] = to;
        graph.AddPlace(startKey);
        graph.AddPlace(endKey);

        int edges = 0;

        foreach (var alternative in alternatives)
        {
            List<GeoPoint> sampled = Sample(alternative, MaxNodesPerAlternative);
            var keys = new List<string>(sampled.Count);

            foreach (var point in sampled)
            {
                string key = point.ToString();
                lookup[key] = point;
                graph.AddPlace(key);
                keys.Add(key);
            }

            graph.AddRoad(startKey, keys[0], Weight(from, lookup[keys[0]]));
            graph.AddRoad(keys[^1], endKey, Weight(to, lookup[keys[^1]]));
            edges += 2;

            for (int i = 0; i + 1 < keys.Count; i++)
            {
                if (keys[i] == keys[i + 1])
                    continue;

                graph.AddRoad(keys[i], keys[i + 1], Weight(lookup[keys[i]], lookup[keys[i + 1]]));
                edges++;
            }
        }

        // Proximity edges: where a road doubles back within 70 m of itself,
        // Dijkstra may take the shortcut instead of walking the long way round.
        // This is what turns the sampled corridor into a graph with real choices.
        var roadKeys = lookup.Keys
            .Where(k => k != startKey && k != endKey)
            .ToList();

        for (int i = 0; i < roadKeys.Count; i++)
        {
            for (int j = i + 1; j < roadKeys.Count; j++)
            {
                double metres = lookup[roadKeys[i]].DistanceTo(lookup[roadKeys[j]]);
                if (metres > ProximityMetres)
                    continue;

                bool alreadyConnected = graph.GetNeighbours(roadKeys[i])
                    .Any(neighbour => neighbour.Neighbour == roadKeys[j]);
                if (alreadyConnected)
                    continue;

                graph.AddRoad(roadKeys[i], roadKeys[j], Math.Max(1, (int)Math.Round(metres)));
                edges++;
            }
        }

        var stopwatch = Stopwatch.StartNew();
        RouteResult? result = new RouteFinder(graph).FindShortestPath(startKey, endKey);
        stopwatch.Stop();

        if (result is null || result.Path.Count < 2)
            return StraightLinePlan(from, to);

        var geometry = new List<GeoPoint>(result.Path.Count);
        int distance = 0;

        for (int i = 0; i < result.Path.Count; i++)
        {
            var point = lookup[result.Path[i]];
            geometry.Add(point);

            if (i > 0)
                distance += (int)Math.Round(lookup[result.Path[i - 1]].DistanceTo(point));
        }

        return new RoutePlan(
            Geometry: geometry,
            DistanceMeters: distance,
            EtaMinutes: EtaMinutes(distance),
            Nodes: lookup.Count,
            Edges: edges,
            AlgorithmMs: stopwatch.ElapsedMilliseconds,
            Source: "osrm+dijkstra");
    }

    private static RoutePlan StraightLinePlan(GeoPoint from, GeoPoint to)
    {
        int distance = (int)Math.Round(from.DistanceTo(to));

        return new RoutePlan(
            Geometry: new[] { from, to },
            DistanceMeters: distance,
            EtaMinutes: EtaMinutes(distance),
            Nodes: 2,
            Edges: 1,
            AlgorithmMs: 0,
            Source: "straight-line-fallback");
    }

    private static int EtaMinutes(int distanceMeters)
        => Math.Max(1, (int)Math.Ceiling(distanceMeters / WalkingMetresPerMinute));

    // OSM graph weights are integers, so metre precision is enough.
    private static int Weight(GeoPoint a, GeoPoint b)
        => Math.Max(1, (int)Math.Round(a.DistanceTo(b)));

    /// <summary>Thins a polyline down to at most <paramref name="maxNodes"/> points.</summary>
    private static List<GeoPoint> Sample(List<GeoPoint> points, int maxNodes)
    {
        if (points.Count <= maxNodes)
            return new List<GeoPoint>(points);

        int step = (int)Math.Ceiling(points.Count / (double)(maxNodes - 1));
        var sampled = new List<GeoPoint>();

        for (int i = 0; i < points.Count; i += step)
            sampled.Add(points[i]);

        if (!sampled[^1].Equals(points[^1]))
            sampled.Add(points[^1]);

        return sampled;
    }

    private sealed record CacheEntry(RoutePlan Plan, DateTime ExpiresAt);
}
