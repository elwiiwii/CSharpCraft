using System.Diagnostics;
using CSharpCraft.Network;
using FluentAssertions;
using RoomNet;
using RoomServer;
using Xunit;

namespace CSharpCraft.Tests.Network;

/// <summary>
/// The whole point of the room server, exercised end to end: a host publishes a room, another game
/// finds it through the directory, and the two are introduced and connected without either of them
/// knowing the other's address.
/// </summary>
/// <remarks>
/// Everything here is real - two room transports, two directory connections and one server, all on
/// loopback sockets. The pieces are tested separately elsewhere; what only this can catch is the two
/// halves disagreeing, which is exactly how the feature fails for a player.
/// </remarks>
public sealed class ListedRoomJoinTests : IDisposable
{
    /// <summary>
    /// Generous, because the join path is allowed to take up to its own timeout before it gives up.
    /// </summary>
    private const int TimeoutMs = 10000;

    private readonly List<IDisposable> _owned = [];

    public void Dispose()
    {
        foreach (IDisposable owned in _owned) owned.Dispose();
    }

    // --------------------------------------------------------------------------
    #region Helpers
    // --------------------------------------------------------------------------

    private RoomServerHost StartServer()
    {
        RoomServerHost server = new(new RoomServerOptions(Port: 0));
        _owned.Add(server);

        server.Start(0).Should().BeTrue("the server should bind an ephemeral loopback port");
        return server;
    }

    private RoomNetworkManager NewGame(int directoryPort)
    {
        RoomNetworkManager game = new(new RoomNetworkSettings(
            DirectoryHost: "127.0.0.1", DirectoryPort: directoryPort));
        _owned.Add(game);
        return game;
    }

    /// <summary>Pumps the server and every game until the condition holds or the timeout elapses.</summary>
    private static bool PumpUntil(
        Func<bool> condition, RoomServerHost server, params RoomNetworkManager[] games)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        while (!condition())
        {
            if (stopwatch.ElapsedMilliseconds >= TimeoutMs) return false;

            server.Poll();
            foreach (RoomNetworkManager game in games) game.PollEvents();
            Thread.Sleep(5);
        }

        return true;
    }

    // --------------------------------------------------------------------------
    #endregion
    #region Joining a listed room
    // --------------------------------------------------------------------------

    [Fact]
    public void APlayerCanJoinARoomFoundInTheDirectory()
    {
        RoomServerHost server = StartServer();
        RoomNetworkManager host = NewGame(server.Port);
        RoomNetworkManager player = NewGame(server.Port);

        host.StartHost(port: 0).Should().BeTrue();

        // Hosting has to do two things: appear in the directory, and claim the token in the punch
        // table so that anyone who asks for the code is introduced to this peer.
        PumpUntil(() => server.Registry.Count == 1, server, host)
            .Should().BeTrue("hosting has to put the room in the directory");
        PumpUntil(() => server.Punch.HostCount == 1, server, host)
            .Should().BeTrue("the host has to claim the room code as reachable");

        // This is what the browser does when a player clicks a row.
        player.Directory.RequestListings();
        PumpUntil(() => player.Directory.Listings.Count == 1, server, host, player).Should().BeTrue();

        RoomAdvertisement listed = player.Directory.Listings[0];
        listed.Name.Should().Be(host.RoomName);
        player.JoinRoomByCode(listed.Token).Should().BeTrue();

        PumpUntil(() => player.Status == RoomNetworkStatus.Joined, server, host, player)
            .Should().BeTrue("the directory should introduce the two peers without either knowing the other");

        host.Players.Should().HaveCount(2);
        player.Players.Should().HaveCount(2);
        player.RoomName.Should().Be(host.RoomName);
        player.IsHost.Should().BeFalse();
        host.IsHost.Should().BeTrue();
    }

    [Fact]
    public void APlayerCannotJoinARoomThatHasLeftTheDirectory()
    {
        RoomServerHost server = StartServer();
        RoomNetworkManager host = NewGame(server.Port);
        RoomNetworkManager player = NewGame(server.Port);

        host.StartHost(port: 0).Should().BeTrue();
        string code = host.RoomCode!;
        PumpUntil(() => server.Registry.Count == 1, server, host).Should().BeTrue();

        host.Leave();
        PumpUntil(() => server.Registry.Count == 0, server, host)
            .Should().BeTrue("leaving has to withdraw the listing immediately");

        player.JoinRoomByCode(code).Should().BeTrue();

        PumpUntil(() => player.Status == RoomNetworkStatus.Failed, server, player)
            .Should().BeTrue("a room nobody is hosting must not leave the player waiting forever");
    }

    // --------------------------------------------------------------------------
    #endregion
}
