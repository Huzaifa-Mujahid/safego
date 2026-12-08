using System.Collections;
using SafeGo.Core.Models;

namespace SafeGo.Core.History;

/// <summary>
/// Hand-written singly linked list of journey events (Phase 3).
/// Head and tail pointers give O(1) Append; enumeration is O(n).
/// Deliberately NOT System.Collections.Generic.LinkedList — the list itself is the coursework.
/// </summary>
public class EventHistory : IEnumerable<JourneyEvent>
{
    private sealed class Node
    {
        public JourneyEvent Event = null!;
        public Node? Next;
    }

    private Node? _head;
    private Node? _tail;
    private int _count;
    private readonly object _lock = new();

    /// <summary>Number of events in the list. Time: O(1).</summary>
    public int Count
    {
        get
        {
            lock (_lock)
                return _count;
        }
    }

    /// <summary>True when the list has no nodes. Time: O(1).</summary>
    public bool IsEmpty => Count == 0;

    /// <summary>First event, or null when the list is empty. Time: O(1).</summary>
    public JourneyEvent? First
    {
        get
        {
            lock (_lock)
                return _head?.Event;
        }
    }

    /// <summary>Last event, or null when the list is empty. Time: O(1).</summary>
    public JourneyEvent? Last
    {
        get
        {
            lock (_lock)
                return _tail?.Event;
        }
    }

    /// <summary>
    /// Adds an event at the end. The tail pointer means no traversal is needed.
    /// Time: O(1).
    /// </summary>
    /// <exception cref="ArgumentNullException">The event is null.</exception>
    public void Append(JourneyEvent journeyEvent)
    {
        ArgumentNullException.ThrowIfNull(journeyEvent);

        lock (_lock)
        {
            var node = new Node { Event = journeyEvent };

            if (_tail is null)
            {
                _head = node;
                _tail = node;
            }
            else
            {
                _tail.Next = node;
                _tail = node;
            }

            _count++;
        }
    }

    /// <summary>
    /// Copies the events to a List in list order (oldest first).
    /// Time: O(n).
    /// </summary>
    public List<JourneyEvent> ToList()
    {
        lock (_lock)
        {
            var items = new List<JourneyEvent>(_count);
            var node = _head;

            while (node is not null)
            {
                items.Add(node.Event);
                node = node.Next;
            }

            return items;
        }
    }

    /// <summary>
    /// Yields the events from head to tail. Works on a snapshot, so the list can still
    /// be appended to while a caller walks it.
    /// Time: O(n) to take the snapshot, then O(n) to enumerate.
    /// </summary>
    public IEnumerator<JourneyEvent> GetEnumerator()
    {
        foreach (var journeyEvent in ToList())
            yield return journeyEvent;
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
