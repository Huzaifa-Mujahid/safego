# P11 - Huzaifa - Backend Phase 4: merge sort + binary search history

You are the lead developer on **SafeGo** (4-person university project).
This prompt implements the history sorting, searching and the history endpoint.

## Start only after
Phase 2 + 3 (P10) are merged into `main` and you have pulled `main`.

## Context you must read first
- `ARCHITECTURE.md` - sections 6.2, 6.3 and 6.6 (history query contract).
- `SafeGo.Core/Storage/JourneyStore.cs` (how to get all journeys).

## Rules
- Hand-written DSA only. Forbidden: `List.Sort`, `Array.Sort`, LINQ `OrderBy` for the history sort.
- No new NuGet packages. Short comments, XML docs with complexity.
- Controllers contain no logic.

## Your files
- `backend/src/SafeGo.Core/History/HistoryService.cs` (new)
- `backend/src/SafeGo.Api/Services/HistoryQueryService.cs` (new)
- `backend/src/SafeGo.Api/Controllers/JourneysController.cs` (add the history GET only)
- `backend/src/SafeGo.Api/Program.cs` (register the service)
- `backend/tests/SafeGo.Tests/HistoryServiceTests.cs`, `HistoryQueryServiceTests.cs` (new)
- `backend/tests/SafeGo.Tests/ApiTests.cs` (add history API tests)
- `README.md` (short "Phase 4 demo" section only)

## Task

### A) Core HistoryService (hand-written, no built-in sorting or searching)
- `MergeSort(IReadOnlyList<Journey> items) -> List<Journey>`
  - sorts by `CreatedAt` ASCENDING, STABLE (equal dates keep their original order)
  - classic top-down merge sort with a `Merge(left, right)` helper; returns a NEW list
  - O(n log n) time, O(n) extra space
- `LowerBound(IReadOnlyList<Journey> sortedAscending, DateTime date) -> int`
  - binary search: index of the first journey with `CreatedAt >= date` (list length if none)
  - O(log n)
- `FilterByDay(sortedAscending, DateTime day) -> List<Journey>`
  - uses TWO binary searches: `LowerBound(day start)` and `LowerBound(next day start)`,
    returns that slice
- `FilterByPlaceLinear(items, string place) -> List<Journey>`
  - LINEAR search, case-insensitive: matches `Start`, `Destination` or any place in `Route`
  - O(n); document why binary search cannot be used here (text is not sorted)
- XML docs with complexity and a comment explaining why the list is sorted ascending first.

### B) API
- `HistoryQueryService.Query(userId, sort, date?, place?) -> List<Journey>`:
  1. take the user's journeys from `JourneyStore.All()` (filter by `userId`)
  2. `MergeSort` ascending
  3. if `date` given: `FilterByDay` (binary search)
  4. if `place` given: `FilterByPlaceLinear`
  5. `sort = "newest"` (default) -> reverse the list; `"oldest"` -> keep
  - invalid `sort` value or invalid date format -> `ArgumentException`
- `GET /api/journeys?userId=&sort=&date=&place=` in `JourneysController`
  (do not break POST and GET `{id}`):
  - `400 { message }` if `userId` is empty or the date/sort is invalid
  - `200` list (empty list is OK)
- Register `HistoryQueryService` in `Program.cs`.

### C) xUnit tests
`HistoryServiceTests` (use built-in sorting ONLY inside the test to build the expected result):
- MergeSort: empty, single, already sorted, reverse sorted, random 500 items match the expected
  order, duplicates are STABLE, the original list is not modified.
- LowerBound: found first/middle/last, date before all (0), date after all (Count), duplicates
  return the FIRST matching index.
- FilterByDay returns only that day; empty day returns empty.
- FilterByPlaceLinear: match on start, destination and a middle place, case-insensitive, no match.

`HistoryQueryServiceTests`:
- sort newest and oldest, day filter, place filter, both filters together, other users excluded.

API tests:
- 200 with data, 400 without `userId`, 400 with a bad date.

## Definition of done
`dotnet test` is green and history works in Swagger with all filters. Add a short
"Phase 4 demo" section to `README.md` (create 3 journeys, call history with `sort=newest`,
date and place filters). Paste the Swagger result.

## After Cursor finishes (run in terminal)
```
git add .
git commit -m "feat(history): merge sort and binary search"
git push origin feature/backend-history
```
Then open a Pull Request to `main` and tell Aimen the history endpoint is ready.
