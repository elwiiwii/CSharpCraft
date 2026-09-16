using CSharpCraft.MenuShared;
using FluentAssertions;
using Xunit;

namespace CSharpCraft.Tests.MenuShared;

/// <summary>
/// A source rectangle on a scene's spritesheet. The flip flags exist so one rect in the sheet can
/// cover mirrored variants, which the custom-room screens rely on for its single arrow sprite.
/// </summary>
public sealed class MenuSpriteTests
{
    // --------------------------------------------------------------------------
    #region Constructor
    // --------------------------------------------------------------------------

    [Fact]
    public void Constructor_StoresTheSourceRect_AndStartsUnflipped()
    {
        var sut = new MenuSprite(55, 46, 3, 5);

        sut.Sx.Should().Be(55);
        sut.Sy.Should().Be(46);
        sut.Width.Should().Be(3);
        sut.Height.Should().Be(5);
        sut.FlipX.Should().BeFalse();
        sut.FlipY.Should().BeFalse();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Flipping
    // --------------------------------------------------------------------------

    [Fact]
    public void FlippedX_TogglesTheHorizontalFlip()
    {
        var sut = new MenuSprite(55, 46, 3, 5);

        sut.FlippedX().FlipX.Should().BeTrue();
    }

    [Fact]
    public void FlippedX_Twice_RestoresTheOriginalSprite()
    {
        var sut = new MenuSprite(55, 46, 3, 5);

        sut.FlippedX().FlippedX().Should().Be(sut);
    }

    [Fact]
    public void FlippedY_TogglesTheVerticalFlip_LeavingTheHorizontalAlone()
    {
        var sut = new MenuSprite(55, 46, 3, 5);

        MenuSprite flipped = sut.FlippedY();

        flipped.FlipY.Should().BeTrue();
        flipped.FlipX.Should().BeFalse();
    }

    [Theory]
    [InlineData(true, false)]  // horizontal only
    [InlineData(false, true)]  // vertical only
    [InlineData(true, true)]   // both - the diagonal mirror
    public void FlippedXAndY_CombineIndependently(bool flipX, bool flipY)
    {
        var sut = new MenuSprite(0, 0, 3, 5);

        MenuSprite flipped = sut;
        if (flipX) flipped = flipped.FlippedX();
        if (flipY) flipped = flipped.FlippedY();

        flipped.FlipX.Should().Be(flipX);
        flipped.FlipY.Should().Be(flipY);
        flipped.Sx.Should().Be(0); // flipping never moves the source rect
        flipped.Sy.Should().Be(0);
        flipped.Width.Should().Be(3);
        flipped.Height.Should().Be(5);
    }

    // --------------------------------------------------------------------------
    #endregion
}
