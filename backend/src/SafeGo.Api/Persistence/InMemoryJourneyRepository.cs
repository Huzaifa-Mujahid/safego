using SafeGo.Core.Models;

namespace SafeGo.Api.Persistence;

/// <summary>
/// In-memory repository used in tests. Never touches Supabase.
/// </summary>
public class InMemoryJourneyRepository : IJourneyRepository
{
    private readonly Dictionary<string, Journey> _store = new();

    public Task SaveAsync(Journey journey)
    {
        // idempotent: silently overwrite (mirrors ON CONFLICT DO NOTHING behaviour)
        _store[journey.Id] = journey;
        return Task.CompletedTask;
    }

    public Task<Journey?> GetAsync(string id)
    {
        _store.TryGetValue(id, out var j);
        return Task.FromResult(j);
    }

    public Task<IReadOnlyList<Journey>> GetAllAsync()
    {
        IReadOnlyList<Journey> list = _store.Values.ToList().AsReadOnly();
        return Task.FromResult(list);
    }
}
