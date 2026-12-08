using SafeGo.Core.Events;
using SafeGo.Core.Models;

namespace SafeGo.Tests;

public class EventProcessorTests
{
    private static JourneyEvent Build(string eventType, string journeyId = "J-101")
        => new()
        {
            JourneyId = journeyId,
            EventType = eventType,
            Priority = EventPriorityMap.FromEventType(eventType),
            CreatedAt = DateTime.UtcNow,
        };

    [Fact]
    public void NormalEvents_ComeOutFifo()
    {
        var processor = new EventProcessor();
        var first = Build(EventTypes.LocationUpdate);
        var second = Build(EventTypes.ImSafe);

        processor.Submit(first);
        processor.Submit(second);

        Assert.Same(first, processor.NextEvent());
        Assert.Same(second, processor.NextEvent());
        Assert.Null(processor.NextEvent());
    }

    [Fact]
    public void Sos_JumpsBeforeEarlierNormalEvents()
    {
        var processor = new EventProcessor();
        var normalOne = Build(EventTypes.LocationUpdate);
        var normalTwo = Build(EventTypes.Arrived);
        var sos = Build(EventTypes.Sos);

        processor.Submit(normalOne);
        processor.Submit(normalTwo);
        processor.Submit(sos);

        Assert.Same(sos, processor.NextEvent());
        Assert.Same(normalOne, processor.NextEvent());
        Assert.Same(normalTwo, processor.NextEvent());
    }

    [Fact]
    public void Sos_ComesBeforeSafetyCheck_AndEqualPrioritiesKeepArrivalOrder()
    {
        var processor = new EventProcessor();
        var safety = Build(EventTypes.SafetyCheck);
        var sosOne = Build(EventTypes.Sos);
        var sosTwo = Build(EventTypes.Sos);

        processor.Submit(safety);
        processor.Submit(sosOne);
        processor.Submit(sosTwo);

        Assert.Same(sosOne, processor.NextEvent());
        Assert.Same(sosTwo, processor.NextEvent());
        Assert.Same(safety, processor.NextEvent());
    }

    [Fact]
    public void NextEvent_Empty_ReturnsNull()
    {
        var processor = new EventProcessor();

        Assert.Null(processor.NextEvent());
        Assert.Equal(0, processor.Count);
    }

    [Fact]
    public void Count_AfterParallelSubmits_IsCorrect()
    {
        var processor = new EventProcessor();

        Parallel.For(0, 100, i =>
        {
            var type = i % 5 == 0 ? EventTypes.Sos : EventTypes.LocationUpdate;
            processor.Submit(Build(type, $"J-{i}"));
        });

        Assert.Equal(100, processor.Count);

        int drained = 0;
        while (processor.NextEvent() is not null)
            drained++;

        Assert.Equal(100, drained);
        Assert.Equal(0, processor.Count);
    }
}
