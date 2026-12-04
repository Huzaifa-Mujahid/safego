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

    public int EtaMinutes { get; set; }
    public string Status { get; set; } = "ACTIVE";
    public bool IsSynthetic { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
