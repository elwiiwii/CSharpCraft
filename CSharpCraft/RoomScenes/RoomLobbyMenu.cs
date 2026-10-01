using CSharpCraft.MenuShared;
using CSharpCraft.Network;
using Microsoft.Xna.Framework;
using PSharp8.Graphics;
using PSharp8.Input;

namespace CSharpCraft.RoomScenes;

internal sealed class RoomLobbyMenu
{
    private readonly RoomNetworkManager _network;
    private readonly MenuButtonGroup _buttons;
    private readonly MenuList _roster;
    private readonly Action _onLeave;

    private IReadOnlyList<RosterRow> _rows = [];
    private bool _codeRevealed;
    private Vector2 _cursor = new(-1f, -1f);
    private bool _pressed;
    private int _lastWheelValue;

    internal RoomLobbyMenu(RoomNetworkManager network, Action onLeave)
    {
        _network = network ?? throw new ArgumentNullException(nameof(network));
        _onLeave = onLeave ?? throw new ArgumentNullException(nameof(onLeave));

        _buttons = new MenuButtonGroup([
            RoomLobbyDefs.Leave(Leave),
            RoomLobbyDefs.Settings(OpenSettings),
            RoomLobbyDefs.Ready(ToggleReady),
            RoomLobbyDefs.CodeLock(ToggleCodeRevealed),
        ]);

        _roster = new MenuList(0, RoomLobbyDefs.ListX, RoomLobbyDefs.FirstRowY, RoomLobbyDefs.ListWidth,
            RoomLobbyDefs.RowHeight, RoomLobbyDefs.VisibleRows);
    }

    internal void Update()
    {
        ReadPointer();

        _rows = RoomRoster.Describe(_network.Players, _network.LocalPlayerNumber);
        _roster.RowCount = _rows.Count;

        _buttons.Update(_cursor, _pressed);
        _roster.Update(_cursor);
        ScrollWithWheel();
    }

    internal void Draw()
    {
        Pico8.Cls(PicoColor._17DarkerBlue);

        DrawHeader();
        DrawRoster();

        _buttons.Draw();
    }

    // --------------------------------------------------------------------------
    #region Input
    // --------------------------------------------------------------------------

    private void ReadPointer()
    {
        PicoMouseState mouse = Pico8.MouseState();
        _cursor = new Vector2(mouse.ScenePosition.X, mouse.ScenePosition.Y);
        _pressed = mouse.LeftButton == InputState.Press;
    }

    private void ScrollWithWheel()
    {
        int wheel = Pico8.MouseState().ScrollWheelValue;
        int delta = wheel - _lastWheelValue;
        _lastWheelValue = wheel;

        if (delta == 0 || !_roster.Contains(_cursor)) return;

        _roster.ScrollBy(delta > 0 ? -1 : 1);
    }

    private void ToggleCodeRevealed() => _codeRevealed = !_codeRevealed;

    private static void OpenSettings()
    {
    }

    private void ToggleReady() => _network.SetReady(!LocalIsReady);

    private void Leave() => _onLeave();

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Drawing
    // --------------------------------------------------------------------------

    private bool LocalIsReady
        => _network.Players.Any(slot => slot.Number == _network.LocalPlayerNumber && slot.IsReady);

    private void DrawHeader()
    {
        MenuChrome.Centered(_network.RoomName ?? RoomDisplay.RoomName, RoomLobbyDefs.NameY,
            PicoColor._07White);

        string code = _network.RoomCode ?? RoomDisplay.HiddenCode(NetworkConfig.RoomCodeLength);
        string shown = _codeRevealed ? code : RoomDisplay.HiddenCode(code.Length);

        Pico8.Print(shown, RoomLobbyDefs.CodeTextX, RoomLobbyDefs.CodeY,
            _codeRevealed ? PicoColor._10Yellow : PicoColor._06LightGrey);

        if (StatusLine() is { } status)
            MenuChrome.Centered(status.Text, RoomLobbyDefs.StatusY, status.Color);
    }

    internal (string Text, PicoColor Color)? StatusLine()
    {
        // A host with no working listing is hosting a room nobody can find, and there is no fallback:
        // joining is done by looking the code up, so it has to say so. Only the settled failures are
        // reported - while the first publish is still in flight the lobby stays quiet rather than
        // flashing a warning that is about to be untrue.
        if (_network.IsHost && (NotListed || _network.Directory.PublishRejected))
            return ("room is not listed", PicoColor._10Yellow);

        return _network.Status switch
        {
            RoomNetworkStatus.Connecting => ("joining room...", PicoColor._06LightGrey),
            RoomNetworkStatus.Failed => (_network.FailureReason ?? "connection failed", PicoColor._08Red),
            RoomNetworkStatus.Closed => ("host disconnected", PicoColor._08Red),
            _ => null,
        };
    }

    private bool NotListed => _network.Directory.Status is RoomDirectoryStatus.NotConfigured
        or RoomDirectoryStatus.Failed;

    private void DrawRoster()
    {
        MenuListDrawer.Draw(_roster, RoomSpriteAtlas.ListStyle, DrawPlayer);

        if (_rows.Count == 0)
            MenuChrome.Centered("waiting for players...", RoomLobbyDefs.FirstRowY + RoomLobbyDefs.RowTextY,
                PicoColor._06LightGrey, RoomLobbyDefs.ListX, RoomLobbyDefs.ListWidth);
    }

    private void DrawPlayer(MenuRowContext row) => DrawPlayerRow(row, _rows[row.Index]);

    internal static void DrawPlayerRow(MenuRowContext row, RosterRow player)
    {
        if (player.IsSelf)
            MenuSprites.DrawTinted(RoomArrows.RowCursor,
                row.X + RoomLobbyDefs.RowCursorX, row.Y + RoomLobbyDefs.RowCursorY, PicoColor._10Yellow);

        MenuSprites.Draw(player.IsSpectator ? RoomSpriteAtlas.Spectator : RoomSpriteAtlas.Player,
            row.X + RoomLobbyDefs.RowRoleX, row.Y + RoomLobbyDefs.RowRoleY);

        Pico8.Print(player.Name, row.X + RoomLobbyDefs.RowNameX, row.Y + RoomLobbyDefs.RowTextY,
            row.Style.TextColor(row.Hover));

        if (player.IsReady)
            MenuSprites.DrawTinted(RoomSpriteAtlas.ReadyTick,
                row.X + RoomLobbyDefs.RowTickX, row.Y + RoomLobbyDefs.RowTickY, PicoColor._11Green);

        if (player.IsAdmin)
            MenuSprites.Draw(RoomSpriteAtlas.Admin, row.X + RoomLobbyDefs.RowAdminX, row.Y + RoomLobbyDefs.RowAdminY);

        if (player.IsCreator)
            MenuSprites.Draw(RoomSpriteAtlas.Owner, row.X + RoomLobbyDefs.RowOwnerX, row.Y + RoomLobbyDefs.RowOwnerY);

        if (player.IsHost)
            MenuSprites.Draw(RoomSpriteAtlas.Network, row.X + RoomLobbyDefs.RowNetworkX, row.Y + RoomLobbyDefs.RowNetworkY);
    }

    // --------------------------------------------------------------------------
    #endregion
}
