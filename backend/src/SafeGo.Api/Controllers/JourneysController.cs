using Microsoft.AspNetCore.Mvc;
using SafeGo.Api.Dtos;
using SafeGo.Api.Services;
using SafeGo.Core.Models;

namespace SafeGo.Api.Controllers;

/// <summary>
/// Handles journey CRUD operations.
/// Controllers contain NO logic — they only call the services.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class JourneysController : ControllerBase
{
    private readonly JourneyService _service;
    private readonly TimelineService _timeline;
    private readonly HistoryQueryService _history;

    public JourneysController(
        JourneyService service,
        TimelineService timeline,
        HistoryQueryService history)
    {
        _service = service;
        _timeline = timeline;
        _history = history;
    }

    /// <summary>POST /api/journeys — create a new journey.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] StartJourneyRequest req)
    {
        // model validation (data annotations) already handled by [ApiController]
        // NoRouteFoundException is caught by the global error handler in Program.cs
        var journey = await _service.StartJourneyAsync(req.UserId, req.Start, req.Destination);
        return StatusCode(201, MapResponse(journey));
    }

    /// <summary>GET /api/journeys/{id} — fetch a single journey.</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var journey = await _service.GetJourneyAsync(id);
        if (journey is null)
            return NotFound(new { message = $"Journey '{id}' not found." });

        return Ok(MapResponse(journey));
    }

    /// <summary>GET /api/journeys/{id}/timeline — events in processing order.</summary>
    [HttpGet("{id}/timeline")]
    public async Task<IActionResult> GetTimeline(string id)
    {
        // JourneyNotFoundException is turned into a 404 by the global error handler.
        var events = await _timeline.GetTimelineAsync(id);
        return Ok(events.Select(TimelineEventDto.From));
    }

    /// <summary>
    /// GET /api/journeys?userId=&amp;sort=&amp;date=&amp;place= — the user's history.
    /// 400 (from the global handler) when userId, sort or date is invalid.
    /// </summary>
    [HttpGet]
    public IActionResult GetHistory(
        [FromQuery] string? userId,
        [FromQuery] string? sort,
        [FromQuery] string? date,
        [FromQuery] string? place)
    {
        var journeys = _history.Query(userId, sort, date, place);
        return Ok(journeys.Select(MapResponse));
    }

    // maps a Journey model to the API response shape
    private static JourneyResponse MapResponse(Journey j) => new()
    {
        Id          = j.Id,
        UserId      = j.UserId,
        Start       = j.Start,
        Destination = j.Destination,
        Route       = j.Route,
        EtaMinutes  = j.EtaMinutes,
        Status      = j.Status,
        CreatedAt   = j.CreatedAt,
    };
}
