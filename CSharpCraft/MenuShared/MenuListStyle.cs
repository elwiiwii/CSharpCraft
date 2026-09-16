using PSharp8.Graphics;

namespace CSharpCraft.MenuShared;

internal sealed record MenuListStyle(
    MenuListRowStyle FirstBand,
    MenuListRowStyle SecondBand,
    PicoColor ScrollBar,
    MenuSprite ScrollUpArrow,
    MenuSprite ScrollDownArrow)
{
    internal MenuListRowStyle Band(int index) => index % 2 == 0 ? FirstBand : SecondBand;
}
