using System.Net;
using FluentAssertions;
using RoomServer;
using Xunit;

namespace RoomServer.Tests;

/// <summary>
/// The mediator's decision about who to introduce. LiteNetLib has no punch server, so this is the
/// piece that stands in for one: first peer on a token becomes the host, everyone else meets it.
/// </summary>
public sealed class PunchCoordinatorTests
{
    private const int Capacity = 4;
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(10);
    private static readonly DateTimeOffset Start = new(2026, 9, 16, 12, 0, 0, TimeSpan.Zero);

    /// <summary>A moment just past the time to live, so a host registered at <see cref="Start"/> is gone.</summary>
    private static readonly DateTimeOffset Stale = Start + Ttl + TimeSpan.FromMilliseconds(1);

    private static readonly IPEndPoint PublicAddress = new(IPAddress.Parse("203.0.113.5"), 40000);

    private static PunchCoordinator Coordinator() => new(Capacity, Ttl);

    /// <summary>The endpoint a peer believes it has on its own network.</summary>
    private static IPEndPoint Internal(int port) => new(IPAddress.Loopback, port);

    /// <summary>The endpoint the mediator sees for a peer, i.e. through the peer's NAT.</summary>
    private static IPEndPoint External(int port) => new(PublicAddress.Address, port);

    // --------------------------------------------------------------------------
    #region Constructor argument validation
    // --------------------------------------------------------------------------

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_Throws_WhenCapacityIsNotPositive(int capacity)
    {
        var act = () => new PunchCoordinator(capacity, Ttl);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("capacity");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-600)]
    public void Constructor_Throws_WhenTimeToLiveIsNotPositive(int seconds)
    {
        var act = () => new PunchCoordinator(Capacity, TimeSpan.FromSeconds(seconds));

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("timeToLive");
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Host election
    // --------------------------------------------------------------------------

    [Fact]
    public void Plan_RegistersTheFirstPeerAsHost_WithoutIntroducingAnyone()
    {
        PunchCoordinator sut = Coordinator();

        PunchPlan plan = sut.Plan("abc123", Internal(1000), External(2000), Start);

        plan.ShouldIntroduce.Should().BeFalse();
        plan.HostInternal.Should().BeNull();
        plan.HostExternal.Should().BeNull();
        sut.HostCount.Should().Be(1);
    }

    [Fact]
    public void Plan_IntroducesALaterPeer_ToTheFirstPeer()
    {
        PunchCoordinator sut = Coordinator();
        sut.Plan("abc123", Internal(1000), External(2000), Start);

        PunchPlan plan = sut.Plan("abc123", Internal(1001), External(2001), Start);

        plan.ShouldIntroduce.Should().BeTrue();
        plan.HostInternal.Should().Be(Internal(1000));
        plan.HostExternal.Should().Be(External(2000));
    }

    [Fact]
    public void Plan_KeepsTheOriginalHost_ForEveryFurtherPeer()
    {
        PunchCoordinator sut = Coordinator();
        sut.Plan("abc123", Internal(1000), External(2000), Start);
        sut.Plan("abc123", Internal(1001), External(2001), Start);

        PunchPlan third = sut.Plan("abc123", Internal(1002), External(2002), Start);

        third.HostInternal.Should().Be(Internal(1000));
        third.HostExternal.Should().Be(External(2000));
    }

    [Fact]
    public void Plan_DoesNotIntroduceTheHost_ToItself()
    {
        PunchCoordinator sut = Coordinator();
        sut.Plan("abc123", Internal(1000), External(2000), Start);

        // The host re-announcing itself must only extend its lease.
        PunchPlan plan = sut.Plan("abc123", Internal(1000), External(2000), Start);

        plan.ShouldIntroduce.Should().BeFalse();
    }

    [Fact]
    public void Plan_TreatsTheSameExternalOnly_AsADifferentPeer()
    {
        PunchCoordinator sut = Coordinator();
        sut.Plan("abc123", Internal(1000), External(2000), Start);

        // Two peers behind one NAT can share an external address; only the pair identifies the host.
        PunchPlan plan = sut.Plan("abc123", Internal(1001), External(2000), Start);

        plan.ShouldIntroduce.Should().BeTrue();
    }

    [Fact]
    public void Plan_KeepsTokensApart()
    {
        PunchCoordinator sut = Coordinator();
        sut.Plan("abc123", Internal(1000), External(2000), Start);

        PunchPlan plan = sut.Plan("zzz999", Internal(1001), External(2001), Start);

        plan.ShouldIntroduce.Should().BeFalse();
        sut.HostCount.Should().Be(2);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Expiry and capacity
    // --------------------------------------------------------------------------

    [Fact]
    public void Plan_HandsTheTokenToANewPeer_WhenThePreviousHostWentQuiet()
    {
        PunchCoordinator sut = Coordinator();
        sut.Plan("abc123", Internal(1000), External(2000), Start);

        PunchPlan plan = sut.Plan("abc123", Internal(1001), External(2001), Stale);

        // The old host is gone, so this peer becomes the host rather than being sent to a dead one.
        plan.ShouldIntroduce.Should().BeFalse();
        sut.HostCount.Should().Be(1);
    }

    [Fact]
    public void Plan_RefusesANewToken_WhenTheTableIsFull()
    {
        PunchCoordinator sut = Coordinator();
        for (int i = 0; i < Capacity; i++)
            sut.Plan($"token{i}", Internal(1000 + i), External(2000 + i), Start).ShouldIntroduce.Should().BeFalse();

        PunchPlan rejected = sut.Plan("one-too-many", Internal(9999), External(9999), Start);

        rejected.ShouldIntroduce.Should().BeFalse();
        sut.HostCount.Should().Be(Capacity);
    }

    [Fact]
    public void Plan_StillServesAKnownToken_WhenTheTableIsFull()
    {
        PunchCoordinator sut = Coordinator();
        for (int i = 0; i < Capacity; i++)
            sut.Plan($"token{i}", Internal(1000 + i), External(2000 + i), Start);

        PunchPlan plan = sut.Plan("token0", Internal(5000), External(6000), Start);

        plan.ShouldIntroduce.Should().BeTrue();
        plan.HostInternal.Should().Be(Internal(1000));
    }

    [Fact]
    public void Plan_FreesACapacitySlot_OnceTheSweepDropsAQuietHost()
    {
        PunchCoordinator sut = Coordinator();
        for (int i = 0; i < Capacity; i++)
            sut.Plan($"token{i}", Internal(1000 + i), External(2000 + i), Start);

        sut.Prune(Stale).Should().Be(Capacity);

        sut.Plan("newcomer", Internal(7000), External(8000), Stale).ShouldIntroduce.Should().BeFalse();
        sut.HostCount.Should().Be(1);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Pruning
    // --------------------------------------------------------------------------

    [Fact]
    public void Prune_ReturnsZero_WhenEveryHostIsFresh()
    {
        PunchCoordinator sut = Coordinator();
        sut.Plan("abc123", Internal(1000), External(2000), Start);

        sut.Prune(Start).Should().Be(0);
        sut.HostCount.Should().Be(1);
    }

    [Fact]
    public void Prune_RemovesOnlyTheQuietHosts()
    {
        PunchCoordinator sut = Coordinator();
        sut.Plan("quiet", Internal(1000), External(2000), Start);
        sut.Plan("chatty", Internal(1001), External(2001), Start + TimeSpan.FromMinutes(9));

        sut.Prune(Stale).Should().Be(1);
        sut.HostCount.Should().Be(1);
    }

    [Fact]
    public void Plan_ExtendsTheLease_SoATokenSurvivesOnActivityAlone()
    {
        PunchCoordinator sut = Coordinator();
        sut.Plan("abc123", Internal(1000), External(2000), Start);

        // A joiner arriving late refreshes the room, which keeps it reachable for the next one.
        sut.Plan("abc123", Internal(1001), External(2001), Start + TimeSpan.FromMinutes(9));

        sut.Prune(Stale).Should().Be(0);
    }

    // --------------------------------------------------------------------------
    #endregion
}
