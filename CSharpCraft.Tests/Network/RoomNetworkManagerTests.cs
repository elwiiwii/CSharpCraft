using System.Diagnostics;
using System.Net;
using CSharpCraft.Network;
using CSharpCraft.Tests.Infrastructure;
using FluentAssertions;
using RoomNet;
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
    private readonly FakeRoomDirectory _directory = new();

    public void Dispose()
    {
        foreach (RoomNetworkManager manager in _managers) manager.Dispose();
    }

    // --------------------------------------------------------------------------
    #region Helpers
    // --------------------------------------------------------------------------

    /// <summary>
    /// Every manager is handed the same fake directory, so these tests stay about the room transport
    /// rather than about talking to a server.
    /// </summary>
    private RoomNetworkManager NewManager(RoomNetworkSettings? settings = null, RoomLeases? leases = null)
    {
        RoomNetworkManager manager = new(settings, _ => _directory, leases);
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

        host.StartHost("ABCdef", port: 0).Should().BeTrue();

        host.RoomCode.Should().Be("abcdef");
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
            new RoomNetworkSettings(DirectoryHost: "directory.example", DirectoryPort: 1234));

        bool started = client.JoinRoomByCode("nope");

        started.Should().BeFalse();
        client.Status.Should().Be(RoomNetworkStatus.Failed);
        client.FailureReason.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void JoinRoomByCode_Fails_WhenNoDirectoryIsConfigured()
    {
        RoomNetworkManager client = NewManager(
            new RoomNetworkSettings(DirectoryHost: null, DirectoryPort: 0));

        bool started = client.JoinRoomByCode(RoomCodes.Create());

        started.Should().BeFalse();
        client.Status.Should().Be(RoomNetworkStatus.Failed);
        client.FailureReason.Should().Contain("directory");
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Room info
    // --------------------------------------------------------------------------

    [Fact]
    public void StartHost_PublishesTheConfiguredRoomInfo()
    {
        RoomNetworkManager host = NewManager(
            new RoomNetworkSettings(RoomName: "friday race", RequiresCode: false));

        host.StartHost(port: 0).Should().BeTrue();

        host.RoomName.Should().Be("friday race");
        host.RequiresCode.Should().BeFalse();
    }

    [Fact]
    public void StartHost_DefaultsToANamedCodeProtectedRoom()
    {
        RoomNetworkManager host = NewManager();

        host.StartHost(port: 0).Should().BeTrue();

        host.RoomName.Should().Be(NetworkConfig.DefaultRoomName);
        host.RequiresCode.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]    // a room must be named
    [InlineData("   ")] // whitespace is not a name
    public void StartHost_Fails_ForUnnamedRoom(string roomName)
    {
        RoomNetworkManager host = NewManager(new RoomNetworkSettings(RoomName: roomName));

        bool started = host.StartHost(port: 0);

        started.Should().BeFalse();
        host.Status.Should().Be(RoomNetworkStatus.Failed);
        host.FailureReason.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void StartHost_Fails_ForRoomNameAboveTheLimit()
    {
        RoomNetworkManager host = NewManager(
            new RoomNetworkSettings(RoomName: new string('a', NetworkConfig.MaxRoomNameLength + 1)));

        host.StartHost(port: 0).Should().BeFalse();
        host.Status.Should().Be(RoomNetworkStatus.Failed);
    }

    [Fact]
    public void JoinRoomDirect_LearnsTheRoomInfoFromTheHost()
    {
        RoomNetworkManager host = NewManager(
            new RoomNetworkSettings(RoomName: "friday race", RequiresCode: false));
        RoomNetworkManager client = NewManager();

        host.StartHost(port: 0).Should().BeTrue();
        client.JoinRoomDirect(Loopback(host)).Should().BeTrue();

        PumpUntil(() => client.Status == RoomNetworkStatus.Joined, host, client)
            .Should().BeTrue($"the client should join within {TimeoutMs}ms");

        client.RoomName.Should().Be("friday race");
        client.RequiresCode.Should().BeFalse();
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
        host.RoomName.Should().BeNull();
        host.RequiresCode.Should().BeFalse();
        host.LocalPlayerNumber.Should().BeNull();
        host.IsHost.Should().BeFalse();
        host.FailureReason.Should().BeNull();
        host.Players.Should().BeEmpty();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Room directory
    // --------------------------------------------------------------------------

    [Fact]
    public void StartHost_PublishesTheRoomToTheDirectory()
    {
        RoomNetworkManager host = NewManager(
            new RoomNetworkSettings(RoomName: "friday race", RequiresCode: false, MaxPlayers: 6));

        host.StartHost(roomCode: "abcdef", port: 0).Should().BeTrue();

        _directory.Published.Should().NotBeNull();
        _directory.Published!.Value.Should().Be(new RoomAdvertisement(
            Token: "abcdef",
            Name: "friday race",
            PlayerCount: 1,
            MaxPlayers: 6,
            RequiresCode: false));
    }

    [Fact]
    public void PollEvents_RepublishesTheRoom_BeforeItsListingCanExpire()
    {
        RoomNetworkManager host = NewManager(leases: new RoomLeases(
            Room: TimeSpan.Zero, Punch: TimeSpan.FromHours(1)));

        host.StartHost(port: 0).Should().BeTrue();
        _directory.PublishCount.Should().Be(1);

        host.PollEvents();

        _directory.PublishCount.Should().Be(2, "a listing that is never refreshed is silently unlisted");
    }

    [Fact]
    public void Leave_WithdrawsTheRoomFromTheDirectory()
    {
        RoomNetworkManager host = NewManager();
        host.StartHost(port: 0).Should().BeTrue();

        host.Leave();

        _directory.Published.Should().BeNull();
    }

    [Fact]
    public void Leave_KeepsTheDirectoryConnection_WhenWeWereNotHosting()
    {
        RoomNetworkManager client = NewManager();
        client.JoinRoomDirect(new IPEndPoint(IPAddress.Loopback, 1)).Should().BeTrue();

        client.Leave();

        _directory.WithdrawCount.Should().Be(0, "browsing rooms must not cost a reconnect");
    }

    [Fact]
    public void ApplyDirectory_MovesTheRoomToTheNewDirectory_WhenTheAddressChanges()
    {
        FakeRoomDirectory first = new();
        FakeRoomDirectory second = new();
        Dictionary<string, FakeRoomDirectory> byHost = new()
        {
            ["one.example"] = first,
            ["two.example"] = second,
        };

        RoomNetworkManager host = new(
            new RoomNetworkSettings(DirectoryHost: "one.example", DirectoryPort: 1),
            settings => byHost[settings.DirectoryHost!]);
        _managers.Add(host);

        host.StartHost(port: 0).Should().BeTrue();
        first.Published.Should().NotBeNull();

        host.ApplyDirectory("two.example", 2);

        first.Published.Should().BeNull("the old directory must stop listing a room we no longer publish");
        second.Published.Should().NotBeNull("the room has to appear in the directory it now belongs to");
    }

    [Fact]
    public void ApplyDirectory_LeavesTheRoomSettingsAlone()
    {
        RoomNetworkManager host = NewManager(
            new RoomNetworkSettings(RoomName: "friday race", MaxPlayers: 6, RequiresCode: false));
        host.StartHost(port: 0).Should().BeTrue();

        host.ApplyDirectory("elsewhere.example", 9);

        // Re-published to the new address, with the room's own settings untouched.
        _directory.Published!.Value.Should().Be(new RoomAdvertisement(
            Token: host.RoomCode!,
            Name: "friday race",
            PlayerCount: 1,
            MaxPlayers: 6,
            RequiresCode: false));
    }

    [Fact]
    public void EveryLeaseIsRefreshedWellBeforeItExpires()
    {
        // The server prunes with these same timings, so a heartbeat that is slower than its lease
        // would unlist a room that is still being hosted, with nothing to show for it at either end.
        RoomLink.RoomRefreshInterval.Should().BeLessThan(RoomLink.RoomLease);
        RoomLink.PunchRefreshInterval.Should().BeLessThan(RoomLink.PunchLease);
    }

    // --------------------------------------------------------------------------
    #endregion
}
