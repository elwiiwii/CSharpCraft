using CSharpCraft.MenuShared;
using FluentAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace CSharpCraft.Tests.MenuShared;

/// <summary>
/// The hover and activation rule shared by every sprite menu: the cursor hovers whichever control
/// it is deepest inside, and a press activates that control.
/// </summary>
public sealed class MenuButtonGroupTests
{
    private const float Step = MenuPalette.HoverStep;

    /// <summary>A label-less 16x16 control, so its hit region is exactly its sprite.</summary>
    private static MenuButtonDef Control(int destX, int destY, Action? action = null, bool isEnabled = true)
        => new(Icon: MenuSpritePair.SameSize(0, 0, 16, 0, 16, 16),
               DestX: destX,
               DestY: destY,
               IsEnabled: isEnabled,
               Action: action);

    // --------------------------------------------------------------------------
    #region Constructor argument validation
    // --------------------------------------------------------------------------

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenDefsIsNull()
    {
        var act = () => new MenuButtonGroup(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("defs");
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Hover resolution
    // --------------------------------------------------------------------------

    [Fact]
    public void HoveredIndex_StartsAtMinusOne_BeforeTheFirstUpdate()
    {
        var sut = new MenuButtonGroup([Control(0, 0)]);

        sut.HoveredIndex.Should().Be(-1);
    }

    [Fact]
    public void Update_HoversNothing_WhenTheCursorIsOverNoControl()
    {
        var sut = new MenuButtonGroup([Control(0, 0), Control(40, 0)]);

        sut.Update(new Vector2(20, 20), pressed: false);

        sut.HoveredIndex.Should().Be(-1);
    }

    [Fact]
    public void Update_HoversTheControlUnderTheCursor()
    {
        var sut = new MenuButtonGroup([Control(0, 0), Control(40, 0)]);

        sut.Update(new Vector2(48, 8), pressed: false);

        sut.HoveredIndex.Should().Be(1);
    }

    [Fact]
    public void Update_HoversNothing_OnceTheCursorLeaves()
    {
        var sut = new MenuButtonGroup([Control(0, 0)]);
        sut.Update(new Vector2(8, 8), pressed: false);

        sut.Update(new Vector2(100, 100), pressed: false);

        sut.HoveredIndex.Should().Be(-1);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Overlapping controls
    // --------------------------------------------------------------------------

    [Fact]
    public void Update_PicksTheDeepestControl_WhenHitRegionsOverlap()
    {
        // Both cover (10,10); it is far inside the first and near the edge of the second.
        var sut = new MenuButtonGroup([Control(0, 0), Control(8, 8)]);

        sut.Update(new Vector2(10, 10), pressed: false);

        sut.HoveredIndex.Should().Be(0);
    }

    [Fact]
    public void Update_PicksTheDeepestControl_NotTheFirstOneDefined()
    {
        // Same two controls, opposite side of the overlap: now the second is the deeper one, so
        // resolution is by depth rather than by declaration order.
        var sut = new MenuButtonGroup([Control(0, 0), Control(8, 8)]);

        sut.Update(new Vector2(24, 24), pressed: false);

        sut.HoveredIndex.Should().Be(1);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Activation
    // --------------------------------------------------------------------------

    [Fact]
    public void Update_ReturnsNull_WhenTheCursorIsOverNothing()
    {
        var sut = new MenuButtonGroup([Control(0, 0)]);

        MenuButtonDef? activated = sut.Update(new Vector2(100, 100), pressed: true);

        activated.Should().BeNull();
    }

    [Fact]
    public void Update_ReturnsNull_WhenNotPressed()
    {
        var sut = new MenuButtonGroup([Control(0, 0)]);

        MenuButtonDef? activated = sut.Update(new Vector2(8, 8), pressed: false);

        activated.Should().BeNull();
    }

    [Fact]
    public void Update_ReturnsAndRunsTheHoveredControl_WhenPressed()
    {
        var invoked = 0;
        var defs = new[] { Control(0, 0, () => invoked++), Control(40, 0) };
        var sut = new MenuButtonGroup(defs);

        MenuButtonDef? activated = sut.Update(new Vector2(8, 8), pressed: true);

        activated.Should().BeSameAs(defs[0]);
        invoked.Should().Be(1);
    }

    [Fact]
    public void Update_RunsOnlyTheHoveredControlsAction()
    {
        var first = 0;
        var second = 0;
        var sut = new MenuButtonGroup([Control(0, 0, () => first++), Control(40, 0, () => second++)]);

        sut.Update(new Vector2(48, 8), pressed: true);

        first.Should().Be(0);
        second.Should().Be(1);
    }

    [Fact]
    public void Update_ReturnsTheControl_EvenWhenItHasNoAction()
    {
        var sut = new MenuButtonGroup([Control(0, 0)]);

        MenuButtonDef? activated = sut.Update(new Vector2(8, 8), pressed: true);

        activated.Should().NotBeNull();
    }

    [Fact]
    public void Update_RunsTheAction_OncePerPressNotPerFrame()
    {
        var invoked = 0;
        var sut = new MenuButtonGroup([Control(0, 0, () => invoked++)]);

        sut.Update(new Vector2(8, 8), pressed: true);
        sut.Update(new Vector2(8, 8), pressed: false);
        sut.Update(new Vector2(8, 8), pressed: false);

        invoked.Should().Be(1);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Disabled controls
    // --------------------------------------------------------------------------

    [Fact]
    public void Update_NeverHoversADisabledControl()
    {
        var sut = new MenuButtonGroup([Control(0, 0, isEnabled: false)]);

        sut.Update(new Vector2(8, 8), pressed: false);

        sut.HoveredIndex.Should().Be(-1);
    }

    [Fact]
    public void Update_NeverActivatesADisabledControl()
    {
        var invoked = 0;
        var sut = new MenuButtonGroup([Control(0, 0, () => invoked++, isEnabled: false)]);

        MenuButtonDef? activated = sut.Update(new Vector2(8, 8), pressed: true);

        activated.Should().BeNull();
        invoked.Should().Be(0);
    }

    [Fact]
    public void Update_HoversTheEnabledControl_WhenADisabledOneOverlapsIt()
    {
        var sut = new MenuButtonGroup([Control(0, 0, isEnabled: false), Control(0, 0)]);

        sut.Update(new Vector2(8, 8), pressed: false);

        sut.HoveredIndex.Should().Be(1);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Hover animation
    // --------------------------------------------------------------------------

    [Fact]
    public void Update_RampsHoverTowardsOne_OverTwelveFrames()
    {
        var sut = new MenuButtonGroup([Control(0, 0)]);

        for (int i = 0; i < 12; i++)
            sut.Update(new Vector2(8, 8), pressed: false);

        sut.Buttons[0].Hover.Should().BeApproximately(1f, 0.001f);
    }

    [Fact]
    public void Update_ClampsHoverAtOne()
    {
        var sut = new MenuButtonGroup([Control(0, 0)]);

        for (int i = 0; i < 40; i++)
            sut.Update(new Vector2(8, 8), pressed: false);

        sut.Buttons[0].Hover.Should().Be(1f);
    }

    [Fact]
    public void Update_UnRampsHover_WhenTheCursorLeaves()
    {
        var sut = new MenuButtonGroup([Control(0, 0)]);
        sut.Update(new Vector2(8, 8), pressed: false);
        float hovered = sut.Buttons[0].Hover;

        sut.Update(new Vector2(100, 100), pressed: false);

        sut.Buttons[0].Hover.Should().BeApproximately(hovered - Step, 0.0001f);
    }

    [Fact]
    public void Update_ClampsHoverAtZero()
    {
        var sut = new MenuButtonGroup([Control(0, 0)]);

        for (int i = 0; i < 40; i++)
            sut.Update(new Vector2(100, 100), pressed: false);

        sut.Buttons[0].Hover.Should().Be(0f);
    }

    [Fact]
    public void Update_LeavesADisabledControlsHoverAtZero()
    {
        var sut = new MenuButtonGroup([Control(0, 0, isEnabled: false)]);

        for (int i = 0; i < 40; i++)
            sut.Update(new Vector2(8, 8), pressed: false);

        sut.Buttons[0].Hover.Should().Be(0f);
    }

    // --------------------------------------------------------------------------
    #endregion
}
