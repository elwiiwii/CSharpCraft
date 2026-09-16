using Microsoft.Xna.Framework;

namespace CSharpCraft.MenuShared;

internal sealed class MenuButtonGroup
{
    private readonly MenuButton[] _buttons;

    internal MenuButtonGroup(IReadOnlyList<MenuButtonDef> defs)
    {
        ArgumentNullException.ThrowIfNull(defs);

        _buttons = [.. defs.Select(def => new MenuButton(def))];
    }

    internal IReadOnlyList<MenuButton> Buttons => _buttons;

    internal int HoveredIndex { get; private set; } = -1;

    internal MenuButtonDef? Update(Vector2 cursor, bool pressed)
    {
        HoveredIndex = FindDeepest(cursor);

        for (int i = 0; i < _buttons.Length; i++)
            _buttons[i].Update(i == HoveredIndex);

        if (!pressed || HoveredIndex < 0) return null;

        MenuButtonDef activated = _buttons[HoveredIndex].Def;
        activated.Action?.Invoke();

        return activated;
    }

    internal void Draw()
    {
        foreach (MenuButton button in _buttons)
            button.Draw();
    }

    private int FindDeepest(Vector2 cursor)
    {
        int bestIndex = -1;
        float bestDepth = 0f;

        for (int i = 0; i < _buttons.Length; i++)
        {
            if (!_buttons[i].Def.IsEnabled) continue;

            float depth = _buttons[i].Depth(cursor);
            if (depth <= bestDepth) continue;

            bestDepth = depth;
            bestIndex = i;
        }

        return bestIndex;
    }
}
