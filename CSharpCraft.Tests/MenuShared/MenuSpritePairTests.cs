using CSharpCraft.MenuShared;
using FluentAssertions;
using Xunit;

namespace CSharpCraft.Tests.MenuShared;

/// <summary>
/// The idle (mono) and hovered (colour) art of one hoverable sprite. Both are drawn into the same
/// destination rect, so a size mismatch is a drawing bug - hence the constructor guard.
/// </summary>
public sealed class MenuSpritePairTests
{
    // --------------------------------------------------------------------------
    #region Constructor
    // --------------------------------------------------------------------------

    [Fact]
    public void Constructor_StoresBothSprites_WhenTheyAreTheSameSize()
    {
        var mono = new MenuSprite(30, 0, 16, 17);
        var color = new MenuSprite(46, 0, 16, 17);

        var sut = new MenuSpritePair(mono, color);

        sut.Mono.Should().Be(mono);
        sut.Color.Should().Be(color);
    }

    [Theory]
    [InlineData(16, 17, 15, 17)]  // colour one pixel narrower
    [InlineData(16, 17, 16, 16)]  // colour one pixel shorter
    [InlineData(16, 17, 3, 5)]    // completely different sprite
    public void Constructor_ThrowsArgumentException_WhenTheSizesDiffer(
        int monoW, int monoH, int colorW, int colorH)
    {
        var mono = new MenuSprite(0, 0, monoW, monoH);
        var color = new MenuSprite(50, 0, colorW, colorH);

        var act = () => new MenuSpritePair(mono, color);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Constructor_AcceptsAFlipDifference_BecauseFlipsDoNotChangeTheSize()
    {
        var mono = new MenuSprite(55, 46, 3, 5);
        var color = mono.FlippedX();

        var act = () => new MenuSpritePair(mono, color);

        act.Should().NotThrow();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Size
    // --------------------------------------------------------------------------

    [Fact]
    public void WidthAndHeight_ReportTheSpriteSize()
    {
        var sut = new MenuSpritePair(new MenuSprite(0, 0, 14, 14), new MenuSprite(44, 17, 14, 14));

        sut.Width.Should().Be(14);
        sut.Height.Should().Be(14);
    }

    // --------------------------------------------------------------------------
    #endregion
}
