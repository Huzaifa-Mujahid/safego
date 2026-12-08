using SafeGo.Core.History;
using SafeGo.Core.Models;

namespace SafeGo.Tests;

public class JourneyTimelinesTests
{
    private static JourneyEvent Build(string journeyId, int id) => new()
    {
        Id = id,
        JourneyId = journeyId,
        EventType = EventTypes.LocationUpdate,
        Priority = EventPriority.Normal,
        CreatedAt = DateTime.UtcNow,
    };

    [Fact]
    public void SeparateJourneys_HaveSeparateTimelines()
    {
        var timelines = new JourneyTimelines();

        timelines.Append("J-101", Build("J-101", 1));
        timelines.Append("J-101", Build("J-101", 2));
        timelines.Append("J-102", Build("J-102", 3));

        Assert.Equal(2, timelines.GetOrCreate("J-101").Count);
        Assert.Equal(1, timelines.GetOrCreate("J-102").Count);
        Assert.Equal(2, timelines.Count);
    }

    [Fact]
    public void MissingJourney_TryGet_ReturnsFalse()
    {
        var timelines = new JourneyTimelines();

        Assert.False(timelines.TryGet("J-999", out var timeline));
        Assert.Null(timeline);
    }

    [Fact]
    public void ParallelAppends_AreAllKept()
    {
        var timelines = new JourneyTimelines();

        Parallel.For(0, 100, i => timelines.Append("J-101", Build("J-101", i)));

        var history = timelines.GetOrCreate("J-101");
        Assert.Equal(100, history.Count);
        Assert.Equal(100, history.ToList().Select(e => e.Id).Distinct().Count());
    }

    [Fact]
    public void FillIfEmpty_LoadsOnlyOnce()
    {
        var timelines = new JourneyTimelines();
        var firstLoad = new[] { Build("J-101", 1), Build("J-101", 2) };
        var secondLoad = new[] { Build("J-101", 3) };

        timelines.FillIfEmpty("J-101", firstLoad);
        timelines.FillIfEmpty("J-101", secondLoad);

        Assert.Equal(2, timelines.GetOrCreate("J-101").Count);
    }
}
