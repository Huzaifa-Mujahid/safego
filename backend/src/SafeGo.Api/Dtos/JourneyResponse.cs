namespace SafeGo.Api.Dtos;

/// <summary>Response body for journey endpoints.</summary>
public class JourneyResponse
{
    public string Id { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Start { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public List<string> Route { get; set; } = new();
    public int EtaMinutes { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    /// <summary>Real road polyline (empty for sample-graph journeys).</summary>
    public List<RoutePointDto> Geometry { get; set; } = new();

    public int DistanceMeters { get; set; }

    /// <summary>Start coordinate, when the journey was planned on real map data.</summary>
    public RoutePointDto? StartPoint { get; set; }

    /// <summary>Destination coordinate, when the journey was planned on real map data.</summary>
    public RoutePointDto? DestinationPoint { get; set; }
}
