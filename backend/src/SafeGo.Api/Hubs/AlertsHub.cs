using Microsoft.AspNetCore.SignalR;

namespace SafeGo.Api.Hubs;

/// <summary>
/// Live alert channel (Phase 7). Clients connect to /hubs/alerts and listen
/// for the "SosAlert" message. The app does not call any server methods.
/// </summary>
public class AlertsHub : Hub
{
}
