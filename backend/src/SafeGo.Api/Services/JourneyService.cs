using SafeGo.Api.Data;
using SafeGo.Api.Persistence;
using SafeGo.Core.Graph;
using SafeGo.Core.Models;
using SafeGo.Core.Routing;
using SafeGo.Core.Storage;

namespace SafeGo.Api.Services;

/// <summary>
/// Orchestrates journey creation and lookup.
/// Uses RoadGraph/RouteFinder for routing and JourneyStore for fast in-memory access.
/// All database I/O is delegated to IJourneyRepository.
/// </summary>
public class JourneyService
{
    private readonly RoadGraph _graph;
    private readonly RouteFinder _finder;
    private readonly JourneyStore _store;
    private readonly IJourneyRepository _repo;

    // thread-safe counter. Interlocked.Increment returns the new value,
    // so starting at 100 gives J-101 on the first call.
    private int _counter = 100;

    public JourneyService(
        RoadGraph graph,
        RouteFinder finder,
        JourneyStore store,
        IJourneyRepository repo)
    {
        _graph  = graph;
        _finder = finder;
        _store  = store;
        _repo   = repo;
    }

    /// <summary>
    /// Loads existing journeys from the repository into the in-memory store
    /// and sets the ID counter so new IDs do not collide.
    /// Call once at startup before handling any requests.
    /// </summary>
    public async Task InitializeAsync()
    {
        var existing = await _repo.GetAllAsync();
        int maxNumber = 100; // minimum will give counter = 101

        foreach (var journey in existing)
        {
            // silently skip if already in the store (shouldn't happen at startup)
            if (!_store.Exists(journey.Id))
                _store.Add(journey);

            // parse the numeric suffix from "J-NNN"
            if (journey.Id.StartsWith("J-") &&
                int.TryParse(journey.Id[2..], out int num) &&
                num > maxNumber)
            {
                maxNumber = num;
            }
        }

        _counter = maxNumber; // Interlocked.Increment adds 1, so next ID = maxNumber + 1
    }

    /// <summary>
    /// Creates a new journey from <paramref name="start"/> to <paramref name="destination"/>.
    /// </summary>
    /// <exception cref="NoRouteFoundException">
    /// Thrown when start/destination is unknown or no path exists.
    /// </exception>
    public async Task<Journey> StartJourneyAsync(string userId, string start, string destination)
    {
        RouteResult? result;
        try
        {
            // FindShortestPath throws ArgumentException when start is not in the graph
            result = _finder.FindShortestPath(start, destination);
        }
        catch (ArgumentException)
        {
            throw new NoRouteFoundException(start, destination);
        }

        if (result is null)
            throw new NoRouteFoundException(start, destination);

        // generate a unique ID atomically; Interlocked.Increment returns the new value
        int number = Interlocked.Increment(ref _counter);
        string id = $"J-{number}";

        var journey = new Journey
        {
            Id          = id,
            UserId      = userId,
            Start       = start,
            Destination = destination,
            Route       = result.Path,
            EtaMinutes  = result.TotalMinutes,
            Status      = "ACTIVE",
            CreatedAt   = DateTime.UtcNow,
        };

        _store.Add(journey);
        await _repo.SaveAsync(journey);

        return journey;
    }

    /// <summary>
    /// Returns the journey for <paramref name="id"/>, checking the in-memory store first.
    /// If not in the store, falls back to the repository and caches the result.
    /// Returns null if not found anywhere.
    /// </summary>
    public async Task<Journey?> GetJourneyAsync(string id)
    {
        var cached = _store.Get(id);
        if (cached is not null)
            return cached;

        // fall back to the repository
        var fromRepo = await _repo.GetAsync(id);
        if (fromRepo is not null)
            _store.Add(fromRepo); // cache it

        return fromRepo;
    }

    /// <summary>
    /// Returns the public list of places (excludes "Island" and any other isolated nodes).
    /// </summary>
    public IReadOnlyList<string> GetPlaces() => SampleGraph.PublicPlaces;
}
