using CSharpCraft.RoomScenes;
using FluentAssertions;
using Xunit;

namespace CSharpCraft.Tests.RoomScenes;

/// <summary>
/// The rule deciding which characters a room code may contain. Codes are uppercase and omit the
/// characters that are easy to confuse with one another.
/// </summary>
public sealed class RoomCodeEntryMenuTests
{
    // --------------------------------------------------------------------------
    #region Accepted
    // --------------------------------------------------------------------------

    [Theory]
    [InlineData('A', 'A')] // a plain letter
    [InlineData('Z', 'Z')] // the last letter
    [InlineData('7', '7')] // a digit
    [InlineData('9', '9')] // the last digit - 0 and 1 are excluded
    public void AcceptCodeChar_KeepsTheCharacter(char typed, char expected)
    {
        RoomCodeEntryMenu.AcceptCodeChar(typed).Should().Be(expected);
    }

    [Theory]
    [InlineData('a', 'A')] // typed lowercase, stored uppercase
    [InlineData('q', 'Q')]
    public void AcceptCodeChar_UppercasesWhatWasTyped(char typed, char expected)
    {
        RoomCodeEntryMenu.AcceptCodeChar(typed).Should().Be(expected);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Rejected
    // --------------------------------------------------------------------------

    [Theory]
    [InlineData('I')] // looks like 1
    [InlineData('O')] // looks like 0
    [InlineData('i')] // the same, typed lowercase
    [InlineData('o')]
    [InlineData('0')] // omitted from the alphabet
    [InlineData('1')] // omitted from the alphabet
    [InlineData('!')] // punctuation
    [InlineData(' ')] // whitespace
    public void AcceptCodeChar_RejectsCharactersThatWouldBeAmbiguousOrAreNotTyped(char typed)
    {
        RoomCodeEntryMenu.AcceptCodeChar(typed).Should().BeNull();
    }

    // --------------------------------------------------------------------------
    #endregion
}
