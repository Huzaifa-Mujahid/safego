using SafeGo.Api.Data;
using SafeGo.Api.Persistence;
using SafeGo.Api.Services;
using SafeGo.Core.Graph;
using SafeGo.Core.Routing;
using SafeGo.Core.Storage;

namespace SafeGo.Tests;

public class JourneyServiceTests
{
    // helper — creates a ready-to-use JourneyService with in-memory repo
    private static (JourneyService Service, InMemoryJourneyRepository Repo) BuildService()
    {
        var graph  = SampleGraph.Build();
        var finder = new RouteFinder(graph);
        var store  = new JourneyStore();
        var repo   = new InMemoryJourneyRepository();
        var svc    = new JourneyService(graph, finder, store, repo);
        return (svc, repo);
    }

    [Fact]
    public async Task StartJourney_HomeToUni_CorrectRouteEtaStatus()
    {
        var (svc, _) = BuildService();
        await svc.InitializeAsync();

        var journey = await svc.StartJourneyAsync("U-1", "Home", "Uni");

        Assert.Equal("ACTIVE", journey.Status);
        Assert.Equal(11, journey.EtaMinutes);
        Assert.Equal(new List<string> { "Home", "B", "D", "Uni" }, journey.Route);
    }

    [Fact]
    public async Task StartJourney_IdsIncrease()
    {
        var (svc, _) = BuildService();
        await svc.InitializeAsync();

        var j1 = await svc.StartJourneyAsync("U-1", "Home", "Uni");
        var j2 = await svc.StartJourneyAsync("U-1", "Home", "Uni");

        Assert.Equal("J-101", j1.Id);
        Assert.Equal("J-102", j2.Id);
    }

    [Fact]
    public async Task StartJourney_Unreachable_ThrowsNoRouteFoundException()
    {
        var (svc, _) = BuildService();
        await svc.InitializeAsync();

        await Assert.ThrowsAsync<NoRouteFoundException>(
            () => svc.StartJourneyAsync("U-1", "Home", "Island"));
    }

    [Fact]
    public async Task StartJourney_UnknownStart_ThrowsNoRouteFoundException()
    {
        var (svc, _) = BuildService();
        await svc.InitializeAsync();

        await Assert.ThrowsAsync<NoRouteFoundException>(
            () => svc.StartJourneyAsync("U-1", "Mars", "Uni"));
    }

    [Fact]
    public async Task GetJourney_AfterCreate_ReturnsJourney()
    {
        var (svc, _) = BuildService();
        await svc.InitializeAsync();

        var created = await svc.StartJourneyAsync("U-1", "Home", "Uni");
        var fetched = await svc.GetJourneyAsync(created.Id);

        Assert.NotNull(fetched);
        Assert.Equal(created.Id, fetched.Id);
    }

    [Fact]
    public async Task GetJourney_MissingFromStore_FoundInRepo_CachesIt()
    {
        // put a journey directly in the repo but NOT in the store
        var graph  = SampleGraph.Build();
        var finder = new RouteFinder(graph);
        var store  = new JourneyStore();
        var repo   = new InMemoryJourneyRepository();

        // save directly to repo — bypassing the store
        var j = new SafeGo.Core.Models.Journey
        {
            Id          = "J-999",
            UserId      = "U-1",
            Start       = "Home",
            Destination = "Uni",
            Route       = new List<string> { "Home", "Uni" },
            EtaMinutes  = 11,
            Status      = "ACTIVE",
        };
        await repo.SaveAsync(j);

        var svc = new JourneyService(graph, finder, store, repo);
        await svc.InitializeAsync(); // this would load it into the store

        // after InitializeAsync, J-999 should be in the store
        var found = await svc.GetJourneyAsync("J-999");
        Assert.NotNull(found);
        Assert.Equal("J-999", found.Id);
        // confirm it is now cached in the store
        Assert.True(store.Exists("J-999"));
    }
}
