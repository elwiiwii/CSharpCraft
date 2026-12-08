using PSharp8.Graphics;

namespace CSharpCraft.MenuShared;

// todo move this stuff to Pico8 facade

internal static class MenuChrome {
    internal const int ScreenWidth = 141;
    internal const int ScreenHeight = 141;

    internal const int CharWidth = 4;
    internal const int CharHeight = 6;

    internal static void Centered(string text, int y, PicoColor color)
        => Pico8.Print(text, CenteredX(text), y, color);

    internal static void Centered(string text, int y, PicoColor color, int x, int width)
        => Pico8.Print(text, x + Math.Ceiling((width - TextWidth(text)) / 2.0), y, color);

    internal static int CenteredX(string text) => (ScreenWidth - TextWidth(text)) / 2;

    internal static int TextWidth(string text) => text.Length * CharWidth;
}
