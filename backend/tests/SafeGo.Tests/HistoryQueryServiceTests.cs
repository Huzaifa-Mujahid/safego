using SafeGo.Api.Services;
using SafeGo.Core.Models;
using SafeGo.Core.Storage;

namespace SafeGo.Tests;

public class HistoryQueryServiceTests
{
    private static readonly DateTime Day1 = new(2026, 11, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Day2 = new(2026, 11, 2, 9, 0, 0, DateTimeKind.Utc);

    private static HistoryQueryService Build()
    {
        var store = new JourneyStore();

        store.Add(new Journey
        {
            Id = "J-1",
            UserId = "U-1",
            Start = "Home",
            Destination = "Uni",
            Route = new List<string> { "Home", "B", "D", "Uni" },
            CreatedAt = Day1,
        });
        store.Add(new Journey
        {
            Id = "J-2",
            UserId = "U-1",
            Start = "A",
            Destination = "C",
            Route = new List<string> { "A", "C" },
            CreatedAt = Day2,
        });
        store.Add(new Journey
        {
            Id = "J-3",
            UserId = "U-1",
            Start = "B",
            Destination = "D",
            Route = new List<string> { "B", "D" },
            CreatedAt = Day2.AddHours(1),
        });
        store.Add(new Journey
        {
            Id = "J-4",
            UserId = "U-2",
            Start = "Home",
            Destination = "Uni",
            Route = new List<string> { "Home", "B", "D", "Uni" },
            CreatedAt = Day2.AddHours(2),
        });

        return new HistoryQueryService(store);
    }

    [Fact]
    public void Newest_SortsDescending()
    {
        var result = Build().Query("U-1", "newest", null, null);

        Assert.Equal(new[] { "J-3", "J-2", "J-1" }, result.Select(j => j.Id));
    }

    [Fact]
    public void Oldest_SortsAscending()
    {
        var result = Build().Query("U-1", "oldest", null, null);

        Assert.Equal(new[] { "J-1", "J-2", "J-3" }, result.Select(j => j.Id));
    }

    [Fact]
    public void MissingSort_DefaultsToNewest()
    {
        var result = Build().Query("U-1", null, null, null);

        Assert.Equal(new[] { "J-3", "J-2", "J-1" }, result.Select(j => j.Id));
    }

    [Fact]
    public void DateFilter_UsesBinarySearch()
    {
        var result = Build().Query("U-1", "oldest", "2026-11-02", null);

        Assert.Equal(new[] { "J-2", "J-3" }, result.Select(j => j.Id));
    }

    [Fact]
    public void PlaceFilter_MatchesRoutePlaces()
    {
        var result = Build().Query("U-1", "oldest", null, "B");

        Assert.Equal(new[] { "J-1", "J-3" }, result.Select(j => j.Id));
    }

    [Fact]
    public void DateAndPlaceFilters_Combine()
    {
        var result = Build().Query("U-1", "newest", "2026-11-02", "D");

        Assert.Equal(new[] { "J-3" }, result.Select(j => j.Id));
    }

    [Fact]
    public void OtherUsers_AreExcluded()
    {
        var result = Build().Query("U-2", "oldest", null, null);

        Assert.Equal(new[] { "J-4" }, result.Select(j => j.Id));
    }

    [Fact]
    public void UnknownUser_ReturnsEmptyList()
    {
        var result = Build().Query("U-999", "newest", null, null);

        Assert.Empty(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void EmptyUserId_Throws(string? userId)
    {
        Assert.Throws<ArgumentException>(() => Build().Query(userId, "newest", null, null));
    }

    [Fact]
    public void BadSort_Throws()
    {
        Assert.Throws<ArgumentException>(() => Build().Query("U-1", "sideways", null, null));
    }

    [Fact]
    public void BadDate_Throws()
    {
        Assert.Throws<ArgumentException>(() => Build().Query("U-1", "newest", "02-11-2026", null));
    }
}
