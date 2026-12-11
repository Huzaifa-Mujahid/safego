namespace SafeGo.Core.Models;

/// <summary>
/// Represents a single journey from one place to another.
/// Status values: ACTIVE | SOS | COMPLETED | CANCELLED
/// </summary>
public class Journey
{
    public string Id { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Start { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;

    /// <summary>Ordered list of places on the route, e.g. ["Home","B","D","Uni"].</summary>
    public List<string> Route { get; set; } = new();

    /// <summary>Start coordinate when the journey was planned on real map data; null otherwise.</summary>
    public GeoPoint? StartPoint { get; set; }

    /// <summary>Destination coordinate when the journey was planned on real map data; null otherwise.</summary>
    public GeoPoint? DestinationPoint { get; set; }

    /// <summary>
    /// Real road polyline (OpenStreetMap geometry, chosen by our Dijkstra).
    /// Empty for journeys created on the built-in sample graph.
    /// </summary>
    public List<GeoPoint> Geometry { get; set; } = new();

    /// <summary>Road distance in metres (0 for sample-graph journeys).</summary>
    public int DistanceMeters { get; set; }

    public int EtaMinutes { get; set; }
    public string Status { get; set; } = "ACTIVE";
    public bool IsSynthetic { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
