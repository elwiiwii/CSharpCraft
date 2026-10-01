using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using CSharpCraft.Network;
using FluentAssertions;
using RoomNet;
using RoomServer;
using Xunit;

namespace CSharpCraft.Tests.Network;

/// <summary>
/// End-to-end checks for the game's side of the room directory: a real <see cref="RoomDirectoryClient"/>
/// talking to a real <see cref="RoomServerHost"/> over loopback.
/// </summary>
/// <remarks>
/// What only a test like this can prove is that the two ends agree in practice - that a room the game
/// publishes is a room another game can see, and that withdrawing really unlists it. Fake-driven tests
/// cover the surrounding behaviour; this covers the wire.
/// </remarks>
public sealed class RoomDirectoryClientTests : IDisposable
{
    private const int TimeoutMs = 5000;

    private readonly List<IDisposable> _owned = [];

    public void Dispose()
    {
        foreach (IDisposable owned in _owned) owned.Dispose();
    }

    // --------------------------------------------------------------------------
    #region Helpers
    // --------------------------------------------------------------------------

    private RoomServerHost StartServer(int roomCapacity = RoomServerOptions.DefaultRoomCapacity)
    {
        RoomServerHost server = new(new RoomServerOptions(Port: 0, RoomCapacity: roomCapacity));
        _owned.Add(server);

        server.Start(0).Should().BeTrue("the server should bind an ephemeral loopback port");
        return server;
    }

    private RoomDirectoryClient NewClient(RoomServerHost server)
    {
        RoomDirectoryClient client = new("127.0.0.1", server.Port);
        _owned.Add(client);
        return client;
    }

    private static RoomAdvertisement Room(
        string token = "abc123", string name = "friday race", int players = 1, int maxPlayers = 8)
        => new(token, name, players, maxPlayers, RequiresCode: true);

    /// <summary>Pumps the server and every client until the condition holds or the timeout elapses.</summary>
    private static bool PumpUntil(
        Func<bool> condition, RoomServerHost server, params RoomDirectoryClient[] clients)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        while (!condition())
        {
            if (stopwatch.ElapsedMilliseconds >= TimeoutMs) return false;

            server.Poll();
            foreach (RoomDirectoryClient client in clients) client.Poll();
            Thread.Sleep(5);
        }

        return true;
    }

    /// <summary>A loopback port that nothing is listening on, for the unreachable-server cases.</summary>
    private static int ClosedPort()
    {
        using UdpClient probe = new(new IPEndPoint(IPAddress.Loopback, 0));
        return ((IPEndPoint)probe.Client.LocalEndPoint!).Port;
    }

    // --------------------------------------------------------------------------
    #endregion
    #region Publishing
    // --------------------------------------------------------------------------

    [Fact]
    public void Publish_AddsTheRoomToTheDirectory()
    {
        RoomServerHost server = StartServer();
        RoomDirectoryClient host = NewClient(server);

        host.Publish(Room());

        PumpUntil(() => server.Registry.Count == 1, server, host).Should().BeTrue();
    }

    [Fact]
    public void Publish_IsRefused_WhenTheDirectoryIsFull()
    {
        RoomServerHost server = StartServer(roomCapacity: 1);
        RoomDirectoryClient first = NewClient(server);
        RoomDirectoryClient second = NewClient(server);

        first.Publish(Room(token: "aaaaaa"));
        PumpUntil(() => server.Registry.Count == 1, server, first).Should().BeTrue();

        second.Publish(Room(token: "bbbbbb"));

        PumpUntil(() => second.PublishRejected, server, first, second)
            .Should().BeTrue("the host must be told its room was refused rather than assume it is listed");
        server.Registry.Count.Should().Be(1);
    }

    [Fact]
    public void Withdraw_RemovesTheRoomFromTheDirectory()
    {
        RoomServerHost server = StartServer();
        RoomDirectoryClient host = NewClient(server);

        host.Publish(Room());
        PumpUntil(() => server.Registry.Count == 1, server, host).Should().BeTrue();

        host.Withdraw();

        PumpUntil(() => server.Registry.Count == 0, server, host)
            .Should().BeTrue("dropping the connection is what withdraws the room");
    }

    // --------------------------------------------------------------------------
    #endregion
    #region Listing
    // --------------------------------------------------------------------------

    [Fact]
    public void RequestListings_ReturnsTheRoomsOtherGamesHavePublished()
    {
        RoomServerHost server = StartServer();
        RoomDirectoryClient host = NewClient(server);
        RoomDirectoryClient browser = NewClient(server);

        host.Publish(Room(token: "abc123", name: "friday race", players: 3, maxPlayers: 8));
        PumpUntil(() => server.Registry.Count == 1, server, host).Should().BeTrue();

        browser.RequestListings();

        PumpUntil(() => browser.Listings.Count == 1, server, host, browser).Should().BeTrue();
        browser.Status.Should().Be(RoomDirectoryStatus.Connected);

        RoomAdvertisement listed = browser.Listings[0];
        listed.Token.Should().Be("abc123");
        listed.Name.Should().Be("friday race");
        listed.PlayerCount.Should().Be(3);
        listed.MaxPlayers.Should().Be(8);
        listed.RequiresCode.Should().BeTrue();
    }

    [Fact]
    public void RequestListings_StopsReturningARoomOnceItIsWithdrawn()
    {
        RoomServerHost server = StartServer();
        RoomDirectoryClient host = NewClient(server);
        RoomDirectoryClient browser = NewClient(server);

        host.Publish(Room());
        PumpUntil(() => server.Registry.Count == 1, server, host).Should().BeTrue();
        browser.RequestListings();
        PumpUntil(() => browser.Listings.Count == 1, server, host, browser).Should().BeTrue();

        host.Withdraw();
        PumpUntil(() => server.Registry.Count == 0, server, host).Should().BeTrue();
        browser.RequestListings();

        PumpUntil(() => browser.Listings.Count == 0, server, host, browser).Should().BeTrue();
    }

    // --------------------------------------------------------------------------
    #endregion
    #region Unusable servers
    // --------------------------------------------------------------------------

    [Fact]
    public void Status_IsNotConfigured_WhenThereIsNoServerAddress()
    {
        using RoomDirectoryClient client = new(host: null, port: 0);

        client.Status.Should().Be(RoomDirectoryStatus.NotConfigured);

        // Not configured means quietly useless, not broken: asking must not throw or open a socket.
        var act = () =>
        {
            client.RequestListings();
            client.Publish(Room());
            client.Withdraw();
            client.Poll();
        };

        act.Should().NotThrow();
        client.Listings.Should().BeEmpty();
    }

    [Fact]
    public void Status_BecomesFailed_WhenNothingAnswers()
    {
        using RoomDirectoryClient client = new("127.0.0.1", ClosedPort());

        client.RequestListings();

        // The link is attempted on the next poll, so wait out both the idle lead-in and the attempt.
        Stopwatch stopwatch = Stopwatch.StartNew();
        while (client.Status is RoomDirectoryStatus.Idle or RoomDirectoryStatus.Connecting
            && stopwatch.ElapsedMilliseconds < TimeoutMs)
        {
            client.Poll();
            Thread.Sleep(5);
        }

        client.Status.Should().Be(RoomDirectoryStatus.Failed);
    }

    // --------------------------------------------------------------------------
    #endregion
}
