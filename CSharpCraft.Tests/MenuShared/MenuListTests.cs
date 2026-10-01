using CSharpCraft.MenuShared;
using FluentAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace CSharpCraft.Tests.MenuShared;

/// <summary>
/// Scrolling, hover and selection for a list of fixed-height rows. The list is driven by a cursor
/// passed in, so all of this is testable without a graphics device.
/// </summary>
public sealed class MenuListTests
{
    private const int X = 10;
    private const int FirstRowY = 30;
    private const int Width = 100;
    private const int RowHeight = 10;
    private const int VisibleRows = 5;

    /// <summary>A 10-row list showing 5 rows at y 30..79, with its 1px scrollbar at x 108.</summary>
    private static MenuList List(int rowCount = 10)
        => new(rowCount, X, FirstRowY, Width, RowHeight, VisibleRows);

    // --------------------------------------------------------------------------
    #region Constructor argument validation
    // --------------------------------------------------------------------------

    [Fact]
    public void Constructor_Throws_WhenRowCountIsNegative()
    {
        var act = () => new MenuList(-1, X, FirstRowY, Width, RowHeight, VisibleRows);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("rowCount");
    }

    [Theory]
    [InlineData(0)]   // a zero-height row would divide by zero when resolving the cursor
    [InlineData(-10)]
    public void Constructor_Throws_WhenRowHeightIsNotPositive(int rowHeight)
    {
        var act = () => new MenuList(10, X, FirstRowY, Width, rowHeight, VisibleRows);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("rowHeight");
    }

    [Theory]
    [InlineData(0)]   // an empty window has no valid scroll offset
    [InlineData(-5)]
    public void Constructor_Throws_WhenVisibleRowsIsNotPositive(int visibleRows)
    {
        var act = () => new MenuList(10, X, FirstRowY, Width, RowHeight, visibleRows);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("visibleRows");
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Initial state
    // --------------------------------------------------------------------------

    [Fact]
    public void Constructor_StartsUnscrolled_WithNothingHovered()
    {
        MenuList sut = List();

        sut.ScrollOffset.Should().Be(0);
        sut.HoveredIndex.Should().Be(-1);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Overflow
    // --------------------------------------------------------------------------

    [Fact]
    public void HasOverflow_IsFalse_WhenEveryRowFits()
    {
        MenuList sut = List(rowCount: VisibleRows);

        sut.HasOverflow.Should().BeFalse();
        sut.MaxScrollOffset.Should().Be(0);
    }

    [Fact]
    public void HasOverflow_IsTrue_ForOneRowMoreThanFits()
    {
        MenuList sut = List(rowCount: VisibleRows + 1);

        sut.HasOverflow.Should().BeTrue();
        sut.MaxScrollOffset.Should().Be(1);
    }

    [Fact]
    public void Height_IsTheVisibleSliceOfTheList()
    {
        List().Height.Should().Be(VisibleRows * RowHeight);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Row hit testing
    // --------------------------------------------------------------------------

    [Theory]
    [InlineData(50, 30, 0)]   // first pixel of the first row
    [InlineData(50, 39, 0)]   // last pixel of the first row
    [InlineData(50, 40, 1)]   // first pixel of the second row
    [InlineData(50, 79, 4)]   // last pixel of the last visible row
    public void RowAt_ReturnsTheRowUnderTheCursor(int cursorX, int cursorY, int expected)
    {
        MenuList sut = List();

        sut.RowAt(new Vector2(cursorX, cursorY)).Should().Be(expected);
    }

    [Fact]
    public void RowAt_ReturnsTheRowLevelWithTheScrollbar_ForACursorOnTheScrollbar()
    {
        MenuList sut = List();

        // The scrollbar sits over the rows, so it resolves to whichever row it is level with.
        sut.RowAt(new Vector2(sut.ScrollBarX, FirstRowY + 20)).Should().Be(2);
    }

    [Theory]
    [InlineData(50, 29)]   // above the list
    [InlineData(50, 80)]   // below the list
    [InlineData(9, 50)]    // left of the list
    [InlineData(116, 50)]  // right of the scrollbar
    public void RowAt_ReturnsMinusOne_OutsideTheList(int cursorX, int cursorY)
    {
        MenuList sut = List();

        sut.RowAt(new Vector2(cursorX, cursorY)).Should().Be(-1);
    }

    [Fact]
    public void RowAt_ReturnsMinusOne_OverTheEmptySpaceBelowAPartlyFilledList()
    {
        MenuList sut = List(rowCount: 2);

        // Third row band, which exists on screen but holds no row.
        sut.RowAt(new Vector2(50, 60)).Should().Be(-1);
    }

    [Fact]
    public void RowAt_ReturnsMinusOne_ForAnEmptyList()
    {
        MenuList sut = List(rowCount: 0);

        sut.RowAt(new Vector2(50, 30)).Should().Be(-1);
    }

    [Fact]
    public void RowAt_CountsFromTheScrollOffset()
    {
        MenuList sut = List();
        sut.ScrollBy(2);

        sut.RowAt(new Vector2(50, 30)).Should().Be(2);
    }

    [Fact]
    public void Contains_IsTrueOverTheScrollbar_SoTheWheelWorksThereToo()
    {
        MenuList sut = List();

        sut.Contains(new Vector2(sut.ScrollBarX, 50)).Should().BeTrue();
        sut.Contains(new Vector2(sut.ScrollBarX + MenuList.ScrollBarWidth, 50)).Should().BeFalse();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Click hit testing
    // --------------------------------------------------------------------------

    [Theory]
    [InlineData(50, 30, 0)]   // first pixel of the first row
    [InlineData(50, 39, 0)]   // last pixel of the first row
    [InlineData(50, 40, 1)]   // first pixel of the second row
    [InlineData(50, 79, 4)]   // last pixel of the last visible row
    public void ClickRow_ReturnsTheRowUnderTheCursor(int cursorX, int cursorY, int expected)
    {
        MenuList sut = List();

        sut.ClickRow(new Vector2(cursorX, cursorY)).Should().Be(expected);
    }

    [Fact]
    public void ClickRow_ReturnsMinusOne_OverTheScrollbar()
    {
        MenuList sut = List();

        // RowAt resolves this to the row it is level with, but clicking the scrollbar must do nothing.
        sut.RowAt(new Vector2(sut.ScrollBarX, FirstRowY + 20)).Should().Be(2);
        sut.ClickRow(new Vector2(sut.ScrollBarX, FirstRowY + 20)).Should().Be(-1);
    }

    [Theory]
    [InlineData(50, 29)]   // above the list
    [InlineData(50, 80)]   // below the list
    [InlineData(9, 50)]    // left of the list
    [InlineData(116, 50)]  // right of the scrollbar
    public void ClickRow_ReturnsMinusOne_OutsideTheList(int cursorX, int cursorY)
    {
        MenuList sut = List();

        sut.ClickRow(new Vector2(cursorX, cursorY)).Should().Be(-1);
    }

    [Fact]
    public void ClickRow_ReturnsMinusOne_OverTheEmptySpaceBelowAPartlyFilledList()
    {
        MenuList sut = List(rowCount: 2);

        // Third row band, which exists on screen but holds no row.
        sut.ClickRow(new Vector2(50, 60)).Should().Be(-1);
    }

    [Fact]
    public void ClickRow_CountsFromTheScrollOffset()
    {
        MenuList sut = List();
        sut.ScrollBy(2);

        sut.ClickRow(new Vector2(50, 30)).Should().Be(2);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Scrolling
    // --------------------------------------------------------------------------

    [Fact]
    public void ScrollBy_ClampsAtTheEndOfTheList()
    {
        MenuList sut = List();

        sut.ScrollBy(100);

        sut.ScrollOffset.Should().Be(sut.MaxScrollOffset);
    }

    [Fact]
    public void ScrollBy_ClampsAtTheStartOfTheList()
    {
        MenuList sut = List();

        sut.ScrollBy(-100);

        sut.ScrollOffset.Should().Be(0);
    }

    [Fact]
    public void RowY_TracksTheScrollOffset()
    {
        MenuList sut = List();

        sut.RowY(2).Should().Be(FirstRowY + (2 * RowHeight));

        sut.ScrollBy(2);

        sut.RowY(2).Should().Be(FirstRowY);
    }

    [Fact]
    public void IsVisible_ReportsOnlyTheRowsInsideTheWindow()
    {
        MenuList sut = List();

        sut.IsVisible(4).Should().BeTrue();
        sut.IsVisible(5).Should().BeFalse();

        sut.ScrollBy(2);

        sut.IsVisible(1).Should().BeFalse();
        sut.IsVisible(2).Should().BeTrue();
        sut.IsVisible(6).Should().BeTrue();
        sut.IsVisible(7).Should().BeFalse();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Shrinking and growing
    // --------------------------------------------------------------------------

    [Fact]
    public void RowCount_ReClampsTheScrollOffset_WhenRowsAreRemoved()
    {
        MenuList sut = List();
        sut.ScrollBy(5);

        sut.RowCount = 3;

        sut.ScrollOffset.Should().Be(0);
    }

    [Fact]
    public void RowCount_KeepsHovering_OnRowsThatStillExist()
    {
        MenuList sut = List();
        sut.Update(new Vector2(50, 30)); // hover row 0
        float hovered = sut.Hover(0);

        sut.RowCount = 20;

        sut.Hover(0).Should().Be(hovered);
        sut.Hover(25).Should().Be(0f); // beyond the list - never hovered
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Hover animation
    // --------------------------------------------------------------------------

    [Fact]
    public void Update_HoversTheRowUnderTheCursor()
    {
        MenuList sut = List();

        sut.Update(new Vector2(50, 40));

        sut.HoveredIndex.Should().Be(1);
        sut.Hover(1).Should().Be(MenuPalette.HoverStep);
        sut.Hover(0).Should().Be(0f);
    }

    [Fact]
    public void Update_ClearsTheHover_WhenTheCursorIsOutsideTheList()
    {
        MenuList sut = List();
        sut.Update(new Vector2(50, 40));

        sut.Update(new Vector2(200, 200));

        sut.HoveredIndex.Should().Be(-1);
    }

    [Fact]
    public void Update_FadesTheHoverBackOut_OnceTheCursorLeavesTheRow()
    {
        MenuList sut = List();
        sut.Update(new Vector2(50, 40));
        float hovered = sut.Hover(1);

        sut.Update(new Vector2(50, 30));

        sut.Hover(1).Should().BeApproximately(hovered - MenuPalette.HoverStep, 0.0001f);
    }

    [Fact]
    public void Update_ClampsHoverAtOne()
    {
        MenuList sut = List();

        for (int i = 0; i < 40; i++)
            sut.Update(new Vector2(50, 40));

        sut.Hover(1).Should().Be(1f);
    }

    [Fact]
    public void Update_ClampsHoverAtZero()
    {
        MenuList sut = List();

        for (int i = 0; i < 40; i++)
            sut.Update(new Vector2(200, 200));

        sut.Hover(0).Should().Be(0f);
    }

    [Theory]
    [InlineData(-1)]   // before the first row
    [InlineData(99)]   // past the last row
    public void Hover_IsZero_ForRowsThatDoNotExist(int index)
    {
        List().Hover(index).Should().Be(0f);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Scrollbar geometry
    // --------------------------------------------------------------------------

    [Fact]
    public void ThumbHeight_IsTheTrackInsetAtBothEnds_WhenNothingIsHidden()
    {
        MenuList sut = List(rowCount: VisibleRows);

        sut.ThumbHeight.Should().Be(sut.Height - 2 * MenuList.ThumbInset);
        sut.ThumbY.Should().Be(FirstRowY + MenuList.ThumbInset);
    }

    [Fact]
    public void ThumbHeight_ShrinksWithHowMuchOfTheListIsHidden()
    {
        MenuList sut = List();

        // half the rows are hidden, so the thumb is half of the (inset) track
        sut.ThumbHeight.Should().Be((sut.Height - 2 * MenuList.ThumbInset) / 2);
    }

    [Fact]
    public void ThumbHeight_StaysVisible_ForAVeryLongList()
    {
        MenuList sut = List(rowCount: 100);

        sut.ThumbHeight.Should().BeGreaterThan(0);
    }

    [Fact]
    public void ThumbY_SlidesToTheBottom_AtTheEndOfTheList()
    {
        MenuList sut = List();

        sut.ScrollBy(sut.MaxScrollOffset);

        (sut.ThumbY + sut.ThumbHeight).Should().Be(sut.FirstRowY + sut.Height - MenuList.ThumbInset);
    }

    [Fact]
    public void Thumb_StaysInsideTheTrack_AtEveryScrollOffset()
    {
        MenuList sut = List();

        for (int offset = 0; offset <= sut.MaxScrollOffset; offset++)
        {
            sut.ThumbY.Should().BeGreaterThanOrEqualTo(sut.FirstRowY + MenuList.ThumbInset);
            (sut.ThumbY + sut.ThumbHeight).Should()
                .BeLessThanOrEqualTo(sut.FirstRowY + sut.Height - MenuList.ThumbInset);

            sut.ScrollBy(1);
        }
    }

    [Fact]
    public void ScrollBarX_SitsJustRightOfTheRows()
    {
        MenuList sut = List();

        sut.ScrollBarX.Should().Be(X + Width + MenuList.ScrollBarGap);
    }

    // --------------------------------------------------------------------------
    #endregion
}
