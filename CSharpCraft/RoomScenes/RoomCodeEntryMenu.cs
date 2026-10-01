using CSharpCraft.MenuShared;
using CSharpCraft.Network;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PSharp8.Graphics;
using PSharp8.Input;

namespace CSharpCraft.RoomScenes;

internal sealed class RoomCodeEntryMenu
{
    private readonly MenuButtonGroup _buttons;
    private readonly TextInputModel _code = new(NetworkConfig.RoomCodeLength, AcceptCodeChar);
    private readonly Action<string> _onJoinRoom;
    private readonly Action _onBack;

    private Keys[] _previousKeys = [];
    private Vector2 _cursor = new(-1f, -1f);
    private string? _message;

    internal RoomCodeEntryMenu(Action<string> onJoinRoom, Action onBack)
    {
        _onJoinRoom = onJoinRoom ?? throw new ArgumentNullException(nameof(onJoinRoom));
        _onBack = onBack ?? throw new ArgumentNullException(nameof(onBack));

        _buttons = new MenuButtonGroup([RoomCodeEntryDefs.JoinRoom(Join), RoomCodeEntryDefs.Back(Back)]);
    }

    internal void ShowMessage(string message)
        => _message = message ?? throw new ArgumentNullException(nameof(message));

    internal static char? AcceptCodeChar(char typed)
    {
        char lower = char.ToLowerInvariant(typed);

        return RoomCodes.IsAllowedCharacter(lower) ? lower : null;
    }

    internal void Update()
    {
        ReadPointer();
        _buttons.Update(_cursor, Pico8.MouseState().LeftButton == InputState.Press);
        TypeKeys();
    }

    internal void Draw()
    {
        Pico8.Cls(PicoColor._17DarkerBlue);

        MenuSprites.DrawTinted(RoomArrows.HeaderUp, RoomCodeEntryDefs.HeaderArrowX,
            RoomCodeEntryDefs.HeaderArrowY, PicoColor._06LightGrey);

        TextInputDrawer.Draw(_code, RoomCodeEntryDefs.CodeBox);

        if (_message is { } message)
            MenuChrome.Centered(message, RoomCodeEntryDefs.MessageY, PicoColor._08Red);

        _buttons.Draw();
    }

    // --------------------------------------------------------------------------
    #region Input
    // --------------------------------------------------------------------------

    private void ReadPointer()
    {
        PicoMouseState mouse = Pico8.MouseState();
        _cursor = new Vector2(mouse.ScenePosition.X, mouse.ScenePosition.Y);
    }

    private void TypeKeys()
    {
        Keys[] pressed = Keyboard.GetState().GetPressedKeys();

        foreach (Keys key in pressed)
        {
            if (Array.IndexOf(_previousKeys, key) >= 0) continue;

            switch (key)
            {
                case Keys.Escape:
                    _previousKeys = pressed;
                    Back();
                    return;

                case Keys.Enter:
                    _previousKeys = pressed;
                    Join();
                    return;

                case Keys.Back:
                    _code.Backspace();
                    _message = null;
                    break;

                default:
                    if (KeyboardChars.CharFor(key) is { } typed && _code.Append(typed))
                        _message = null;
                    break;
            }
        }

        _previousKeys = pressed;
    }

    private void Join()
    {
        if (!_code.IsComplete)
        {
            ShowMessage("incomplete room code");
            return;
        }

        _onJoinRoom(_code.Text);
    }

    private void Back() => _onBack();

    // --------------------------------------------------------------------------
    #endregion
}
