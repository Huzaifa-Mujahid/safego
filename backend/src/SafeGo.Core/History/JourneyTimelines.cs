using SafeGo.Core.Models;

namespace SafeGo.Core.History;

/// <summary>
/// Keeps one EventHistory per journey: journeyId -> linked list of events.
/// Thread-safe with one lock so the worker and API requests can share it.
/// </summary>
public class JourneyTimelines
{
    private readonly Dictionary<string, EventHistory> _timelines = new(StringComparer.Ordinal);
    private readonly object _lock = new();

    /// <summary>Number of journeys that have a timeline. Time: O(1).</summary>
    public int Count
    {
        get
        {
            lock (_lock)
                return _timelines.Count;
        }
    }

    /// <summary>
    /// Returns the timeline of a journey, creating an empty one when needed.
    /// Time: O(1) average.
    /// </summary>
    public EventHistory GetOrCreate(string journeyId)
    {
        lock (_lock)
        {
            if (!_timelines.TryGetValue(journeyId, out var history))
            {
                history = new EventHistory();
                _timelines[journeyId] = history;
            }

            return history;
        }
    }

    /// <summary>Looks up a timeline without creating one. Time: O(1) average.</summary>
    public bool TryGet(string journeyId, out EventHistory? timeline)
    {
        lock (_lock)
            return _timelines.TryGetValue(journeyId, out timeline);
    }

    /// <summary>
    /// Adds one event to a journey's timeline (creating the timeline when needed).
    /// Time: O(1).
    /// </summary>
    public void Append(string journeyId, JourneyEvent journeyEvent)
    {
        lock (_lock)
        {
            if (!_timelines.TryGetValue(journeyId, out var history))
            {
                history = new EventHistory();
                _timelines[journeyId] = history;
            }

            history.Append(journeyEvent);
        }
    }

    /// <summary>
    /// Loads a journey's events into memory, but only when its timeline is still empty.
    /// Used at startup and on the first read; keeps the in-memory list in time order.
    /// Time: O(n) for n events.
    /// </summary>
    public void FillIfEmpty(string journeyId, IEnumerable<JourneyEvent> events)
    {
        lock (_lock)
        {
            if (!_timelines.TryGetValue(journeyId, out var history))
            {
                history = new EventHistory();
                _timelines[journeyId] = history;
            }

            if (!history.IsEmpty)
                return;

            foreach (var journeyEvent in events)
                history.Append(journeyEvent);
        }
    }
}
