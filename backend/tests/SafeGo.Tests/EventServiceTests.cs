using SafeGo.Api.Persistence;
using SafeGo.Api.Services;
using SafeGo.Core.Events;
using SafeGo.Core.Models;
using SafeGo.Core.Storage;

namespace SafeGo.Tests;

public class EventServiceTests
{
    private static (EventService Service, JourneyStore Store, EventProcessor Processor) Build()
    {
        var store = new JourneyStore();
        store.Add(new Journey
        {
            Id = "J-101",
            UserId = "U-1",
            Start = "Home",
            Destination = "Uni",
            Status = "ACTIVE",
        });

        var processor = new EventProcessor();
        return (new EventService(store, processor), store, processor);
    }

    [Fact]
    public async Task Submit_UnknownJourney_ThrowsJourneyNotFound()
    {
        var (service, _, _) = Build();

        await Assert.ThrowsAsync<JourneyNotFoundException>(
            () => service.SubmitAsync("J-999", EventTypes.Started));
    }

    [Theory]
    [InlineData(EventTypes.Sos, 1)]
    [InlineData(EventTypes.SafetyCheck, 2)]
    [InlineData(EventTypes.Deviation, 2)]
    [InlineData(EventTypes.LocationUpdate, 3)]
    [InlineData(EventTypes.Arrived, 3)]
    public async Task Submit_MapsPriorityFromEventType(string eventType, int expectedPriority)
    {
        var (service, _, _) = Build();

        var created = await service.SubmitAsync("J-101", eventType, "B");

        Assert.Equal(expectedPriority, (int)created.Priority);
        Assert.Equal("J-101", created.JourneyId);
        Assert.Equal("B", created.Place);
    }

    [Fact]
    public async Task Submit_NormalizesEventTypeCase()
    {
        var (service, _, _) = Build();

        var created = await service.SubmitAsync("J-101", " sos ");

        Assert.Equal(EventTypes.Sos, created.EventType);
        Assert.Equal(EventPriority.Sos, created.Priority);
    }

    [Fact]
    public async Task Submit_InvalidType_ThrowsArgumentException()
    {
        var (service, _, _) = Build();

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.SubmitAsync("J-101", "TELEPORT"));
    }

    [Fact]
    public async Task Submit_AddsEventToProcessor()
    {
        var (service, _, processor) = Build();

        await service.SubmitAsync("J-101", EventTypes.Started);

        Assert.Equal(1, processor.Count);
        Assert.NotNull(processor.NextEvent());
    }
}
