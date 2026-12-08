using SafeGo.Core.History;
using SafeGo.Core.Models;

namespace SafeGo.Tests;

public class EventHistoryTests
{
    private static JourneyEvent Build(int order) => new()
    {
        Id = order,
        JourneyId = "J-101",
        EventType = EventTypes.LocationUpdate,
        Priority = EventPriority.Normal,
        CreatedAt = new DateTime(2026, 11, 2, 10, 0, 0, DateTimeKind.Utc).AddMinutes(order),
    };

    [Fact]
    public void NewHistory_IsEmpty()
    {
        var history = new EventHistory();

        Assert.True(history.IsEmpty);
        Assert.Equal(0, history.Count);
        Assert.Null(history.First);
        Assert.Null(history.Last);
        Assert.Empty(history);
    }

    [Fact]
    public void AppendOne_SetsFirstAndLast()
    {
        var history = new EventHistory();
        var only = Build(1);

        history.Append(only);

        Assert.False(history.IsEmpty);
        Assert.Equal(1, history.Count);
        Assert.Same(only, history.First);
        Assert.Same(only, history.Last);
        Assert.Same(only, history.ToList()[0]);
    }

    [Fact]
    public void AppendFive_KeepsInsertionOrder()
    {
        var history = new EventHistory();
        var events = Enumerable.Range(1, 5).Select(Build).ToList();

        foreach (var journeyEvent in events)
            history.Append(journeyEvent);

        Assert.Equal(5, history.Count);
        Assert.Equal(events, history.ToList());
        Assert.Same(events[0], history.First);
        Assert.Same(events[4], history.Last);
    }

    [Fact]
    public void EnumerationTwice_GivesSameResult()
    {
        var history = new EventHistory();
        foreach (var journeyEvent in Enumerable.Range(1, 3).Select(Build))
            history.Append(journeyEvent);

        var firstPass = history.ToList();
        var secondPass = history.ToList();

        Assert.Equal(firstPass, secondPass);
        Assert.Equal(firstPass, history.ToList());
    }

    [Fact]
    public void AppendMany_StaysInOrder()
    {
        var history = new EventHistory();
        var events = Enumerable.Range(0, 10_000).Select(Build).ToList();

        foreach (var journeyEvent in events)
            history.Append(journeyEvent);

        Assert.Equal(10_000, history.Count);
        Assert.Same(events[0], history.First);
        Assert.Same(events[^1], history.Last);
        Assert.Equal(events, history.ToList());
    }

    [Fact]
    public void Append_Null_Throws()
    {
        var history = new EventHistory();

        Assert.Throws<ArgumentNullException>(() => history.Append(null!));
    }
}
