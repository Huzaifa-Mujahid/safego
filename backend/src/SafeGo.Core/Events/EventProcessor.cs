using SafeGo.Core.Models;

namespace SafeGo.Core.Events;

/// <summary>
/// Thread-safe event buffer (Phase 2).
/// Normal events wait in a FIFO <see cref="Queue{T}"/>.
/// Urgent events (priority 1 and 2) wait in a <see cref="PriorityQueue{TElement,TPriority}"/>
/// that is always emptied first, so an SOS never waits behind normal events.
/// </summary>
public class EventProcessor
{
    private readonly Queue<JourneyEvent> _normal = new();
    private readonly PriorityQueue<JourneyEvent, (int Priority, long Arrival)> _urgent = new();
    private readonly object _lock = new();

    // PriorityQueue is not stable, so equal priorities keep their arrival order
    // through this counter.
    private long _arrivalCounter;

    /// <summary>Number of events waiting. Time: O(1).</summary>
    public int Count
    {
        get
        {
            lock (_lock)
                return _normal.Count + _urgent.Count;
        }
    }

    /// <summary>
    /// Adds an event to the buffer. Urgent events go to the priority queue,
    /// normal events to the FIFO queue.
    /// Time: O(1) for normal events, O(log n) for urgent events.
    /// </summary>
    /// <exception cref="ArgumentNullException">The event is null.</exception>
    public void Submit(JourneyEvent journeyEvent)
    {
        ArgumentNullException.ThrowIfNull(journeyEvent);

        lock (_lock)
        {
            if (journeyEvent.Priority == EventPriority.Normal)
            {
                _normal.Enqueue(journeyEvent);
                return;
            }

            long arrival = _arrivalCounter++;
            _urgent.Enqueue(journeyEvent, ((int)journeyEvent.Priority, arrival));
        }
    }

    /// <summary>
    /// Removes and returns the next event: urgent events first (lowest priority number,
    /// then arrival order), then normal events in FIFO order.
    /// Returns null when the buffer is empty.
    /// Time: O(log n) when urgent events exist, otherwise O(1).
    /// </summary>
    public JourneyEvent? NextEvent()
    {
        lock (_lock)
        {
            if (_urgent.TryDequeue(out var urgent, out _))
                return urgent;

            return _normal.TryDequeue(out var normal) ? normal : null;
        }
    }
}
