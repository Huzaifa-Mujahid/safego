using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using SafeGo.Api.Hubs;
using SafeGo.Api.Services;

namespace SafeGo.Tests;

public class AlertServiceTests
{
    /// <summary>Records every message that would be sent to clients.</summary>
    private sealed class FakeClientProxy : IClientProxy
    {
        public List<(string Method, object?[] Args)> Sent { get; } = new();

        public Task SendCoreAsync(
            string method,
            object?[] args,
            CancellationToken cancellationToken = default)
        {
            Sent.Add((method, args));
            return Task.CompletedTask;
        }
    }

    private sealed class FakeHubClients : IHubClients
    {
        public FakeClientProxy Proxy { get; } = new();

        public IClientProxy All => Proxy;
        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => Proxy;
        public IClientProxy Client(string connectionId) => Proxy;
        public IClientProxy Clients(IReadOnlyList<string> connectionIds) => Proxy;
        public IClientProxy Group(string groupName) => Proxy;
        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => Proxy;
        public IClientProxy Groups(IReadOnlyList<string> groupNames) => Proxy;
        public IClientProxy User(string userId) => Proxy;
        public IClientProxy Users(IReadOnlyList<string> userIds) => Proxy;
    }

    private sealed class FakeHubContext : IHubContext<AlertsHub>
    {
        public FakeHubClients FakeClients { get; } = new();

        public IHubClients Clients => FakeClients;

        public IGroupManager Groups => throw new NotSupportedException();
    }

    [Fact]
    public async Task NotifySos_BroadcastsOnce_WithTheRightPayload()
    {
        var hub = new FakeHubContext();
        var service = new AlertService(hub, NullLogger<AlertService>.Instance);
        var timestamp = new DateTime(2026, 11, 2, 10, 30, 0, DateTimeKind.Utc);

        await service.NotifySosAsync("J-101", "U-1", "D", timestamp);

        var sent = Assert.Single(hub.FakeClients.Proxy.Sent);
        Assert.Equal("SosAlert", sent.Method);

        var payload = Assert.IsType<SosAlertPayload>(Assert.Single(sent.Args));
        Assert.Equal("J-101", payload.JourneyId);
        Assert.Equal("U-1", payload.UserId);
        Assert.Equal("D", payload.Place);
        Assert.Equal(timestamp, payload.Timestamp);
    }

    [Fact]
    public async Task NotifySos_WithoutPlace_StillBroadcasts()
    {
        var hub = new FakeHubContext();
        var service = new AlertService(hub, NullLogger<AlertService>.Instance);

        await service.NotifySosAsync("J-102", "U-2", null, DateTime.UtcNow);

        var sent = Assert.Single(hub.FakeClients.Proxy.Sent);
        var payload = Assert.IsType<SosAlertPayload>(Assert.Single(sent.Args));
        Assert.Null(payload.Place);
    }
}

/// <summary>Simple fake used by the worker and timeline tests.</summary>
public sealed class FakeAlertService : IAlertService
{
    public List<(string JourneyId, string UserId, string? Place, DateTime Timestamp)> Calls { get; } = new();

    public Task NotifySosAsync(
        string journeyId,
        string userId,
        string? place,
        DateTime timestamp,
        CancellationToken cancellationToken = default)
    {
        Calls.Add((journeyId, userId, place, timestamp));
        return Task.CompletedTask;
    }
}
