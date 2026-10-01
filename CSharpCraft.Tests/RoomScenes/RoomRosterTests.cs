using CSharpCraft.Network;
using CSharpCraft.RoomScenes;
using FluentAssertions;
using Xunit;

namespace CSharpCraft.Tests.RoomScenes;

/// <summary>
/// Turns the network's bare player slots into roster rows. The protocol has no names or roles yet,
/// so this pins what the lobby shows in their absence.
/// </summary>
public sealed class RoomRosterTests
{
    // --------------------------------------------------------------------------
    #region Roles
    // --------------------------------------------------------------------------

    [Fact]
    public void Describe_TreatsTheHostAsTheCreatorAndTheNetworkHost()
    {
        var slot = new PlayerSlot(1, IsHost: true, IsReady: false);

        RosterRow row = RoomRoster.Describe(slot, localPlayerNumber: null);

        row.IsCreator.Should().BeTrue();
        row.IsHost.Should().BeTrue();
    }

    [Fact]
    public void Describe_ShowsTheAdminMark_OnlyForTheCreator_UntilRolesReachTheProtocol()
    {
        var creator = new PlayerSlot(1, IsHost: true, IsReady: false);
        var joiner = new PlayerSlot(2, IsHost: false, IsReady: false);

        RoomRoster.Describe(creator, localPlayerNumber: null).IsAdmin.Should().BeTrue();
        RoomRoster.Describe(joiner, localPlayerNumber: null).IsAdmin.Should().BeFalse();
    }

    [Fact]
    public void Describe_NeverMarksAnyoneAsASpectator_UntilTheProtocolCarriesThem()
    {
        var slot = new PlayerSlot(1, IsHost: true, IsReady: false);

        RoomRoster.Describe(slot, localPlayerNumber: null).IsSpectator.Should().BeFalse();
    }

    [Fact]
    public void Describe_DoesNotMarkOrdinaryPlayers_AsCreatorOrHost()
    {
        var slot = new PlayerSlot(3, IsHost: false, IsReady: false);

        RosterRow row = RoomRoster.Describe(slot, localPlayerNumber: null);

        row.IsCreator.Should().BeFalse();
        row.IsHost.Should().BeFalse();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Names
    // --------------------------------------------------------------------------

    [Fact]
    public void Describe_NamesEachPlayerByTheirJoinOrderNumber()
    {
        var slot = new PlayerSlot(3, IsHost: false, IsReady: false);

        RoomRoster.Describe(slot, localPlayerNumber: null).Name.Should().Be("player 3");
    }

    [Fact]
    public void Describe_GivesEveryRowADistinctName()
    {
        List<PlayerSlot> slots =
        [
            new(1, IsHost: true, IsReady: false),
            new(2, IsHost: false, IsReady: true),
        ];

        RoomRoster.Describe(slots, localPlayerNumber: 2)
            .Select(row => row.Name).Should().Equal("player 1", "player 2");
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Self and readiness
    // --------------------------------------------------------------------------

    [Fact]
    public void Describe_MarksTheLocalPlayersRow()
    {
        var slot = new PlayerSlot(2, IsHost: false, IsReady: false);

        RoomRoster.Describe(slot, localPlayerNumber: 2).IsSelf.Should().BeTrue();
        RoomRoster.Describe(slot, localPlayerNumber: 1).IsSelf.Should().BeFalse();
    }

    [Fact]
    public void Describe_LeavesEveryRowUnmarked_WhenTheLocalPlayerIsUnknown()
    {
        var slot = new PlayerSlot(2, IsHost: false, IsReady: false);

        RoomRoster.Describe(slot, localPlayerNumber: null).IsSelf.Should().BeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Describe_CarriesReadinessAcross(bool isReady)
    {
        var slot = new PlayerSlot(2, IsHost: false, IsReady: isReady);

        RoomRoster.Describe(slot, localPlayerNumber: null).IsReady.Should().Be(isReady);
    }


    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Whole roster
    // --------------------------------------------------------------------------

    [Fact]
    public void Describe_MapsEverySlot_KeepingTheOrder()
    {
        IReadOnlyList<PlayerSlot> slots =
        [
            new(1, IsHost: true, IsReady: false),
            new(2, IsHost: false, IsReady: true),
            new(3, IsHost: false, IsReady: false),
        ];

        IReadOnlyList<RosterRow> rows = RoomRoster.Describe(slots, localPlayerNumber: 2);

        rows.Should().HaveCount(3);
        rows[0].IsCreator.Should().BeTrue();
        rows[1].IsSelf.Should().BeTrue();
        rows[2].IsSelf.Should().BeFalse();
    }

    [Fact]
    public void Describe_ReturnsNoRows_ForAnEmptyRoster()
    {
        IReadOnlyList<PlayerSlot> slots = [];

        RoomRoster.Describe(slots, localPlayerNumber: 1).Should().BeEmpty();
    }

    [Fact]
    public void Describe_ThrowsArgumentNullException_WhenSlotsIsNull()
    {
        var act = () => RoomRoster.Describe((IReadOnlyList<PlayerSlot>)null!, localPlayerNumber: null);

        act.Should().Throw<ArgumentNullException>().WithParameterName("slots");
    }

    // --------------------------------------------------------------------------
    #endregion
}
