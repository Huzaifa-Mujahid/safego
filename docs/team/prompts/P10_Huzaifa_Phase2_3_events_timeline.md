# P10 - Huzaifa - Backend Phase 2 + 3: event queue, priority queue and timeline

You are the lead developer on **SafeGo** (4-person university project). This prompt implements the
event pipeline and the linked-list timeline.

> This prompt has **two parts**. Do Part A fully (test + commit), then Part B fully (test + commit).
> Do not paste both into Cursor at the same time.

## Context you must read first
- `ARCHITECTURE.md` fully. It is the single source of truth, including the API contract (6.6).
- Phase 1 is finished and its tests pass. Never break it.
- Current stubs: `backend/src/SafeGo.Core/Events/EventProcessor.cs` and
  `backend/src/SafeGo.Api/Controllers/EventsController.cs` (both 501 / empty).
- There is no `JourneyEvent` model yet and `IJourneyRepository` only handles journeys.

## Rules
- Hand-written DSA only. Allowed in Core: `Dictionary`, `List`, `Queue`, `PriorityQueue`.
  Forbidden: `LinkedList<T>`, `List.Sort`, `Array.Sort`, LINQ `OrderBy` for the history sort.
- No new NuGet packages. No secrets in code. Short comments in simple English.
- XML doc comments with time complexity on public Core methods.
- Controllers contain no logic: parse, call one service, return a status code.
- Work directly on `main`. Commit after Part A and after Part B.

## Files you will touch
- `backend/src/SafeGo.Core/Models/JourneyEvent.cs` (new), `EventPriority.cs` (new),
  `EventTypes.cs` (new)
- `backend/src/SafeGo.Core/Events/EventProcessor.cs`
- `backend/src/SafeGo.Core/History/EventHistory.cs`, `JourneyTimelines.cs` (new)
- `backend/src/SafeGo.Api/Controllers/EventsController.cs`, `JourneysController.cs` (add timeline)
- `backend/src/SafeGo.Api/Services/EventService.cs` (new), `EventProcessingWorker.cs` (new),
  `TimelineService.cs` (new), `JourneyNotFoundException.cs` (new)
- `backend/src/SafeGo.Api/Dtos/SubmitEventRequest.cs` (new), `TimelineEventDto.cs` (new)
- `backend/src/SafeGo.Api/Persistence/IJourneyRepository.cs`, `SupabaseJourneyRepository.cs`,
  `InMemoryJourneyRepository.cs` (add event methods)
- `backend/src/SafeGo.Api/Program.cs` (register services, start worker)
- `backend/tests/SafeGo.Tests/` new test files
- `README.md` (short Phase 2/3 demo section only)

---

# PART A - Phase 2: events (queue + priority queue)

## A1) Core models
- `EventTypes` constants: `STARTED`, `LOCATION_UPDATE`, `IM_SAFE`, `SAFETY_CHECK`, `DEVIATION`,
  `SOS`, `ARRIVED`.
- `EventPriority` enum: `Sos = 1`, `SafetyCheck = 2`, `Normal = 3`.
- `JourneyEvent`: `Id` (long), `JourneyId`, `EventType`, `Priority`, `Place` (string?),
  `Note` (string?), `CreatedAt` (DateTime UTC).
- A helper that maps an event type to its priority:
  SOS=1; SAFETY_CHECK and DEVIATION=2; everything else=3.
- Invalid event type -> `ArgumentException`.

## A2) EventProcessor (thread-safe, one lock)
- `Queue<JourneyEvent>` for normal events (FIFO).
- `PriorityQueue<(EventPriority priority, long arrival), JourneyEvent>` for urgent events.
- Arrival counter so equal priorities keep arrival order (PriorityQueue is not stable).
- `Submit(JourneyEvent e)`: urgent events go to the priority queue, normal events to the queue.
- `NextEvent()`: always empties the **priority queue first**, then the normal queue; returns null
  when both are empty.
- `Count` property. XML docs with complexity (Submit/NextEvent O(log n) urgent, O(1) normal).

## A3) Persistence
Extend `IJourneyRepository`:
- `Task SaveEventAsync(JourneyEvent e)`
- `Task<IReadOnlyList<JourneyEvent>> GetEventsAsync(string journeyId)`
- `Task UpdateStatusAsync(string journeyId, string status)`
Implement all three in `SupabaseJourneyRepository` (parameterized SQL, table `journey_events`,
`created_at` / `priority` / `place` / `note`) and in `InMemoryJourneyRepository` (for tests).
All SQL stays in Persistence.

## A4) Services and worker
- `EventService.SubmitAsync(journeyId, eventType, place, note)`:
  journey must exist (`JourneyStore`) else `JourneyNotFoundException`;
  create `JourneyEvent`, `EventProcessor.Submit`, return the event.
- `EventProcessingWorker` (`BackgroundService`, loop every ~200 ms):
  `NextEvent()` -> append to the journey timeline (Part B), save event, update journey status
  (`SOS` -> "SOS", `ARRIVED` -> "COMPLETED").
  Keep a `ProcessAllPendingAsync()` public method so tests can process synchronously.
- `EventsController`: `POST /api/journeys/{id}/events` body `{ eventType, place?, note? }` ->
  `202 { accepted: true, priority }`; `400 { message }` for a bad type; `404 { message }` for an
  unknown journey.
- `Program.cs`: register `EventProcessor`, `EventService`, `EventProcessingWorker` (hosted service).
  On startup, load existing events from the repository into the processor? No - only the timeline
  (Part B). Do not re-queue old events.

## A5) Tests
- EventProcessor: normal events come out FIFO; SOS jumps before earlier normal events;
  two SOS keep arrival order; `NextEvent` returns null when empty; 100 parallel submits keep
  the count.
- EventService: unknown journey throws `JourneyNotFoundException`; priority is mapped correctly.
- API: POST 2 events -> 202; bad eventType -> 400; unknown journey -> 404.
- Worker: with the in-memory repo, process pending events and assert rows saved + status updates.

## Part A done when
`dotnet test` is green and Swagger shows a `202` for `POST /api/journeys/{id}/events`.
Commit:
```
git pull --rebase origin main
git add .
git commit -m "feat(events): queue and priority queue processing"
git push origin main
```

---

# PART B - Phase 3: linked-list timeline

## B1) EventHistory.cs (hand-written singly linked list, NOT LinkedList<T>)
- `private/internal class Node { JourneyEvent Event; Node? Next; }`
- head and tail pointers, `Count`.
- `Append(JourneyEvent e)`: O(1) using the tail pointer.
- implements `IEnumerable<JourneyEvent>` (yield from head to tail).
- `ToList() -> List<JourneyEvent>`, `IsEmpty`, `First` / `Last` (`JourneyEvent?`).
- XML docs with complexity (Append O(1), enumeration O(n)).

## B2) JourneyTimelines.cs
- `Dictionary<string, EventHistory>`: journeyId -> timeline.
- `GetOrCreate(journeyId)`, `TryGet(journeyId, out EventHistory?)`, thread-safe with one lock.
- `Append(journeyId, JourneyEvent)`.
- Register as a singleton.

## B3) Wire it in
- `EventProcessingWorker`: after saving an event, also `JourneyTimelines.Append(journeyId, event)`.
- Startup: after loading journeys, load their events with `GetEventsAsync` and append them to the
  timelines IN ORDER.
- `TimelineService.GetTimelineAsync(journeyId)`:
  journey must exist (`JourneyStore`) else `JourneyNotFoundException`.
  Use the in-memory linked list; if the journey has no timeline in memory, load from the repository.
- `Dtos/TimelineEventDto.cs`: `{ eventType, priority, place, note, timestamp }`.
- `GET /api/journeys/{id}/timeline` in `JourneysController`:
  `200` array in time order, `404 { message: "Journey not found" }`.

## B4) Tests
- `EventHistoryTests`: empty list; append 1; append 5 keeps order; Count; First and Last;
  enumeration twice gives the same result; 10000 appends stay in order.
- `JourneyTimelinesTests`: separate journeys have separate timelines; 100 parallel appends are kept.
- `TimelineServiceTests`: processed events appear in PROCESSING order (3 normal + 1 SOS -> SOS
  first); unknown journey throws `JourneyNotFoundException`.
- API tests: POST 2 events, process them (worker disabled, call `ProcessAllPendingAsync`),
  `GET timeline` returns them in order; unknown journey -> 404.

## Part B done when
`dotnet test` is green and the Swagger timeline shows the SOS row before normal events processed
after it. Add a short "Phase 2/3 demo" section to `README.md` (create journey, send
LOCATION_UPDATE x2 then SOS, wait, open the timeline).

Commit:
```
git pull --rebase origin main
git add .
git commit -m "feat(timeline): linked list event history"
git push origin main
```
Then tell the lead that `main` is updated.
