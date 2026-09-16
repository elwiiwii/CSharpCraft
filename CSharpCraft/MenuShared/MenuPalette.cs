using Microsoft.Xna.Framework;
using PSharp8.Graphics;

namespace CSharpCraft.MenuShared;

internal static class MenuPalette
{
    internal const int WhiteIndex = 7;
    internal const float HoverStep = 1f / 12f;
    internal const float HoverRadius = 4f;
    internal const int LabelLineSpacing = 7;
    internal static readonly Color Dim = new(0x11, 0x1D, 0x35);
    internal static readonly Color White = new(0xFF, 0xF1, 0xE8);
    internal static readonly Color DisabledText = Color.Lerp(White, Dim, 200f / 255f);
    private static readonly Color[] Palette = [.. Pico8.BasePalette.Keys];
    internal static Color FromIndex(int index) => Palette[index];
    internal static Color Label(int index, float t) => Color.Lerp(FromIndex(WhiteIndex), FromIndex(index), t);
    internal static Color Blend(PicoColor from, PicoColor to, float t)
        => Color.Lerp(FromIndex((int)from), FromIndex((int)to), t);
}
