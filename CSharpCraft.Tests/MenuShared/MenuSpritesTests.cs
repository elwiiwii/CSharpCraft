using CSharpCraft.MenuShared;
using FluentAssertions;
using Xunit;

namespace CSharpCraft.Tests.MenuShared;

/// <summary>
/// Drawing helpers for menu sprites. Only the pure part (hover progress to palette alpha) is unit
/// testable; the drawing calls themselves need FNA and are covered by the scene render tests.
/// </summary>
public sealed class MenuSpritesTests
{
    // --------------------------------------------------------------------------
    #region Hover alpha
    // --------------------------------------------------------------------------

    [Theory]
    [InlineData(0f, 0)]      // idle - the colour sprite is not drawn at all
    [InlineData(1f, 255)]    // fully hovered
    [InlineData(0.5f, 127)]  // half way through the cross-fade
    [InlineData(1f / 12f, 21)] // one frame in
    public void Alpha_MapsHoverProgressToPaletteAlpha(float t, int expected)
    {
        MenuSprites.Alpha(t).Should().Be(expected);
    }

    [Theory]
    [InlineData(-1f)]  // guards against a caller that overshoots the fade
    [InlineData(2f)]
    public void Alpha_ClampsProgressOutsideZeroToOne(float t)
    {
        MenuSprites.Alpha(t).Should().BeInRange(0, 255);
    }

    // --------------------------------------------------------------------------
    #endregion
}
