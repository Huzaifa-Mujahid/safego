using SafeGo.Core.Models;

namespace SafeGo.Core.Storage;

/// <summary>
/// In-memory hash table that keeps every active journey.
/// Lookup, insert: O(1) average (Dictionary).
/// All methods are thread-safe — multiple API requests may run in parallel.
/// </summary>
public class JourneyStore
{
    // hash table: journey ID -> Journey
    private readonly Dictionary<string, Journey> _store = new();
    private readonly object _lock = new();

    /// <summary>
    /// Adds a journey to the store.
    /// Time: O(1) average.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when the ID already exists.</exception>
    public void Add(Journey journey)
    {
        lock (_lock)
        {
            if (_store.ContainsKey(journey.Id))
                throw new InvalidOperationException($"Journey '{journey.Id}' already exists in the store.");
            _store[journey.Id] = journey;
        }
    }

    /// <summary>
    /// Returns the journey with the given ID, or <c>null</c> if not found.
    /// Time: O(1) average.
    /// </summary>
    public Journey? Get(string id)
    {
        lock (_lock)
        {
            return _store.TryGetValue(id, out var j) ? j : null;
        }
    }

    /// <summary>Returns true when the ID is in the store. O(1) average.</summary>
    public bool Exists(string id)
    {
        lock (_lock)
        {
            return _store.ContainsKey(id);
        }
    }

    /// <summary>Returns a snapshot of all journeys currently in the store.</summary>
    public IReadOnlyList<Journey> All()
    {
        lock (_lock)
        {
            return _store.Values.ToList().AsReadOnly();
        }
    }
}
