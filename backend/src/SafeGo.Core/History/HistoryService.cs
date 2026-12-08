using SafeGo.Core.Models;

namespace SafeGo.Core.History;

/// <summary>
/// Hand-written sorting and searching for the journey history (Phase 4).
/// No List.Sort, Array.Sort or LINQ OrderBy — the algorithms are the coursework.
///
/// The list is sorted by CreatedAt ASCENDING first because binary search only works on
/// ascending data. "newest first" is simply that sorted list reversed.
/// </summary>
public static class HistoryService
{
    /// <summary>
    /// Stable top-down merge sort by CreatedAt (oldest first).
    /// Returns a NEW list; the input is not modified.
    /// Time: O(n log n). Extra space: O(n).
    /// </summary>
    public static List<Journey> MergeSort(IReadOnlyList<Journey> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var copy = new List<Journey>(items.Count);
        for (int i = 0; i < items.Count; i++)
            copy.Add(items[i]);

        return Sort(copy);
    }

    /// <summary>
    /// Binary search for the first journey with CreatedAt &gt;= <paramref name="date"/>.
    /// Returns the list length when every journey is older than the date.
    /// Time: O(log n). Requires an ascending list.
    /// </summary>
    public static int LowerBound(IReadOnlyList<Journey> sortedAscending, DateTime date)
    {
        ArgumentNullException.ThrowIfNull(sortedAscending);

        int low = 0;
        int high = sortedAscending.Count;

        while (low < high)
        {
            int mid = low + (high - low) / 2;

            if (sortedAscending[mid].CreatedAt < date)
                low = mid + 1;
            else
                high = mid;
        }

        return low;
    }

    /// <summary>
    /// Journeys created on one UTC day (00:00 to 24:00).
    /// Uses two binary searches, so no full scan is needed.
    /// Time: O(log n + k) for k results.
    /// </summary>
    public static List<Journey> FilterByDay(IReadOnlyList<Journey> sortedAscending, DateTime day)
    {
        ArgumentNullException.ThrowIfNull(sortedAscending);

        DateTime start = day.Date;
        DateTime end = start.AddDays(1);

        int from = LowerBound(sortedAscending, start);
        int to = LowerBound(sortedAscending, end);

        var result = new List<Journey>(Math.Max(0, to - from));
        for (int i = from; i < to; i++)
            result.Add(sortedAscending[i]);

        return result;
    }

    /// <summary>
    /// Keeps journeys whose start, destination or any route place contains the text
    /// (case-insensitive, substring so partial typing works).
    ///
    /// This is a LINEAR search, O(n), because binary search cannot be used here:
    /// the place names are not sorted, and the filter can match any of several fields.
    /// </summary>
    public static List<Journey> FilterByPlaceLinear(
        IReadOnlyList<Journey> items,
        string place)
    {
        ArgumentNullException.ThrowIfNull(items);

        string needle = (place ?? string.Empty).Trim();
        var result = new List<Journey>();

        if (needle.Length == 0)
        {
            for (int i = 0; i < items.Count; i++)
                result.Add(items[i]);
            return result;
        }

        for (int i = 0; i < items.Count; i++)
        {
            var journey = items[i];

            if (Matches(journey.Start, needle)
                || Matches(journey.Destination, needle)
                || journey.Route.Any(routePlace => Matches(routePlace, needle)))
            {
                result.Add(journey);
            }
        }

        return result;
    }

    private static bool Matches(string? value, string needle)
        => value is not null
           && value.Contains(needle, StringComparison.OrdinalIgnoreCase);

    // Classic top-down merge sort. Stability comes from taking the left item on equal dates.
    private static List<Journey> Sort(List<Journey> items)
    {
        if (items.Count <= 1)
            return items;

        int middle = items.Count / 2;
        var left = Sort(items.GetRange(0, middle));
        var right = Sort(items.GetRange(middle, items.Count - middle));

        return Merge(left, right);
    }

    private static List<Journey> Merge(List<Journey> left, List<Journey> right)
    {
        var merged = new List<Journey>(left.Count + right.Count);
        int i = 0;
        int j = 0;

        while (i < left.Count && j < right.Count)
        {
            // "<=" keeps equal dates in their original order (left came first) — stable.
            if (left[i].CreatedAt <= right[j].CreatedAt)
                merged.Add(left[i++]);
            else
                merged.Add(right[j++]);
        }

        while (i < left.Count)
            merged.Add(left[i++]);

        while (j < right.Count)
            merged.Add(right[j++]);

        return merged;
    }
}
