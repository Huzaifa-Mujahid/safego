using SafeGo.Core.Models;
using SafeGo.Core.Storage;

namespace SafeGo.Tests;

public class JourneyStoreTests
{
    private static Journey MakeJourney(string id) => new Journey
    {
        Id          = id,
        UserId      = "U-1",
        Start       = "Home",
        Destination = "Uni",
        Route       = new List<string> { "Home", "Uni" },
        EtaMinutes  = 11,
        Status      = "ACTIVE",
    };

    [Fact]
    public void Add_Then_Get_ReturnsJourney()
    {
        var store = new JourneyStore();
        var j = MakeJourney("J-101");
        store.Add(j);

        var found = store.Get("J-101");
        Assert.NotNull(found);
        Assert.Equal("J-101", found.Id);
    }

    [Fact]
    public void Get_MissingId_ReturnsNull()
    {
        var store = new JourneyStore();
        Assert.Null(store.Get("J-999"));
    }

    [Fact]
    public void Add_DuplicateId_ThrowsInvalidOperationException()
    {
        var store = new JourneyStore();
        store.Add(MakeJourney("J-101"));
        Assert.Throws<InvalidOperationException>(() => store.Add(MakeJourney("J-101")));
    }

    [Fact]
    public void Exists_KnownId_ReturnsTrue()
    {
        var store = new JourneyStore();
        store.Add(MakeJourney("J-101"));
        Assert.True(store.Exists("J-101"));
    }

    [Fact]
    public void Exists_UnknownId_ReturnsFalse()
    {
        var store = new JourneyStore();
        Assert.False(store.Exists("J-999"));
    }

    [Fact]
    public void All_ReturnsAllAddedJourneys()
    {
        var store = new JourneyStore();
        store.Add(MakeJourney("J-101"));
        store.Add(MakeJourney("J-102"));

        var all = store.All();
        Assert.Equal(2, all.Count);
    }
}
