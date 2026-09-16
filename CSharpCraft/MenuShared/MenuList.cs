using Microsoft.Xna.Framework;

namespace CSharpCraft.MenuShared;

internal sealed class MenuList
{
    internal const int ScrollBarGap = -2;
    internal const int ScrollBarWidth = 1;

    private float[] _hover = [];
    private int _rowCount;

    internal MenuList(int rowCount, int x, int firstRowY, int width, int rowHeight, int visibleRows)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(rowCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rowHeight);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(visibleRows);

        X = x;
        FirstRowY = firstRowY;
        Width = width;
        RowHeight = rowHeight;
        VisibleRows = visibleRows;

        RowCount = rowCount; // last: clamps scroll offset to geometry
    }

    internal int X { get; }
    internal int FirstRowY { get; }
    internal int Width { get; }
    internal int RowHeight { get; }
    internal int VisibleRows { get; }

    internal int RowCount
    {
        get => _rowCount;
        set
        {
            _rowCount = value;
            ResizeHover();
            ClampScroll();
        }
    }

    internal int ScrollOffset { get; private set; }
    internal int HoveredIndex { get; private set; } = -1;
    internal int Height => VisibleRows * RowHeight;
    internal int MaxScrollOffset => Math.Max(0, RowCount - VisibleRows);
    internal bool HasOverflow => RowCount > VisibleRows;
    internal int ScrollBarX => X + Width + ScrollBarGap;
    
    internal int ThumbHeight => HasOverflow
        ? Math.Max(1, (Height - 2) * VisibleRows / RowCount)
        : Height - 2;

    internal int ThumbY => !HasOverflow
        ? FirstRowY + 1
        : FirstRowY + 1 + ((Height - ThumbHeight) * ScrollOffset / MaxScrollOffset);

    internal bool Contains(Vector2 cursor)
        => cursor.X >= X
        && cursor.X < ScrollBarX + ScrollBarWidth
        && cursor.Y >= FirstRowY
        && cursor.Y < FirstRowY + Height;

    internal int RowAt(Vector2 cursor)
    {
        if (RowCount == 0 || !Contains(cursor)) return -1;

        int index = ScrollOffset + (int)((cursor.Y - FirstRowY) / RowHeight);

        return index < RowCount ? index : -1;
    }

    internal int RowY(int index) => FirstRowY + ((index - ScrollOffset) * RowHeight);
    internal bool IsVisible(int index) => index >= ScrollOffset && index < ScrollOffset + VisibleRows;
    internal float Hover(int index) => index >= 0 && index < _hover.Length ? _hover[index] : 0f;

    internal void Update(Vector2 cursor)
    {
        HoveredIndex = RowAt(cursor);

        for (int i = 0; i < _hover.Length; i++)
            _hover[i] = Math.Clamp(
                _hover[i] + (i == HoveredIndex ? MenuPalette.HoverStep : -MenuPalette.HoverStep), 0f, 1f);
    }

    internal void ScrollBy(int delta) => ScrollTo(ScrollOffset + delta);
    private void ScrollTo(int offset) => ScrollOffset = Math.Clamp(offset, 0, MaxScrollOffset);
    private void ClampScroll() => ScrollTo(ScrollOffset);

    private void ResizeHover()
    {
        if (_hover.Length == _rowCount) return;

        float[] resized = new float[_rowCount];
        Array.Copy(_hover, resized, Math.Min(_hover.Length, _rowCount));
        _hover = resized;
    }
}
