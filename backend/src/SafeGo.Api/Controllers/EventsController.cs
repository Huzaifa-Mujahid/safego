using Microsoft.AspNetCore.Mvc;
using SafeGo.Api.Dtos;
using SafeGo.Api.Services;
using SafeGo.Core.Models;

namespace SafeGo.Api.Controllers;

/// <summary>
/// POST /api/journeys/{id}/events — accepts one journey event.
/// The controller validates the type, calls EventService and returns 202.
/// </summary>
[ApiController]
[Route("api/journeys/{journeyId}/events")]
public class EventsController : ControllerBase
{
    private readonly EventService _service;

    public EventsController(EventService service)
    {
        _service = service;
    }

    /// <summary>202 { accepted, priority } for a valid event; 400 bad type; 404 unknown journey.</summary>
    [HttpPost]
    public async Task<IActionResult> Submit(string journeyId, [FromBody] SubmitEventRequest req)
    {
        if (!EventTypes.IsValid(req.EventType))
            return BadRequest(new { message = $"Unknown event type '{req.EventType}'." });

        // JourneyNotFoundException is turned into a 404 by the global error handler.
        var journeyEvent = await _service.SubmitAsync(
            journeyId, req.EventType, req.Place, req.Note, req.Latitude, req.Longitude);

        return Accepted(new
        {
            accepted = true,
            priority = (int)journeyEvent.Priority,
        });
    }
}
