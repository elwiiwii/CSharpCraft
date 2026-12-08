using Microsoft.Xna.Framework;
using PSharp8.Graphics;

namespace CSharpCraft.MenuShared;

internal readonly record struct MenuListRowStyle(PicoColor Background, PicoColor Text, PicoColor HoverText) {
    internal Color TextColor(float hover) => MenuPalette.Blend(Text, HoverText, hover);
}
