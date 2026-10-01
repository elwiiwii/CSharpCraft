using FluentAssertions;
using RoomNet;
using RoomServer;
using Xunit;

namespace RoomServer.Tests;

public sealed class RoomRegistryTests
{
    private const int Capacity = 3;
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(30);
    private static readonly DateTimeOffset Start = new(2026, 9, 16, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Stale = Start + Ttl + TimeSpan.FromMilliseconds(1);
    private static RoomRegistry Registry() => new(Capacity, Ttl);

    private static RoomAdvertisement Room(
        string token = "abc123", string name = "custom room", int players = 1, int maxPlayers = 8)
        => new(token, name, players, maxPlayers, RequiresCode: true);

    // --------------------------------------------------------------------------
    #region Constructor argument validation
    // --------------------------------------------------------------------------

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_Throws_WhenCapacityIsNotPositive(int capacity)
    {
        var act = () => new RoomRegistry(capacity, Ttl);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("capacity");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    public void Constructor_Throws_WhenTimeToLiveIsNotPositive(int seconds)
    {
        var act = () => new RoomRegistry(Capacity, TimeSpan.FromSeconds(seconds));

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("timeToLive");
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Registration
    // --------------------------------------------------------------------------

    [Fact]
    public void TryRegister_PublishesTheRoom()
    {
        RoomRegistry sut = Registry();

        sut.TryRegister(Room(), Start).Should().BeTrue();

        sut.Count.Should().Be(1);
        sut.List(Start).Should().ContainSingle().Which.Should().Be(Room());
    }

    [Fact]
    public void TryRegister_ReplacesTheEntry_WhenTheSameTokenRegistersAgain()
    {
        RoomRegistry sut = Registry();
        sut.TryRegister(Room(players: 1), Start);

        sut.TryRegister(Room(players: 5), Start).Should().BeTrue();

        sut.Count.Should().Be(1);
        sut.List(Start).Should().ContainSingle().Which.PlayerCount.Should().Be(5);
    }

    [Fact]
    public void TryRegister_ReturnsFalse_ForAMalformedRoom()
    {
        RoomRegistry sut = Registry();

        // More players than the room can hold.
        sut.TryRegister(Room(players: 99, maxPlayers: 8), Start).Should().BeFalse();
        sut.Count.Should().Be(0);
    }

    [Fact]
    public void TryRegister_ReturnsFalse_WhenFullAndTheTokenIsNew()
    {
        RoomRegistry sut = Registry();
        for (int i = 0; i < Capacity; i++) sut.TryRegister(Room(token: $"room{i}"), Start).Should().BeTrue();

        sut.TryRegister(Room(token: "one-too-many"), Start).Should().BeFalse();
        sut.Count.Should().Be(Capacity);
    }

    [Fact]
    public void TryRegister_RefreshesAnExistingRoom_EvenWhenFull()
    {
        RoomRegistry sut = Registry();
        for (int i = 0; i < Capacity; i++) sut.TryRegister(Room(token: $"room{i}"), Start);

        sut.TryRegister(Room(token: "room0", players: 4), Start).Should().BeTrue();

        sut.List(Start).Should().Contain(room => room.Token == "room0" && room.PlayerCount == 4);
    }

    [Fact]
    public void TryRegister_Succeeds_WhenFullButAStaleRoomMadeRoom()
    {
        RoomRegistry sut = Registry();
        for (int i = 0; i < Capacity; i++) sut.TryRegister(Room(token: $"room{i}"), Start);

        // Older than the time to live, so the registry should recycle a slot rather than refuse.
        sut.TryRegister(Room(token: "newcomer"), Stale).Should().BeTrue();

        sut.Count.Should().Be(1);
        sut.List(Stale).Should().ContainSingle().Which.Token.Should().Be("newcomer");
    }

    [Fact]
    public void TryRegister_ExtendsTheLease_SoARefreshedRoomSurvivesTheSweep()
    {
        RoomRegistry sut = Registry();
        sut.TryRegister(Room(), Start);

        DateTimeOffset midway = Start + TimeSpan.FromSeconds(20);
        sut.TryRegister(Room(), midway).Should().BeTrue();

        sut.List(Stale).Should().ContainSingle();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Unregistration
    // --------------------------------------------------------------------------

    [Fact]
    public void TryUnregister_RemovesTheRoom()
    {
        RoomRegistry sut = Registry();
        sut.TryRegister(Room(), Start);

        sut.TryUnregister("abc123").Should().BeTrue();

        sut.Count.Should().Be(0);
    }

    [Fact]
    public void TryUnregister_ReturnsFalse_WhenTheRoomWasNeverPublished()
    {
        RoomRegistry sut = Registry();

        sut.TryUnregister("abc123").Should().BeFalse();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Listing
    // --------------------------------------------------------------------------

    [Fact]
    public void List_ReturnsNothing_WhenNoRoomsArePublished()
    {
        Registry().List(Start).Should().BeEmpty();
    }

    [Fact]
    public void List_PutsTheFullestRoomsFirst_ThenOrdersByName()
    {
        RoomRegistry sut = Registry();
        sut.TryRegister(Room(token: "quiet", name: "zebra", players: 1), Start);
        sut.TryRegister(Room(token: "busy-b", name: "beta", players: 3), Start);
        sut.TryRegister(Room(token: "busy-a", name: "alpha", players: 3), Start);

        sut.List(Start).Select(room => room.Token).Should().Equal("busy-a", "busy-b", "quiet");
    }

    [Fact]
    public void List_DropsRoomsThatWentStale()
    {
        RoomRegistry sut = Registry();
        sut.TryRegister(Room(), Start);

        sut.List(Stale).Should().BeEmpty();
        sut.Count.Should().Be(0);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Pruning
    // --------------------------------------------------------------------------

    [Fact]
    public void Prune_ReturnsZero_WhenEveryRoomIsFresh()
    {
        RoomRegistry sut = Registry();
        sut.TryRegister(Room(), Start);

        sut.Prune(Start).Should().Be(0);
        sut.Count.Should().Be(1);
    }

    [Fact]
    public void Prune_RemovesOnlyTheStaleRooms()
    {
        RoomRegistry sut = Registry();
        sut.TryRegister(Room(token: "old"), Start);
        sut.TryRegister(Room(token: "fresh"), Start + TimeSpan.FromSeconds(29));

        sut.Prune(Stale).Should().Be(1);
        sut.List(Stale).Should().ContainSingle().Which.Token.Should().Be("fresh");
    }

    // --------------------------------------------------------------------------
    #endregion
}
