namespace CSharpCraft.MenuShared;

internal static class TextInputDrawer
{
    private const int TitleStripHeight = 8;

    internal static void Draw(TextInputModel model, TextInputStyle style)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(style);

        int right = style.X + style.Width - 1;
        int bottom = style.Y + style.Height - 1;

        Pico8.Rectfill(style.X, style.Y, right, bottom, style.Border);
        Pico8.Rectfill(style.X + 1, style.Y + 8, right - 1, bottom - 1, style.Fill);

        int contentTop = style.Y;
        if (style.Title.Length > 0)
        {
            DrawTitleStrip(style, right);
            contentTop += TitleStripHeight;
        }

        DrawCells(model, style, contentTop, bottom);
    }

    private static void DrawTitleStrip(TextInputStyle style, int right)
    {
        int stripBottom = style.Y + TitleStripHeight;

        Pico8.Rectfill(style.X + 1, style.Y + 1, right - 1, stripBottom, style.Border);
        MenuChrome.Centered(style.Title, style.Y + 2, style.Text, style.X, style.Width);
    }

    private static void DrawCells(TextInputModel model, TextInputStyle style, int contentTop, int bottom)
    {
        int rowWidth = model.MaxLength * style.CellSpacing;
        int startX = style.X + 1 + (int)Math.Ceiling((style.Width - rowWidth) / 2.0);
        int rowY = contentTop + (((bottom - contentTop) - MenuChrome.CharHeight) / 2);

        for (int i = 0; i < model.MaxLength; i++)
        {
            bool typed = i < model.Text.Length;
            char glyph = typed ? model.Text[i] : style.Placeholder;

            Pico8.Print(glyph.ToString(), startX + (i * style.CellSpacing), rowY,
                typed ? style.Text : style.Muted);
        }
    }
}
