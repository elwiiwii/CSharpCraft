using Microsoft.Xna.Framework;
using PSharp8.Graphics;
using PSharp8.Input;

namespace CSharpCraft.MenuShared;

internal sealed class SpriteMenu
{
    private readonly MenuButtonGroup _buttons;

    internal SpriteMenu(IReadOnlyList<MenuButtonDef> defs) => _buttons = new MenuButtonGroup(defs);

    internal void Update()
    {
        PicoMouseState mouse = Pico8.MouseState();

        _buttons.Update(
            new Vector2(mouse.ScenePosition.X, mouse.ScenePosition.Y),
            mouse.LeftButton == InputState.Press);
    }

    internal void Draw()
    {
        Pico8.Cls(PicoColor._17DarkerBlue);
        _buttons.Draw();
    }
}
