using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SafeGo.Api.Persistence;

namespace SafeGo.Tests;

/// <summary>
/// API tests for POST /api/journeys/{id}/events.
/// Supabase is replaced with the in-memory repository.
/// </summary>
public class EventsApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public EventsApiTests(WebApplicationFactory<Program> factory)
    {
        var configured = factory.WithWebHostBuilder(builder =>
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

        _client = configured.CreateClient();
    }

    private async Task<string> CreateJourneyAsync()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/journeys",
            new { userId = "U-1", start = "Home", destination = "Uni" });
        response.EnsureSuccessStatusCode();

        var journey = await response.Content.ReadFromJsonAsync<JourneyDto>();
        return journey!.Id;
    }

    [Fact]
    public async Task PostEvents_Returns202WithPriority()
    {
        string journeyId = await CreateJourneyAsync();

        var normal = await _client.PostAsJsonAsync(
            $"/api/journeys/{journeyId}/events",
            new { eventType = "LOCATION_UPDATE", place = "B" });
        var sos = await _client.PostAsJsonAsync(
            $"/api/journeys/{journeyId}/events",
            new { eventType = "SOS", place = "D", note = "help" });

        Assert.Equal(HttpStatusCode.Accepted, normal.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, sos.StatusCode);

        var payload = await sos.Content.ReadFromJsonAsync<AcceptedDto>();
        Assert.NotNull(payload);
        Assert.True(payload.Accepted);
        Assert.Equal(1, payload.Priority);
    }

    [Fact]
    public async Task PostEvent_BadType_Returns400()
    {
        string journeyId = await CreateJourneyAsync();

        var response = await _client.PostAsJsonAsync(
            $"/api/journeys/{journeyId}/events",
            new { eventType = "TELEPORT" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostEvent_UnknownJourney_Returns404()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/journeys/J-999/events",
            new { eventType = "STARTED" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostEvent_MissingType_Returns400()
    {
        string journeyId = await CreateJourneyAsync();

        var response = await _client.PostAsJsonAsync(
            $"/api/journeys/{journeyId}/events",
            new { place = "B" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private sealed class JourneyDto
    {
        public string Id { get; set; } = string.Empty;
    }

    private sealed class AcceptedDto
    {
        public bool Accepted { get; set; }
        public int Priority { get; set; }
    }
}
