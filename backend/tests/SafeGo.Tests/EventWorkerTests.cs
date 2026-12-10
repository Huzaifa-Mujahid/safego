using Microsoft.Extensions.Logging.Abstractions;
using SafeGo.Api.Persistence;
using SafeGo.Api.Services;
using SafeGo.Core.Events;
using SafeGo.Core.History;
using SafeGo.Core.Models;
using SafeGo.Core.Storage;

namespace SafeGo.Tests;

public class EventWorkerTests
{
    private static async Task<(EventProcessingWorker Worker, InMemoryJourneyRepository Repo, JourneyStore Store, EventProcessor Processor, FakeAlertService Alerts)> BuildAsync()
    {
        var store = new JourneyStore();
        var first = new Journey { Id = "J-101", UserId = "U-1", Start = "Home", Destination = "Uni" };
        var second = new Journey { Id = "J-102", UserId = "U-2", Start = "B", Destination = "D" };
        store.Add(first);
        store.Add(second);

        var repo = new InMemoryJourneyRepository();
        await repo.SaveAsync(first);
        await repo.SaveAsync(second);

        var processor = new EventProcessor();
        var timelines = new JourneyTimelines();
        var alerts = new FakeAlertService();
        var worker = new EventProcessingWorker(
            processor, repo, store, timelines, alerts, NullLogger<EventProcessingWorker>.Instance);

        return (worker, repo, store, processor, alerts);
    }

    private static JourneyEvent Build(string journeyId, string eventType) => new()
    {
        JourneyId = journeyId,
        EventType = eventType,
        Priority = EventPriorityMap.FromEventType(eventType),
        CreatedAt = DateTime.UtcNow,
    };

    [Fact]
    public async Task ProcessAllPending_SavesEventsAndUpdatesStatus()
    {
        var (worker, repo, store, processor, _) = await BuildAsync();
        processor.Submit(Build("J-101", EventTypes.LocationUpdate));
        processor.Submit(Build("J-101", EventTypes.Sos));
        processor.Submit(Build("J-102", EventTypes.Arrived));

        int processed = await worker.ProcessAllPendingAsync();

        Assert.Equal(3, processed);
        Assert.Equal(0, processor.Count);

        var saved = await repo.GetEventsAsync("J-101");
        Assert.Equal(2, saved.Count);
        Assert.All(saved, e => Assert.True(e.Id > 0));

        Assert.Equal("SOS", store.Get("J-101")!.Status);
        Assert.Equal("COMPLETED", store.Get("J-102")!.Status);
        Assert.Equal("SOS", (await repo.GetAsync("J-101"))!.Status);
    }

    [Fact]
    public async Task ProcessAllPending_NormalEvent_DoesNotChangeStatus()
    {
        var (worker, _, store, processor, _) = await BuildAsync();
        processor.Submit(Build("J-101", EventTypes.ImSafe));

        await worker.ProcessAllPendingAsync();

        Assert.Equal("ACTIVE", store.Get("J-101")!.Status);
    }

    [Fact]
    public async Task ProcessAllPending_NoEvents_ReturnsZero()
    {
        var (worker, _, _, _, _) = await BuildAsync();

        int processed = await worker.ProcessAllPendingAsync();

        Assert.Equal(0, processed);
    }

    [Fact]
    public async Task ProcessAllPending_Sos_BroadcastsAlert()
    {
        var (worker, _, _, processor, alerts) = await BuildAsync();
        var sos = Build("J-101", EventTypes.Sos);
        processor.Submit(sos);

        await worker.ProcessAllPendingAsync();

        var call = Assert.Single(alerts.Calls);
        Assert.Equal("J-101", call.JourneyId);
        Assert.Equal("U-1", call.UserId);
        Assert.Equal(sos.Place, call.Place);
        Assert.Equal(sos.CreatedAt, call.Timestamp);
    }

    [Fact]
    public async Task ProcessAllPending_NormalEvent_DoesNotBroadcastAlert()
    {
        var (worker, _, _, processor, alerts) = await BuildAsync();
        processor.Submit(Build("J-101", EventTypes.ImSafe));

        await worker.ProcessAllPendingAsync();

        Assert.Empty(alerts.Calls);
    }
}


