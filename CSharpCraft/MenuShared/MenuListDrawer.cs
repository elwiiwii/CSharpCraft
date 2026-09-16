namespace CSharpCraft.MenuShared;

internal static class MenuListDrawer
{
    internal static void Draw(MenuList list, MenuListStyle style, Action<MenuRowContext> drawRow)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(drawRow);

        for (int slot = 0; slot < list.VisibleRows; slot++)
        {
            int index = list.ScrollOffset + slot;
            MenuListRowStyle band = style.Band(index);
            int y = list.RowY(index);

            Pico8.Rectfill(list.X, y, list.X + list.Width - 1, y + list.RowHeight - 1, band.Background);

            if (index < list.RowCount)
                drawRow(new MenuRowContext(index, list.X, y, band, list.Hover(index)));
        }

        //if (list.HasOverflow) 
        DrawScrollBar(list, style);
    }

    private static void DrawScrollBar(MenuList list, MenuListStyle style)
    {
        int x = list.ScrollBarX;
        int top = list.FirstRowY;
        int bottom = (top + list.Height) - 1;

        Pico8.Rectfill(x - 1, top, x + MenuList.ScrollBarWidth, bottom, style.FirstBand.Background);

        Pico8.Rectfill(x + ((MenuList.ScrollBarWidth - 1) / 2), top + 1,
            x + ((MenuList.ScrollBarWidth - 1) / 2), bottom - 1, style.ScrollBar);

        Pico8.Rectfill(x, list.ThumbY, x + MenuList.ScrollBarWidth - 1, list.ThumbY + list.ThumbHeight - 1,
            style.ScrollBar);
    }
}
