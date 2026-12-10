using Microsoft.Extensions.Logging.Abstractions;
using SafeGo.Api.Persistence;
using SafeGo.Api.Services;
using SafeGo.Core.Events;
using SafeGo.Core.History;
using SafeGo.Core.Models;
using SafeGo.Core.Storage;

namespace SafeGo.Tests;

public class TimelineServiceTests
{
    private sealed record Harness(
        TimelineService Timeline,
        InMemoryJourneyRepository Repo,
        JourneyStore Store,
        JourneyTimelines Timelines,
        EventProcessingWorker Worker,
        EventProcessor Processor);

    private static async Task<Harness> BuildAsync()
    {
        var store = new JourneyStore();
        var journey = new Journey
        {
            Id = "J-101",
            UserId = "U-1",
            Start = "Home",
            Destination = "Uni",
            Status = "ACTIVE",
        };
        store.Add(journey);

        var repo = new InMemoryJourneyRepository();
        await repo.SaveAsync(journey);

        var processor = new EventProcessor();
        var timelines = new JourneyTimelines();
        var worker = new EventProcessingWorker(
            processor, repo, store, timelines, new FakeAlertService(),
            NullLogger<EventProcessingWorker>.Instance);
        var timeline = new TimelineService(store, timelines, repo);

        return new Harness(timeline, repo, store, timelines, worker, processor);
    }

    private static JourneyEvent Build(string eventType, int minutesAfterStart)
    {
        var baseTime = new DateTime(2026, 11, 2, 10, 0, 0, DateTimeKind.Utc);

        return new JourneyEvent
        {
            JourneyId = "J-101",
            EventType = eventType,
            Priority = EventPriorityMap.FromEventType(eventType),
            CreatedAt = baseTime.AddMinutes(minutesAfterStart),
        };
    }

    [Fact]
    public async Task ProcessedEvents_AppearInProcessingOrder_SosFirst()
    {
        var harness = await BuildAsync();
        harness.Processor.Submit(Build(EventTypes.LocationUpdate, 1));
        harness.Processor.Submit(Build(EventTypes.LocationUpdate, 2));
        harness.Processor.Submit(Build(EventTypes.LocationUpdate, 3));
        harness.Processor.Submit(Build(EventTypes.Sos, 4));

        await harness.Worker.ProcessAllPendingAsync();
        var timeline = await harness.Timeline.GetTimelineAsync("J-101");

        Assert.Equal(4, timeline.Count);
        Assert.Equal(EventTypes.Sos, timeline[0].EventType);
        Assert.Equal(
            new[] { EventTypes.LocationUpdate, EventTypes.LocationUpdate, EventTypes.LocationUpdate },
            timeline.Skip(1).Select(e => e.EventType));
    }

    [Fact]
    public async Task UnknownJourney_ThrowsJourneyNotFound()
    {
        var harness = await BuildAsync();

        await Assert.ThrowsAsync<JourneyNotFoundException>(
            () => harness.Timeline.GetTimelineAsync("J-999"));
    }

    [Fact]
    public async Task EmptyTimeline_LoadsEventsFromRepository()
    {
        var harness = await BuildAsync();
        await harness.Repo.SaveEventAsync(Build(EventTypes.Started, 0));
        await harness.Repo.SaveEventAsync(Build(EventTypes.Arrived, 5));

        var timeline = await harness.Timeline.GetTimelineAsync("J-101");

        Assert.Equal(2, timeline.Count);
        Assert.Equal(EventTypes.Started, timeline[0].EventType);
        Assert.Equal(EventTypes.Arrived, timeline[1].EventType);
        // cached now, so a second read is served from memory
        Assert.Equal(2, harness.Timelines.GetOrCreate("J-101").Count);
    }
}
