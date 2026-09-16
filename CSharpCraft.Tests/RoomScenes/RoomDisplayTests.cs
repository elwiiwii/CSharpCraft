using CSharpCraft.RoomScenes;
using FluentAssertions;
using Xunit;

namespace CSharpCraft.Tests.RoomScenes;

/// <summary>
/// Text and formatting the room screens show that the protocol cannot supply yet.
/// </summary>
public sealed class RoomDisplayTests
{
    // --------------------------------------------------------------------------
    #region Player counts
    // --------------------------------------------------------------------------

    [Theory]
    [InlineData(9, 10, "09/10")]   // single digit padded so the column stays aligned
    [InlineData(0, 10, "00/10")]   // an empty room
    [InlineData(10, 10, "10/10")]  // full, and already two digits
    [InlineData(0, 0, "00/00")]    // a room that is not reporting a capacity yet
    public void PlayerCount_PadsBothNumbersToTwoDigits(int players, int maxPlayers, string expected)
    {
        RoomDisplay.PlayerCount(players, maxPlayers).Should().Be(expected);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Hidden codes
    // --------------------------------------------------------------------------

    [Fact]
    public void HiddenCode_ReplacesEveryCharacterOfTheCode()
    {
        RoomDisplay.HiddenCode(6).Should().Be("XXXXXX");
    }

    [Fact]
    public void HiddenCode_IsEmpty_ForAZeroLengthCode()
    {
        RoomDisplay.HiddenCode(0).Should().BeEmpty();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Placeholders
    // --------------------------------------------------------------------------

    [Fact]
    public void Placeholders_AreSet_SoNoRoomScreenDrawsAnEmptyLabel()
    {
        RoomDisplay.RoomName.Should().NotBeNullOrWhiteSpace();
        RoomDisplay.PlayerName.Should().NotBeNullOrWhiteSpace();
    }

    // --------------------------------------------------------------------------
    #endregion
}
