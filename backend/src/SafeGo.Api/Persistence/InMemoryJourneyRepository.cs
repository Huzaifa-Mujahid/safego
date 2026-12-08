using SafeGo.Core.Models;

namespace SafeGo.Api.Persistence;

/// <summary>
/// In-memory repository used in tests. Never touches Supabase.
/// </summary>
public class InMemoryJourneyRepository : IJourneyRepository
{
    private readonly Dictionary<string, Journey> _store = new();
    private readonly Dictionary<string, List<JourneyEvent>> _events = new();
    private readonly object _lock = new();
    private long _eventIdCounter;

    public Task SaveAsync(Journey journey)
    {
        lock (_lock)
        {
            // idempotent: silently overwrite (mirrors ON CONFLICT DO NOTHING behaviour)
            _store[journey.Id] = journey;
        }

        return Task.CompletedTask;
    }

    public Task<Journey?> GetAsync(string id)
    {
        lock (_lock)
        {
            _store.TryGetValue(id, out var journey);
            return Task.FromResult(journey);
        }
    }

    public Task<IReadOnlyList<Journey>> GetAllAsync()
    {
        lock (_lock)
        {
            IReadOnlyList<Journey> list = _store.Values.ToList().AsReadOnly();
            return Task.FromResult(list);
        }
    }

    public Task SaveEventAsync(JourneyEvent journeyEvent)
    {
        lock (_lock)
        {
            if (journeyEvent.Id == 0)
                journeyEvent.Id = ++_eventIdCounter;

            if (!_events.TryGetValue(journeyEvent.JourneyId, out var list))
            {
                list = new List<JourneyEvent>();
                _events[journeyEvent.JourneyId] = list;
            }

            // SaveAsync is called once per event, so a simple add is enough.
            list.Add(journeyEvent);
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<JourneyEvent>> GetEventsAsync(string journeyId)
    {
        lock (_lock)
        {
            if (!_events.TryGetValue(journeyId, out var list))
                return Task.FromResult<IReadOnlyList<JourneyEvent>>(Array.Empty<JourneyEvent>());

            IReadOnlyList<JourneyEvent> ordered = list
                .OrderBy(e => e.CreatedAt)
                .ThenBy(e => e.Id)
                .ToList()
                .AsReadOnly();
            return Task.FromResult(ordered);
        }
    }

    public Task UpdateStatusAsync(string journeyId, string status)
    {
        lock (_lock)
        {
            if (_store.TryGetValue(journeyId, out var journey))
                journey.Status = status;
        }

        return Task.CompletedTask;
    }
}
