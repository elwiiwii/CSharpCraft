using Microsoft.Xna.Framework;

namespace CSharpCraft.MenuShared;

internal sealed class MenuButton
{
    internal MenuButton(MenuButtonDef def)
        => Def = def ?? throw new ArgumentNullException(nameof(def));

    internal MenuButtonDef Def { get; }

    internal float Hover { get; private set; }

    internal float Depth(Vector2 cursor)
        => MenuButtonGeometry.SignedDistanceToRoundedHull(cursor, Def.HullVertices, MenuPalette.HoverRadius);

    internal void Update(bool hovered)
    {
        if (!Def.IsEnabled)
        {
            Hover = 0f;
            return;
        }

        Hover = Math.Clamp(Hover + (hovered ? MenuPalette.HoverStep : -MenuPalette.HoverStep), 0f, 1f);
    }

    internal void Draw()
    {
        if (Def.IsEnabled)
        {
            MenuSprites.DrawPair(Def.Icon, Def.DestX, Def.DestY, Hover);
            DrawLabel(MenuPalette.Label(Def.LabelCol, Hover));
            return;
        }

        MenuSprites.Draw(Def.Icon.Mono, Def.DestX, Def.DestY);
        DrawLabel(MenuPalette.White);
        MenuSprites.DrawDimmed(Def.Icon.Mono, Def.DestX, Def.DestY);
        DrawLabel(MenuPalette.DisabledText);
    }

    private void DrawLabel(Color color)
    {
        for (int i = 0; i < Def.Lines.Count; i++)
            Pico8.Print(Def.Lines[i], Def.LabelX, Def.LabelY + (i * MenuPalette.LabelLineSpacing), color);
    }
}
