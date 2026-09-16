using CSharpCraft.MenuShared;
using FluentAssertions;
using Microsoft.Xna.Framework;
using PSharp8.Graphics;
using Xunit;

namespace CSharpCraft.Tests.MenuShared;

/// <summary>
/// The colours a list is painted in. Bands alternate down the list, and they alternate by slot
/// rather than by row, which is what keeps a list that holds fewer rows than it shows - including an
/// empty one - looking like a list instead of blank screen.
/// </summary>
public sealed class MenuListStyleTests
{
    private static readonly MenuListRowStyle First =
        new(PicoColor._01DarkBlue, PicoColor._06LightGrey, PicoColor._13Lavender);

    private static readonly MenuListRowStyle Second =
        new(PicoColor._17DarkerBlue, PicoColor._07White, PicoColor._06LightGrey);

    private static MenuListStyle Style() => new(
        FirstBand: First,
        SecondBand: Second,
        ScrollBar: PicoColor._13Lavender,
        ScrollUpArrow: new MenuSprite(55, 46, 3, 5),
        ScrollDownArrow: new MenuSprite(55, 46, 3, 5));

    // --------------------------------------------------------------------------
    #region Band alternation
    // --------------------------------------------------------------------------

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void Band_UsesTheFirstBand_ForEvenRows(int index)
    {
        Style().Band(index).Should().Be(First);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void Band_UsesTheSecondBand_ForOddRows(int index)
    {
        Style().Band(index).Should().Be(Second);
    }

    [Fact]
    public void Band_AlternatesAcrossEverySlotOfAnEmptyList()
    {
        // An 8-slot list with no rows still paints 8 bands, alternating between the two styles.
        MenuListStyle style = Style();

        IEnumerable<MenuListRowStyle> slots = Enumerable.Range(0, 8).Select(style.Band);

        slots.Should().BeEquivalentTo([First, Second, First, Second, First, Second, First, Second],
            options => options.WithStrictOrdering());
    }

    [Fact]
    public void Band_KeepsAlternating_ForRowsBelowTheVisibleArea()
    {
        MenuListStyle style = Style();

        style.Band(8).Should().Be(First);
        style.Band(9).Should().Be(Second);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Row text colour
    // --------------------------------------------------------------------------

    [Fact]
    public void TextColor_IsTheIdleColour_WhenTheRowIsNotHovered()
    {
        First.TextColor(0f).Should().Be(MenuPalette.FromIndex((int)First.Text));
    }

    [Fact]
    public void TextColor_IsTheHoverColour_WhenTheRowIsFullyHovered()
    {
        First.TextColor(1f).Should().Be(MenuPalette.FromIndex((int)First.HoverText));
    }

    [Fact]
    public void TextColor_BlendsBetweenTheTwo_WhileHovering()
    {
        Color half = First.TextColor(0.5f);

        half.Should().NotBe(MenuPalette.FromIndex((int)First.Text));
        half.Should().NotBe(MenuPalette.FromIndex((int)First.HoverText));
    }

    // --------------------------------------------------------------------------
    #endregion
}
