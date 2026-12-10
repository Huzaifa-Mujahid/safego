namespace SafeGo.Api.Services;

/// <summary>Payload broadcast to every connected dashboard when an SOS is processed.</summary>
public sealed record SosAlertPayload(
    string JourneyId,
    string UserId,
    string? Place,
    DateTime Timestamp);

/// <summary>
/// Sends live journey alerts (Phase 7). Simulated only: no SMS and no calls.
/// </summary>
public interface IAlertService
{
    /// <summary>Broadcasts one SOS alert to all SignalR clients.</summary>
    Task NotifySosAsync(
        string journeyId,
        string userId,
        string? place,
        DateTime timestamp,
        CancellationToken cancellationToken = default);
}
