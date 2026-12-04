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
}
