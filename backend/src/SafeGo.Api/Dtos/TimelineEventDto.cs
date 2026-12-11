using SafeGo.Core.Models;

namespace SafeGo.Api.Dtos;

/// <summary>
/// One row of GET /api/journeys/{id}/timeline.
/// </summary>
public class TimelineEventDto
{
    public string EventType { get; set; } = string.Empty;
    public int Priority { get; set; }
    public string? Place { get; set; }
    public string? Note { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public DateTime Timestamp { get; set; }

    /// <summary>Maps a core event to the API shape.</summary>
    public static TimelineEventDto From(JourneyEvent journeyEvent) => new()
    {
        EventType = journeyEvent.EventType,
        Priority = (int)journeyEvent.Priority,
        Place = journeyEvent.Place,
        Note = journeyEvent.Note,
        Latitude = journeyEvent.Latitude,
        Longitude = journeyEvent.Longitude,
        Timestamp = journeyEvent.CreatedAt,
    };
}
