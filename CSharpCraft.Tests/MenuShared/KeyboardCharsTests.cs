using CSharpCraft.MenuShared;
using FluentAssertions;
using Microsoft.Xna.Framework.Input;
using Xunit;

namespace CSharpCraft.Tests.MenuShared;

/// <summary>
/// Translates physical keys into typed characters. The mapping is mechanical: everything a key can
/// produce is returned, and the field being typed into decides whether it wants it.
/// </summary>
public sealed class KeyboardCharsTests
{
    // --------------------------------------------------------------------------
    #region Letters
    // --------------------------------------------------------------------------

    [Theory]
    [InlineData(Keys.A, 'A')] // first letter of the range
    [InlineData(Keys.M, 'M')] // middle of the range
    [InlineData(Keys.Z, 'Z')] // last letter of the range
    public void CharFor_ReturnsUppercaseLetter_ForLetterKeys(Keys key, char expected)
    {
        KeyboardChars.CharFor(key).Should().Be(expected);
    }

    [Theory]
    [InlineData(Keys.I)] // a field may reject this - it looks like 1 - but the key still types
    [InlineData(Keys.O)] // a field may reject this - it looks like 0 - but the key still types
    public void CharFor_MapsEveryLetter_LeavingAcceptanceToTheField(Keys key)
    {
        KeyboardChars.CharFor(key).Should().NotBeNull();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Digits
    // --------------------------------------------------------------------------

    [Theory]
    [InlineData(Keys.D0, '0')] // first of the top row
    [InlineData(Keys.D5, '5')] // middle of the top row
    [InlineData(Keys.D9, '9')] // last of the top row
    public void CharFor_ReturnsDigit_ForTopRowNumberKeys(Keys key, char expected)
    {
        KeyboardChars.CharFor(key).Should().Be(expected);
    }

    [Theory]
    [InlineData(Keys.NumPad0, '0')] // first numpad digit
    [InlineData(Keys.NumPad9, '9')] // last numpad digit
    public void CharFor_ReturnsDigit_ForNumpadKeys(Keys key, char expected)
    {
        KeyboardChars.CharFor(key).Should().Be(expected);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Non-character keys
    // --------------------------------------------------------------------------

    [Theory]
    [InlineData(Keys.Enter)]
    [InlineData(Keys.Escape)]
    [InlineData(Keys.Back)]
    [InlineData(Keys.Space)]
    [InlineData(Keys.Up)]
    [InlineData(Keys.Down)]
    [InlineData(Keys.Left)]
    [InlineData(Keys.Right)]
    [InlineData(Keys.LeftShift)]
    [InlineData(Keys.Tab)]
    public void CharFor_ReturnsNull_ForKeysThatAreNotCharacters(Keys key)
    {
        KeyboardChars.CharFor(key).Should().BeNull();
    }

    // --------------------------------------------------------------------------
    #endregion
}
