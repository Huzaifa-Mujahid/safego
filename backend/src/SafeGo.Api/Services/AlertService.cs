using Microsoft.AspNetCore.SignalR;
using SafeGo.Api.Hubs;

namespace SafeGo.Api.Services;

/// <summary>
/// Sends SOS alerts to all connected clients through SignalR.
/// The simple log line from the earlier phases is kept.
/// </summary>
public class AlertService : IAlertService
{
    private readonly IHubContext<AlertsHub> _hub;
    private readonly ILogger<AlertService> _logger;

    public AlertService(IHubContext<AlertsHub> hub, ILogger<AlertService> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public async Task NotifySosAsync(
        string journeyId,
        string userId,
        string? place,
        DateTime timestamp,
        CancellationToken cancellationToken = default)
    {
        _logger.LogWarning(
            "SOS alert: journey {JourneyId}, user {UserId}, place {Place}",
            journeyId,
            userId,
            place ?? "unknown");

        var payload = new SosAlertPayload(journeyId, userId, place, timestamp);

        // SignalR serializes this with camelCase names: journeyId, userId, place, timestamp.
        await _hub.Clients.All.SendAsync("SosAlert", payload, cancellationToken);
    }
}
