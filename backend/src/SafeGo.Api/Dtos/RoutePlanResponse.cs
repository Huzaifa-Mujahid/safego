namespace SafeGo.Api.Dtos;

/// <summary>Response body for POST /api/routes.</summary>
public class RoutePlanResponse
{
    /// <summary>Road polyline, in travel order.</summary>
    public List<RoutePointDto> Geometry { get; set; } = new();

    public int DistanceMeters { get; set; }
    public int EtaMinutes { get; set; }

    /// <summary>Graph size used by the Dijkstra pass (for the report / debug panel).</summary>
    public int Nodes { get; set; }
    public int Edges { get; set; }

    /// <summary>Time spent inside our Dijkstra implementation, in milliseconds.</summary>
    public long AlgorithmMs { get; set; }

    /// <summary>Where the geometry came from: "osrm+dijkstra" or "straight-line-fallback".</summary>
    public string Source { get; set; } = string.Empty;
}

/// <summary>One coordinate in a route polyline.</summary>
public class RoutePointDto
{
    public double Lat { get; set; }
    public double Lng { get; set; }
}
