using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SafeGo.Api.Persistence;

namespace SafeGo.Tests;

/// <summary>
/// API-level tests using WebApplicationFactory.
/// IJourneyRepository is overridden with InMemoryJourneyRepository — no real Supabase.
/// </summary>
public class ApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ApiTests(WebApplicationFactory<Program> factory)
    {
        // override the real Supabase repo with the in-memory fake
        _factory = factory.WithWebHostBuilder(builder =>
        {
            // This test does not test latency logging, so keep the repo log clean.
            builder.UseSetting("Latency:Enabled", "false");

            builder.ConfigureServices(services =>
            {
                // remove the registered SupabaseJourneyRepository
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(IJourneyRepository));
                if (descriptor is not null)
                    services.Remove(descriptor);

                // register the in-memory fake
                services.AddSingleton<IJourneyRepository, InMemoryJourneyRepository>();
            });
        });
    }

    [Fact]
    public async Task PostJourney_ThenGet_Works()
    {
        var client = _factory.CreateClient();

        // POST a journey
        var postBody = new { userId = "U-1", start = "Home", destination = "Uni" };
        var postResp = await client.PostAsJsonAsync("/api/journeys", postBody);

        Assert.Equal(HttpStatusCode.Created, postResp.StatusCode);

        var created = await postResp.Content.ReadFromJsonAsync<JourneyResponseDto>();
        Assert.NotNull(created);
        Assert.Equal("ACTIVE", created.Status);
        Assert.Equal(11, created.EtaMinutes);

        // GET the same journey
        var getResp = await client.GetAsync($"/api/journeys/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);

        var fetched = await getResp.Content.ReadFromJsonAsync<JourneyResponseDto>();
        Assert.NotNull(fetched);
        Assert.Equal(created.Id, fetched.Id);
    }

    [Fact]
    public async Task PostJourney_EmptyFields_Returns400()
    {
        var client = _factory.CreateClient();

        // send request with empty userId
        var postBody = new { userId = "", start = "Home", destination = "Uni" };
        var resp = await client.PostAsJsonAsync("/api/journeys", postBody);

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task PostJourney_HomeToIsland_Returns404()
    {
        var client = _factory.CreateClient();

        var postBody = new { userId = "U-1", start = "Home", destination = "Island" };
        var resp = await client.PostAsJsonAsync("/api/journeys", postBody);

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    // local DTO for deserialising responses — mirrors the contract
    private class JourneyResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public int EtaMinutes { get; set; }
        public List<string> Route { get; set; } = new();
    }

    private async Task<string> CreateJourneyForAsync(string userId)
    {
        var response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/journeys",
            new { userId, start = "Home", destination = "Uni" });
        response.EnsureSuccessStatusCode();

        var journey = await response.Content.ReadFromJsonAsync<JourneyResponseDto>();
        return journey!.Id;
    }

    [Fact]
    public async Task GetHistory_ReturnsUserJourneys_NewestFirst()
    {
        string userId = "U-history-1";
        string first = await CreateJourneyForAsync(userId);
        string second = await CreateJourneyForAsync(userId);

        var response = await _factory.CreateClient()
            .GetAsync($"/api/journeys?userId={userId}&sort=newest");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var history = await response.Content.ReadFromJsonAsync<List<JourneyResponseDto>>();
        Assert.NotNull(history);
        Assert.Equal(2, history.Count);
        Assert.Equal(second, history[0].Id);
        Assert.Equal(first, history[1].Id);
    }

    [Fact]
    public async Task GetHistory_WithoutUserId_Returns400()
    {
        var response = await _factory.CreateClient().GetAsync("/api/journeys");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetHistory_BadDate_Returns400()
    {
        var response = await _factory.CreateClient()
            .GetAsync("/api/journeys?userId=U-1&date=not-a-date");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetHistory_BadSort_Returns400()
    {
        var response = await _factory.CreateClient()
            .GetAsync("/api/journeys?userId=U-1&sort=sideways");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetHistory_DateAndPlaceFilters_Work()
    {
        string userId = "U-history-2";
        string journeyId = await CreateJourneyForAsync(userId);
        string today = DateTime.UtcNow.ToString("yyyy-MM-dd");

        var byDate = await _factory.CreateClient()
            .GetAsync($"/api/journeys?userId={userId}&date={today}&place=Uni");
        var byWrongPlace = await _factory.CreateClient()
            .GetAsync($"/api/journeys?userId={userId}&place=Island");

        Assert.Equal(HttpStatusCode.OK, byDate.StatusCode);
        var matches = await byDate.Content.ReadFromJsonAsync<List<JourneyResponseDto>>();
        Assert.NotNull(matches);
        Assert.Contains(matches, j => j.Id == journeyId);

        var none = await byWrongPlace.Content.ReadFromJsonAsync<List<JourneyResponseDto>>();
        Assert.NotNull(none);
        Assert.Empty(none);
    }
}
