using SafeGo.Core.History;
using SafeGo.Core.Models;

namespace SafeGo.Tests;

public class HistoryServiceTests
{
    private static Journey Build(string id, DateTime createdAt, string start = "Home",
        string destination = "Uni", params string[] route)
        => new()
        {
            Id = id,
            UserId = "U-1",
            Start = start,
            Destination = destination,
            Route = route.Length == 0 ? new List<string> { start, destination } : route.ToList(),
            CreatedAt = createdAt,
        };

    private static readonly DateTime BaseTime = new(2026, 11, 2, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void MergeSort_Empty_ReturnsEmpty()
    {
        var result = HistoryService.MergeSort(Array.Empty<Journey>());

        Assert.Empty(result);
    }

    [Fact]
    public void MergeSort_Single_ReturnsSame()
    {
        var only = Build("J-1", BaseTime);

        var result = HistoryService.MergeSort(new[] { only });

        Assert.Single(result);
        Assert.Same(only, result[0]);
    }

    [Fact]
    public void MergeSort_AlreadySorted_KeepsOrder()
    {
        var items = Enumerable.Range(0, 5)
            .Select(i => Build($"J-{i}", BaseTime.AddHours(i)))
            .ToList();

        var result = HistoryService.MergeSort(items);

        Assert.Equal(items.Select(j => j.Id), result.Select(j => j.Id));
    }

    [Fact]
    public void MergeSort_ReverseSorted_SortsAscending()
    {
        var items = Enumerable.Range(0, 5)
            .Select(i => Build($"J-{i}", BaseTime.AddHours(4 - i)))
            .ToList();

        var result = HistoryService.MergeSort(items);

        Assert.Equal(
            items.OrderBy(j => j.CreatedAt).Select(j => j.Id),
            result.Select(j => j.Id));
    }

    [Fact]
    public void MergeSort_Random500_MatchesExpectedOrder()
    {
        var random = new Random(42);
        var items = Enumerable.Range(0, 500)
            .Select(i => Build($"J-{i}", BaseTime.AddMinutes(random.Next(0, 5000))))
            .ToList();

        var result = HistoryService.MergeSort(items);

        var expected = items.OrderBy(j => j.CreatedAt).Select(j => j.Id).ToList();
        Assert.Equal(expected, result.Select(j => j.Id).ToList());
    }

    [Fact]
    public void MergeSort_DuplicateDates_KeepOriginalOrder_Stable()
    {
        var sameTime = BaseTime.AddHours(1);
        var items = Enumerable.Range(0, 5)
            .Select(i => Build($"J-{i}", sameTime))
            .ToList();

        var result = HistoryService.MergeSort(items);

        Assert.Equal(items.Select(j => j.Id), result.Select(j => j.Id));
    }

    [Fact]
    public void MergeSort_DoesNotModifyInput()
    {
        var items = new List<Journey>
        {
            Build("J-1", BaseTime.AddHours(2)),
            Build("J-2", BaseTime),
            Build("J-3", BaseTime.AddHours(1)),
        };
        var originalOrder = items.Select(j => j.Id).ToList();

        HistoryService.MergeSort(items);

        Assert.Equal(originalOrder, items.Select(j => j.Id));
    }

    [Fact]
    public void LowerBound_FindsFirstMiddleAndLast()
    {
        var items = Enumerable.Range(0, 5)
            .Select(i => Build($"J-{i}", BaseTime.AddHours(i)))
            .ToList();

        Assert.Equal(0, HistoryService.LowerBound(items, BaseTime));
        Assert.Equal(2, HistoryService.LowerBound(items, BaseTime.AddHours(2)));
        Assert.Equal(4, HistoryService.LowerBound(items, BaseTime.AddHours(4)));
    }

    [Fact]
    public void LowerBound_BeforeAll_ReturnsZero_AfterAll_ReturnsCount()
    {
        var items = Enumerable.Range(0, 5)
            .Select(i => Build($"J-{i}", BaseTime.AddHours(i)))
            .ToList();

        Assert.Equal(0, HistoryService.LowerBound(items, BaseTime.AddDays(-1)));
        Assert.Equal(5, HistoryService.LowerBound(items, BaseTime.AddDays(1)));
    }

    [Fact]
    public void LowerBound_Duplicates_ReturnsFirstMatch()
    {
        var items = new List<Journey>
        {
            Build("J-1", BaseTime),
            Build("J-2", BaseTime.AddHours(1)),
            Build("J-3", BaseTime.AddHours(1)),
            Build("J-4", BaseTime.AddHours(2)),
        };

        Assert.Equal(1, HistoryService.LowerBound(items, BaseTime.AddHours(1)));
    }

    [Fact]
    public void FilterByDay_ReturnsOnlyThatDay()
    {
        var items = new List<Journey>
        {
            Build("J-1", new DateTime(2026, 11, 1, 23, 59, 0, DateTimeKind.Utc)),
            Build("J-2", new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc)),
            Build("J-3", new DateTime(2026, 11, 2, 12, 30, 0, DateTimeKind.Utc)),
            Build("J-4", new DateTime(2026, 11, 3, 0, 1, 0, DateTimeKind.Utc)),
        };

        var result = HistoryService.FilterByDay(items, new DateTime(2026, 11, 2));

        Assert.Equal(new[] { "J-2", "J-3" }, result.Select(j => j.Id));
    }

    [Fact]
    public void FilterByDay_EmptyDay_ReturnsEmpty()
    {
        var items = new[] { Build("J-1", new DateTime(2026, 11, 2, 10, 0, 0, DateTimeKind.Utc)) };

        var result = HistoryService.FilterByDay(items, new DateTime(2026, 11, 9));

        Assert.Empty(result);
    }

    [Fact]
    public void FilterByPlaceLinear_MatchesStartDestinationAndRoutePlace()
    {
        var items = new List<Journey>
        {
            Build("J-1", BaseTime, "Home", "Uni", "Home", "B", "D", "Uni"),
            Build("J-2", BaseTime, "A", "C", "A", "C"),
            Build("J-3", BaseTime, "B", "D", "B", "D"),
        };

        Assert.Equal(new[] { "J-1" }, HistoryService.FilterByPlaceLinear(items, "Home").Select(j => j.Id));
        Assert.Equal(new[] { "J-1" }, HistoryService.FilterByPlaceLinear(items, "uni").Select(j => j.Id));
        Assert.Equal(new[] { "J-1", "J-3" }, HistoryService.FilterByPlaceLinear(items, "b").Select(j => j.Id));
    }

    [Fact]
    public void FilterByPlaceLinear_NoMatch_ReturnsEmpty()
    {
        var items = new[] { Build("J-1", BaseTime) };

        Assert.Empty(HistoryService.FilterByPlaceLinear(items, "Mars"));
    }

    [Fact]
    public void FilterByPlaceLinear_EmptyText_ReturnsEverything()
    {
        var items = new[]
        {
            Build("J-1", BaseTime),
            Build("J-2", BaseTime.AddHours(1)),
        };

        Assert.Equal(2, HistoryService.FilterByPlaceLinear(items, "  ").Count);
    }
}
