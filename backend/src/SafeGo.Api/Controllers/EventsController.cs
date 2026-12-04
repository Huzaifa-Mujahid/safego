using Microsoft.AspNetCore.Mvc;

namespace SafeGo.Api.Controllers;

// Phase 2 stub — EventsController will handle POST /api/journeys/{id}/events.
// Do NOT implement yet.
[ApiController]
[Route("api/journeys/{journeyId}/events")]
public class EventsController : ControllerBase
{
    [HttpPost]
    public IActionResult Submit(string journeyId)
        => StatusCode(501, new { message = "Events endpoint not implemented yet (Phase 2)." });
}
