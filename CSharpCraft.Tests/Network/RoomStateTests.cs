using CSharpCraft.Network;
using FluentAssertions;
using Xunit;

namespace CSharpCraft.Tests.Network;

/// <summary>
/// The host-side roster for a custom room: players are numbered by join order from 1,
/// and player 1 is always the host.
/// </summary>
public sealed class RoomStateTests
{
    // --------------------------------------------------------------------------
    #region AddPlayer
    // --------------------------------------------------------------------------

    [Fact]
    public void AddPlayer_AssignsNumberOneAndHost_WhenRoomIsEmpty()
    {
        var sut = new RoomState();

        int number = sut.AddPlayer();

        number.Should().Be(1);
        sut.Slots.Should().ContainSingle();
        sut.Slots[0].Should().Be(new PlayerSlot(1, IsHost: true, IsReady: false));
    }

    [Fact]
    public void AddPlayer_AssignsAscendingNumbers_AsPlayersJoin()
    {
        var sut = new RoomState();

        sut.AddPlayer();
        int second = sut.AddPlayer();
        int third = sut.AddPlayer();

        second.Should().Be(2);
        third.Should().Be(3);
        sut.Slots.Select(s => s.Number).Should().Equal(1, 2, 3);
    }

    [Fact]
    public void AddPlayer_MarksOnlyPlayerOneAsHost()
    {
        var sut = new RoomState();

        sut.AddPlayer();
        sut.AddPlayer();
        sut.AddPlayer();

        sut.Slots.Where(s => s.IsHost).Should().ContainSingle()
            .Which.Number.Should().Be(1);
    }

    [Fact]
    public void AddPlayer_ReusesLowestFreeNumber_WhenPlayerLeaves()
    {
        var sut = new RoomState();
        sut.AddPlayer();
        sut.AddPlayer();
        sut.AddPlayer();
        sut.RemovePlayer(2);

        int rejoined = sut.AddPlayer();

        rejoined.Should().Be(2);
        sut.Slots.Select(s => s.Number).Should().Equal(1, 2, 3);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region RemovePlayer
    // --------------------------------------------------------------------------

    [Fact]
    public void RemovePlayer_RemovesSlot_WhenNumberIsPresent()
    {
        var sut = new RoomState();
        sut.AddPlayer();
        sut.AddPlayer();

        bool removed = sut.RemovePlayer(2);

        removed.Should().BeTrue();
        sut.Slots.Select(s => s.Number).Should().Equal(1);
    }

    [Fact]
    public void RemovePlayer_ReturnsFalse_WhenNumberIsNotInRoom()
    {
        var sut = new RoomState();
        sut.AddPlayer();

        bool removed = sut.RemovePlayer(99);

        removed.Should().BeFalse();
        sut.PlayerCount.Should().Be(1);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region SetReady
    // --------------------------------------------------------------------------

    [Fact]
    public void SetReady_UpdatesSlotReadiness_WhenNumberIsPresent()
    {
        var sut = new RoomState();
        sut.AddPlayer();
        sut.AddPlayer();

        bool updated = sut.SetReady(2, ready: true);

        updated.Should().BeTrue();
        sut.Slots[1].IsReady.Should().BeTrue();
    }

    [Fact]
    public void SetReady_ClearsReadiness_WhenToggledBack()
    {
        var sut = new RoomState();
        sut.AddPlayer();
        sut.SetReady(1, ready: true);

        sut.SetReady(1, ready: false);

        sut.Slots[0].IsReady.Should().BeFalse();
    }

    [Fact]
    public void SetReady_ReturnsFalse_WhenNumberIsNotInRoom()
    {
        var sut = new RoomState();
        sut.AddPlayer();

        bool updated = sut.SetReady(99, ready: true);

        updated.Should().BeFalse();
        sut.Slots.Should().OnlyContain(s => !s.IsReady);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Contains
    // --------------------------------------------------------------------------

    [Fact]
    public void Contains_ReflectsRosterMembership()
    {
        var sut = new RoomState();
        sut.AddPlayer();

        sut.Contains(1).Should().BeTrue();
        sut.Contains(2).Should().BeFalse();
    }

    // --------------------------------------------------------------------------
    #endregion
}
