namespace SafeGo.Core.Models;

/// <summary>
/// One event inside a journey (Phase 2).
/// Rows are stored in journey_events and kept in an in-memory linked list (Phase 3).
/// </summary>
public class JourneyEvent
{
    /// <summary>Database identity. 0 until the row has been saved.</summary>
    public long Id { get; set; }

    public string JourneyId { get; set; } = string.Empty;

    /// <summary>One of the EventTypes constants, always upper-case.</summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>1 = SOS, 2 = safety/deviation, 3 = normal.</summary>
    public EventPriority Priority { get; set; } = EventPriority.Normal;

    /// <summary>Place on the route, or null when the event has no place.</summary>
    public string? Place { get; set; }

    /// <summary>Optional free-text note.</summary>
    public string? Note { get; set; }

    /// <summary>GPS latitude, for LOCATION_UPDATE events sent by the device.</summary>
    public double? Latitude { get; set; }

    /// <summary>GPS longitude, for LOCATION_UPDATE events sent by the device.</summary>
    public double? Longitude { get; set; }

    /// <summary>When the event happened (UTC).</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>True for rows written by the analysis pipeline (is_synthetic column).</summary>
    public bool IsSynthetic { get; set; }
}
