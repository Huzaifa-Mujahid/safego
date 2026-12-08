using SafeGo.Core.Models;

namespace SafeGo.Api.Persistence;

/// <summary>
/// Contract for reading and writing Journey rows to the data store.
/// </summary>
public interface IJourneyRepository
{
    /// <summary>Persists a journey. Uses INSERT ... ON CONFLICT (id) DO NOTHING.</summary>
    Task SaveAsync(Journey journey);

    /// <summary>Returns the journey with the given ID, or null if not found.</summary>
    Task<Journey?> GetAsync(string id);

    /// <summary>Returns all journeys in the store.</summary>
    Task<IReadOnlyList<Journey>> GetAllAsync();

    /// <summary>Inserts one journey event and fills its Id.</summary>
    Task SaveEventAsync(JourneyEvent journeyEvent);

    /// <summary>Returns the events of one journey in time order (oldest first).</summary>
    Task<IReadOnlyList<JourneyEvent>> GetEventsAsync(string journeyId);

    /// <summary>Updates the status column of one journey.</summary>
    Task UpdateStatusAsync(string journeyId, string status);
}
