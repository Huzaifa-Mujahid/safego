using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SafeGo.Api.Persistence;
using SafeGo.Api.Services;

namespace SafeGo.Tests;

/// <summary>
/// API tests for POST /api/journeys/{id}/events + GET /api/journeys/{id}/timeline.
/// The background worker is removed so the test controls when events are processed.
/// </summary>
public class TimelineApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public TimelineApiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Latency:Enabled", "false");

            builder.ConfigureServices(services =>
            {
                var repo = services.SingleOrDefault(d => d.ServiceType == typeof(IJourneyRepository));
                if (repo is not null)
                    services.Remove(repo);
                services.AddSingleton<IJourneyRepository, InMemoryJourneyRepository>();

                // No automatic polling: the test calls ProcessAllPendingAsync itself.
                foreach (var hosted in services
                             .Where(d => d.ServiceType == typeof(IHostedService))
                             .ToList())
                {
                    services.Remove(hosted);
                }
            });
        });

        _client = _factory.CreateClient();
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

    private async Task PostEventAsync(string journeyId, string eventType, string? place = null)
    {
        var response = await _client.PostAsJsonAsync(
            $"/api/journeys/{journeyId}/events",
            new { eventType, place });
        response.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Timeline_ReturnsEventsInProcessingOrder()
    {
        string journeyId = await CreateJourneyAsync();
        await PostEventAsync(journeyId, "LOCATION_UPDATE", "B");
        await PostEventAsync(journeyId, "SOS", "D");

        // Process everything that was queued (SOS jumps the queue).
        var worker = _factory.Services.GetRequiredService<EventProcessingWorker>();
        await worker.ProcessAllPendingAsync();

        var response = await _client.GetAsync($"/api/journeys/{journeyId}/timeline");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var timeline = await response.Content.ReadFromJsonAsync<List<TimelineDto>>();
        Assert.NotNull(timeline);
        Assert.Equal(2, timeline.Count);
        Assert.Equal("SOS", timeline[0].EventType);
        Assert.Equal(1, timeline[0].Priority);
        Assert.Equal("D", timeline[0].Place);
        Assert.Equal("LOCATION_UPDATE", timeline[1].EventType);
        Assert.Equal(3, timeline[1].Priority);
    }

    [Fact]
    public async Task Timeline_UnknownJourney_Returns404()
    {
        var response = await _client.GetAsync("/api/journeys/J-999/timeline");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Timeline_EmptyJourney_ReturnsEmptyArray()
    {
        string journeyId = await CreateJourneyAsync();

        var response = await _client.GetAsync($"/api/journeys/{journeyId}/timeline");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var timeline = await response.Content.ReadFromJsonAsync<List<TimelineDto>>();
        Assert.NotNull(timeline);
        Assert.Empty(timeline);
    }

    private sealed class JourneyDto
    {
        public string Id { get; set; } = string.Empty;
    }

    private sealed class TimelineDto
    {
        public string EventType { get; set; } = string.Empty;
        public int Priority { get; set; }
        public string? Place { get; set; }
        public string? Note { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
