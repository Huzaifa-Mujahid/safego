using Microsoft.AspNetCore.Mvc;
using SafeGo.Api.Services;

namespace SafeGo.Api.Controllers;

/// <summary>GET /api/places — returns the list of navigable places.</summary>
[ApiController]
[Route("api/[controller]")]
public class PlacesController : ControllerBase
{
    private readonly JourneyService _service;

    public PlacesController(JourneyService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult Get() => Ok(_service.GetPlaces());
}
