using SafeGo.Core.Events;
using SafeGo.Core.Models;
using SafeGo.Core.Storage;

namespace SafeGo.Api.Services;

/// <summary>
/// Accepts events for an existing journey and puts them in the EventProcessor.
/// The worker saves them; the controller never touches storage.
/// </summary>
public class EventService
{
    private readonly JourneyStore _store;
    private readonly EventProcessor _processor;

    public EventService(JourneyStore store, EventProcessor processor)
    {
        _store = store;
        _processor = processor;
    }

    /// <summary>
    /// Creates the event and queues it. The priority comes from the event type.
    /// </summary>
    /// <exception cref="JourneyNotFoundException">The journey does not exist.</exception>
    /// <exception cref="ArgumentException">The event type is not supported.</exception>
    public Task<JourneyEvent> SubmitAsync(
        string journeyId,
        string eventType,
        string? place = null,
        string? note = null,
        double? latitude = null,
        double? longitude = null)
    {
        if (!_store.Exists(journeyId))
            throw new JourneyNotFoundException(journeyId);

        string normalized = EventTypes.Normalize(eventType);

        var journeyEvent = new JourneyEvent
        {
            JourneyId = journeyId,
            EventType = normalized,
            Priority = EventPriorityMap.FromEventType(normalized),
            Place = string.IsNullOrWhiteSpace(place) ? null : place.Trim(),
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            Latitude = latitude,
            Longitude = longitude,
            CreatedAt = DateTime.UtcNow,
        };

        _processor.Submit(journeyEvent);
        return Task.FromResult(journeyEvent);
    }
}
