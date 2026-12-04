using Microsoft.AspNetCore.Mvc;
using SafeGo.Api.Dtos;
using SafeGo.Api.Services;
using SafeGo.Core.Models;

namespace SafeGo.Api.Controllers;

/// <summary>
/// Handles journey CRUD operations.
/// Controllers contain NO logic — they only call JourneyService.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class JourneysController : ControllerBase
{
    private readonly JourneyService _service;

    public JourneysController(JourneyService service)
    {
        _service = service;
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
