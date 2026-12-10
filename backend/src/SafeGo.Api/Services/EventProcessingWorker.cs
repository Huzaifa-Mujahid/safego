using SafeGo.Api.Persistence;
using SafeGo.Core.Events;
using SafeGo.Core.History;
using SafeGo.Core.Models;
using SafeGo.Core.Storage;

namespace SafeGo.Api.Services;

/// <summary>
/// Takes events out of the EventProcessor (urgent first), saves them and updates
/// the journey status. Runs in the background and polls every ~200 ms.
/// </summary>
public class EventProcessingWorker : BackgroundService
{
    private static readonly TimeSpan PollDelay = TimeSpan.FromMilliseconds(200);

    private readonly EventProcessor _processor;
    private readonly IJourneyRepository _repo;
    private readonly JourneyStore _store;
    private readonly JourneyTimelines _timelines;
    private readonly IAlertService _alerts;
    private readonly ILogger<EventProcessingWorker> _logger;

    public EventProcessingWorker(
        EventProcessor processor,
        IJourneyRepository repo,
        JourneyStore store,
        JourneyTimelines timelines,
        IAlertService alerts,
        ILogger<EventProcessingWorker> logger)
    {
        _processor = processor;
        _repo = repo;
        _store = store;
        _timelines = timelines;
        _alerts = alerts;
        _logger = logger;
    }

    /// <summary>Background loop: process what is pending, then wait a little.</summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessAllPendingAsync();
            }
            catch (Exception ex)
            {
                // One bad event must not stop the worker.
                _logger.LogError(ex, "Processing journey events failed.");
            }

            try
            {
                await Task.Delay(PollDelay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <summary>
    /// Processes every event that is waiting right now. Public so tests can run it
    /// synchronously without waiting for the timer.
    /// </summary>
    public async Task<int> ProcessAllPendingAsync()
    {
        int processed = 0;

        while (_processor.NextEvent() is { } journeyEvent)
        {
            await ProcessAsync(journeyEvent);
            processed++;
        }

        return processed;
    }

    private async Task ProcessAsync(JourneyEvent journeyEvent)
    {
        await _repo.SaveEventAsync(journeyEvent);

        // Phase 3: the event also joins the in-memory linked-list timeline.
        _timelines.Append(journeyEvent.JourneyId, journeyEvent);

        await UpdateStatusAsync(journeyEvent);

        // Phase 7: tell connected dashboards about the SOS.
        if (journeyEvent.EventType == EventTypes.Sos)
        {
            var journey = _store.Get(journeyEvent.JourneyId);

            await _alerts.NotifySosAsync(
                journeyEvent.JourneyId,
                journey?.UserId ?? string.Empty,
                journeyEvent.Place,
                journeyEvent.CreatedAt);
        }
    }

    /// <summary>SOS sets status "SOS"; ARRIVED sets "COMPLETED". Other events change nothing.</summary>
    private async Task UpdateStatusAsync(JourneyEvent journeyEvent)
    {
        string? status = journeyEvent.EventType switch
        {
            EventTypes.Sos => "SOS",
            EventTypes.Arrived => "COMPLETED",
            _ => null,
        };

        if (status is null)
            return;

        // Keep the in-memory copy in sync so GET /api/journeys/{id} shows the new status.
        var journey = _store.Get(journeyEvent.JourneyId);
        if (journey is not null)
            journey.Status = status;

        await _repo.UpdateStatusAsync(journeyEvent.JourneyId, status);
    }
}
