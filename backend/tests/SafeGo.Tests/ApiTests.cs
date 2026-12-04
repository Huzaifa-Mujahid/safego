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
}
