using CSharpCraft.MenuShared;
using FluentAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace CSharpCraft.Tests.MenuShared;

/// <summary>
/// Shared menu colours. The palette indices are the ones the PICO-8 palette defines, so these tests
/// pin the indices the menus actually depend on rather than every entry.
/// </summary>
public sealed class MenuPaletteTests
{
    // --------------------------------------------------------------------------
    #region Index lookup
    // --------------------------------------------------------------------------

    [Theory]
    [InlineData(7, 0xFF, 0xF1, 0xE8)]   // white - idle labels and the hover lerp's start
    [InlineData(17, 0x11, 0x1D, 0x35)]  // darker-blue - the background
    [InlineData(12, 0x29, 0xAD, 0xFF)]  // blue
    [InlineData(13, 0x83, 0x76, 0x9C)]  // lavender
    public void FromIndex_ReturnsThePaletteColour(int index, byte r, byte g, byte b)
    {
        MenuPalette.FromIndex(index).Should().Be(new Color(r, g, b));
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Label lerp
    // --------------------------------------------------------------------------

    [Fact]
    public void Label_IsWhite_WhenNotHovered()
    {
        MenuPalette.Label(9, 0f).Should().Be(MenuPalette.FromIndex(7));
    }

    [Fact]
    public void Label_IsTheTargetColour_WhenFullyHovered()
    {
        MenuPalette.Label(9, 1f).Should().Be(MenuPalette.FromIndex(9));
    }

    [Fact]
    public void Label_BlendsTowardsTheTargetColour_WhileHovering()
    {
        Color half = MenuPalette.Label(9, 0.5f);

        half.Should().NotBe(MenuPalette.FromIndex(7));
        half.Should().NotBe(MenuPalette.FromIndex(9));
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Constants
    // --------------------------------------------------------------------------

    [Fact]
    public void DisabledText_IsWhitePreBlendedTowardsTheBackground()
    {
        MenuPalette.DisabledText.Should().Be(Color.Lerp(MenuPalette.White, MenuPalette.Dim, 200f / 255f));
    }

    [Fact]
    public void HoverStep_TakesTwelveFramesToCompleteTheTransition()
    {
        (MenuPalette.HoverStep * 12f).Should().BeApproximately(1f, 0.0001f);
    }

    // --------------------------------------------------------------------------
    #endregion
}
