using System.Diagnostics;
using System.Net;
using CSharpCraft.Network;
using FluentAssertions;
using Xunit;

namespace CSharpCraft.Tests.Network;

/// <summary>
/// Integration tests for the room transport. Each manager owns a real UDP socket on an
/// ephemeral loopback port, and both sides are pumped until the expected state settles.
/// </summary>
public sealed class RoomNetworkManagerTests : IDisposable
{
    private const int TimeoutMs = 5000;
    private const int PumpIntervalMs = 5;

    private readonly List<RoomNetworkManager> _managers = [];

    public void Dispose()
    {
        foreach (RoomNetworkManager manager in _managers) manager.Dispose();
    }

    // --------------------------------------------------------------------------
    #region Helpers
    // --------------------------------------------------------------------------

    private RoomNetworkManager NewManager(RoomNetworkSettings? settings = null)
    {
        RoomNetworkManager manager = new(settings);
        _managers.Add(manager);
        return manager;
    }

    private static IPEndPoint Loopback(RoomNetworkManager host)
        => new(IPAddress.Loopback, host.LocalPort);

    /// <summary>Pumps every manager until the condition holds or the timeout elapses.</summary>
    private static bool PumpUntil(Func<bool> condition, params RoomNetworkManager[] managers)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        while (!condition())
        {
            if (stopwatch.ElapsedMilliseconds >= TimeoutMs) return false;

            foreach (RoomNetworkManager manager in managers) manager.PollEvents();
            Thread.Sleep(PumpIntervalMs);
        }

        return true;
    }

    private static bool IsReady(RoomNetworkManager manager, int playerNumber)
        => manager.Players.Any(slot => slot.Number == playerNumber && slot.IsReady);

    /// <summary>Starts a host on an ephemeral port and connects one client to it.</summary>
    private (RoomNetworkManager Host, RoomNetworkManager Client) ConnectPair()
    {
        RoomNetworkManager host = NewManager();
        RoomNetworkManager client = NewManager();

        host.StartHost(port: 0).Should().BeTrue();
        client.JoinRoomDirect(Loopback(host)).Should().BeTrue();

        PumpUntil(() => host.Players.Count == 2 && client.Status == RoomNetworkStatus.Joined, host, client)
            .Should().BeTrue($"the client should join within {TimeoutMs}ms");

        return (host, client);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region StartHost
    // --------------------------------------------------------------------------

    [Fact]
    public void StartHost_PublishesHostAsPlayerOne()
    {
        RoomNetworkManager host = NewManager();

        host.StartHost(port: 0).Should().BeTrue();

        host.Status.Should().Be(RoomNetworkStatus.Hosting);
        host.IsHost.Should().BeTrue();
        host.LocalPlayerNumber.Should().Be(1);
        host.RoomCode.Should().NotBeNullOrEmpty();
        host.Players.Should().ContainSingle();
        host.Players[0].Should().Be(new PlayerSlot(1, IsHost: true, IsReady: false));
    }

    [Fact]
    public void StartHost_NormalizesRoomCode()
    {
        RoomNetworkManager host = NewManager();

        host.StartHost("abcdef", port: 0).Should().BeTrue();

        host.RoomCode.Should().Be("ABCDEF");
    }

    [Fact]
    public void StartHost_Fails_ForMalformedRoomCode()
    {
        RoomNetworkManager host = NewManager();

        bool started = host.StartHost("nope", port: 0);

        started.Should().BeFalse();
        host.Status.Should().Be(RoomNetworkStatus.Failed);
        host.FailureReason.Should().NotBeNullOrEmpty();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region JoinRoomDirect
    // --------------------------------------------------------------------------

    [Fact]
    public void JoinRoomDirect_AssignsPlayerTwo_AndSharesRosterWithBothSides()
    {
        (RoomNetworkManager host, RoomNetworkManager client) = ConnectPair();

        client.LocalPlayerNumber.Should().Be(2);
        client.IsHost.Should().BeFalse();
        client.Status.Should().Be(RoomNetworkStatus.Joined);

        host.Players.Select(slot => slot.Number).Should().Equal(1, 2);
        client.Players.Should().Equal(host.Players);
    }

    [Fact]
    public void JoinRoomDirect_ReusesFreedNumber_AfterPlayerLeaves()
    {
        (RoomNetworkManager host, RoomNetworkManager first) = ConnectPair();

        first.Leave();
        PumpUntil(() => host.Players.Count == 1, host, first).Should().BeTrue();

        RoomNetworkManager second = NewManager();
        second.JoinRoomDirect(Loopback(host)).Should().BeTrue();

        PumpUntil(() => second.Status == RoomNetworkStatus.Joined, host, second)
            .Should().BeTrue($"the replacement client should join within {TimeoutMs}ms");

        second.LocalPlayerNumber.Should().Be(2);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region SetReady
    // --------------------------------------------------------------------------

    [Fact]
    public void SetReady_UpdatesBothSides_WhenClientReadiesUp()
    {
        (RoomNetworkManager host, RoomNetworkManager client) = ConnectPair();

        client.SetReady(true);

        PumpUntil(() => IsReady(host, 2) && IsReady(client, 2), host, client)
            .Should().BeTrue($"readiness should reach both sides within {TimeoutMs}ms");

        IsReady(host, 2).Should().BeTrue();
    }

    [Fact]
    public void SetReady_UpdatesBothSides_WhenHostReadiesUp()
    {
        (RoomNetworkManager host, RoomNetworkManager client) = ConnectPair();

        host.SetReady(true);

        PumpUntil(() => IsReady(host, 1) && IsReady(client, 1), host, client)
            .Should().BeTrue($"host readiness should reach the client within {TimeoutMs}ms");

        IsReady(client, 1).Should().BeTrue();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Disconnects
    // --------------------------------------------------------------------------

    [Fact]
    public void Leave_RemovesPlayer_FromHostRoster()
    {
        (RoomNetworkManager host, RoomNetworkManager client) = ConnectPair();

        client.Leave();

        PumpUntil(() => host.Players.Count == 1, host, client)
            .Should().BeTrue($"the host should drop the player within {TimeoutMs}ms");

        host.Players.Should().ContainSingle().Which.Number.Should().Be(1);
    }

    [Fact]
    public void HostLeave_MovesClientToClosed()
    {
        (RoomNetworkManager host, RoomNetworkManager client) = ConnectPair();

        host.Leave();

        PumpUntil(() => client.Status == RoomNetworkStatus.Closed, host, client)
            .Should().BeTrue($"the client should observe the room closing within {TimeoutMs}ms");
    }

    [Fact]
    public void Connection_IsRejected_WhenRoomIsFull()
    {
        var settings = new RoomNetworkSettings(MaxPlayers: 2);
        RoomNetworkManager host = NewManager(settings);
        RoomNetworkManager first = NewManager(settings);
        RoomNetworkManager second = NewManager(settings);

        host.StartHost(port: 0).Should().BeTrue();
        first.JoinRoomDirect(Loopback(host)).Should().BeTrue();
        PumpUntil(() => host.Players.Count == 2, host, first).Should().BeTrue();

        second.JoinRoomDirect(Loopback(host)).Should().BeTrue();

        PumpUntil(() => second.Status == RoomNetworkStatus.Failed, host, first, second)
            .Should().BeTrue($"the extra client should be rejected within {TimeoutMs}ms");

        host.Players.Should().HaveCount(2);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region JoinRoomByCode
    // --------------------------------------------------------------------------

    [Fact]
    public void JoinRoomByCode_Fails_WhenCodeIsMalformed()
    {
        RoomNetworkManager client = NewManager(
            new RoomNetworkSettings(PunchServerHost: "punch.example", PunchServerPort: 1234));

        bool started = client.JoinRoomByCode("nope");

        started.Should().BeFalse();
        client.Status.Should().Be(RoomNetworkStatus.Failed);
        client.FailureReason.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void JoinRoomByCode_Fails_WhenNoPunchServerIsConfigured()
    {
        RoomNetworkManager client = NewManager(); // default settings have no punch server

        bool started = client.JoinRoomByCode(RoomCodes.Create());

        started.Should().BeFalse();
        client.Status.Should().Be(RoomNetworkStatus.Failed);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Leave
    // --------------------------------------------------------------------------

    [Fact]
    public void Leave_ResetsStateToIdle()
    {
        (RoomNetworkManager host, _) = ConnectPair();

        host.Leave();

        host.Status.Should().Be(RoomNetworkStatus.Idle);
        host.RoomCode.Should().BeNull();
        host.LocalPlayerNumber.Should().BeNull();
        host.IsHost.Should().BeFalse();
        host.FailureReason.Should().BeNull();
        host.Players.Should().BeEmpty();
    }

    // --------------------------------------------------------------------------
    #endregion
}
