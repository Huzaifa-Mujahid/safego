using System.Globalization;
using SafeGo.Core.History;
using SafeGo.Core.Models;
using SafeGo.Core.Storage;

namespace SafeGo.Api.Services;

/// <summary>
/// Builds the journey history: user filter, merge sort, binary-search day filter,
/// linear place filter, then newest or oldest order.
/// </summary>
public class HistoryQueryService
{
    private const string DateFormat = "yyyy-MM-dd";

    private readonly JourneyStore _store;

    public HistoryQueryService(JourneyStore store)
    {
        _store = store;
    }

    /// <summary>
    /// Returns the journeys of one user with the filters applied.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// userId is empty, sort is not newest/oldest, or date is not yyyy-MM-dd.
    /// </exception>
    public List<Journey> Query(string? userId, string? sort, string? date, string? place)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("userId is required.");

        string order = string.IsNullOrWhiteSpace(sort) ? "newest" : sort.Trim().ToLowerInvariant();
        if (order is not ("newest" or "oldest"))
            throw new ArgumentException("sort must be 'newest' or 'oldest'.");

        DateTime? day = null;
        if (!string.IsNullOrWhiteSpace(date))
        {
            if (!DateTime.TryParseExact(
                    date.Trim(),
                    DateFormat,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var parsed))
            {
                throw new ArgumentException("date must be in yyyy-MM-dd format.");
            }

            day = parsed;
        }

        var mine = new List<Journey>();
        foreach (var journey in _store.All())
        {
            if (journey.UserId == userId)
                mine.Add(journey);
        }

        // Ascending first: binary search and stable ordering both need it.
        var sorted = HistoryService.MergeSort(mine);

        if (day is not null)
            sorted = HistoryService.FilterByDay(sorted, day.Value);

        if (!string.IsNullOrWhiteSpace(place))
            sorted = HistoryService.FilterByPlaceLinear(sorted, place);

        if (order == "newest")
            sorted.Reverse();

        return sorted;
    }
}
