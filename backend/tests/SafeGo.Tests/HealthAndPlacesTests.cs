using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SafeGo.Api.Persistence;

namespace SafeGo.Tests;

/// <summary>
/// API tests for the Phase 0 gap endpoints: GET /api/health and GET /api/places.
/// IJourneyRepository is overridden with InMemoryJourneyRepository — no real Supabase.
/// </summary>
public class HealthAndPlacesTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public HealthAndPlacesTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Latency:Enabled", "false");

            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(IJourneyRepository));
                if (descriptor is not null)
                    services.Remove(descriptor);

                services.AddSingleton<IJourneyRepository, InMemoryJourneyRepository>();
            });
        });
    }

    [Fact]
    public async Task GetHealth_ReturnsOkAndStatusOk()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<HealthDto>();
        Assert.NotNull(body);
        Assert.Equal("ok", body!.Status);
    }

    [Fact]
    public async Task GetPlaces_ReturnsPublicPlaces()
    {
        var client = _factory.CreateClient();

        var places = await client.GetFromJsonAsync<List<string>>("/api/places");

        Assert.NotNull(places);
        Assert.Equal(new[] { "Home", "A", "B", "C", "D", "Uni" }, places);
    }

    private class HealthDto
    {
        public string Status { get; set; } = string.Empty;
    }
}
