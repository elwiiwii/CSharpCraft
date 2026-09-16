using CSharpCraft.MenuShared;
using FluentAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace CSharpCraft.Tests.MenuShared;

/// <summary>
/// One control's hover state and hit region. The region covers the label as well as the sprite, so
/// clicking the text activates the control.
/// </summary>
public sealed class MenuButtonTests
{
    private static MenuButtonDef DefWithLabel()
        => new(Icon: MenuSpritePair.SameSize(0, 0, 16, 0, 16, 16),
               DestX: 0,
               DestY: 0,
               Label: "ranked",
               LabelX: 0,
               LabelY: 20);

    // --------------------------------------------------------------------------
    #region Constructor argument validation
    // --------------------------------------------------------------------------

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenDefIsNull()
    {
        var act = () => new MenuButton(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("def");
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Hit region
    // --------------------------------------------------------------------------

    [Fact]
    public void Depth_IsPositive_InsideTheSprite()
    {
        var sut = new MenuButton(DefWithLabel());

        sut.Depth(new Vector2(8, 8)).Should().BePositive();
    }

    [Fact]
    public void Depth_IsPositive_OverTheLabel()
    {
        var sut = new MenuButton(DefWithLabel());

        sut.Depth(new Vector2(8, 23)).Should().BePositive();
    }

    [Fact]
    public void Depth_IsNegative_OutsideTheSpriteAndLabel()
    {
        var sut = new MenuButton(DefWithLabel());

        sut.Depth(new Vector2(-40, -40)).Should().BeNegative();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Hover
    // --------------------------------------------------------------------------

    [Fact]
    public void Hover_StartsAtZero()
    {
        new MenuButton(DefWithLabel()).Hover.Should().Be(0f);
    }

    [Fact]
    public void Update_RampsHoverTowardsOne_WhileHovered()
    {
        var sut = new MenuButton(DefWithLabel());

        sut.Update(hovered: true);

        sut.Hover.Should().Be(MenuPalette.HoverStep);
    }

    [Fact]
    public void Update_DoesNotMoveHover_ForADisabledControl()
    {
        var def = DefWithLabel() with { IsEnabled = false };
        var sut = new MenuButton(def);

        sut.Update(hovered: true);

        sut.Hover.Should().Be(0f);
    }

    [Fact]
    public void Update_UnRampsHover_WhenTheCursorLeaves()
    {
        var sut = new MenuButton(DefWithLabel());
        sut.Update(hovered: true);

        sut.Update(hovered: false);

        sut.Hover.Should().Be(0f);
    }

    // --------------------------------------------------------------------------
    #endregion
}
