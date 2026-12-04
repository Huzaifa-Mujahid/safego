using Microsoft.AspNetCore.Mvc;

namespace SafeGo.Api.Controllers;

/// <summary>GET /api/health — liveness probe.</summary>
[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "ok" });
}
