using SafeGo.Api.Persistence;
using SafeGo.Core.History;
using SafeGo.Core.Models;
using SafeGo.Core.Storage;

namespace SafeGo.Api.Services;

/// <summary>
/// Returns a journey's timeline from the in-memory linked list.
/// Falls back to the repository when the journey has not been loaded yet.
/// </summary>
public class TimelineService
{
    private readonly JourneyStore _store;
    private readonly JourneyTimelines _timelines;
    private readonly IJourneyRepository _repo;

    public TimelineService(
        JourneyStore store,
        JourneyTimelines timelines,
        IJourneyRepository repo)
    {
        _store = store;
        _timelines = timelines;
        _repo = repo;
    }

    /// <summary>
    /// Events in processing order (SOS first when it was queued before the worker ran).
    /// </summary>
    /// <exception cref="JourneyNotFoundException">The journey does not exist.</exception>
    public async Task<IReadOnlyList<JourneyEvent>> GetTimelineAsync(string journeyId)
    {
        if (!_store.Exists(journeyId))
            throw new JourneyNotFoundException(journeyId);

        if (_timelines.TryGet(journeyId, out var cached) && cached is not null && !cached.IsEmpty)
            return cached.ToList();

        // First read after a restart: load from storage, then keep it in memory.
        var events = await _repo.GetEventsAsync(journeyId);
        _timelines.FillIfEmpty(journeyId, events);
        return _timelines.GetOrCreate(journeyId).ToList();
    }
}
