using CSharpCraft.MenuShared;
using CSharpCraft.Network;
using Microsoft.Xna.Framework;
using PSharp8.Graphics;
using PSharp8.Input;

namespace CSharpCraft.RoomScenes;

internal sealed class RoomBrowserMenu
{
    private readonly IRoomDirectory _directory;
    private readonly Action<RoomListing> _onJoinRoom;
    private readonly MenuButtonGroup _buttons;
    private readonly MenuList _list;

    private IReadOnlyList<RoomListing> _listings = [];
    private string? _message;
    private Vector2 _cursor = new(-1f, -1f);
    private bool _pressed;
    private int _lastWheelValue;

    internal RoomBrowserMenu(
        IRoomDirectory directory,
        Action<RoomListing> onJoinRoom,
        Action onBack,
        Action onJoinHiddenRoom,
        Action onCreateRoom)
    {
        _directory = directory ?? throw new ArgumentNullException(nameof(directory));
        _onJoinRoom = onJoinRoom ?? throw new ArgumentNullException(nameof(onJoinRoom));

        _buttons = new MenuButtonGroup([
            RoomBrowserDefs.Back(onBack ?? throw new ArgumentNullException(nameof(onBack))),
            RoomBrowserDefs.JoinHiddenRoom(
                onJoinHiddenRoom ?? throw new ArgumentNullException(nameof(onJoinHiddenRoom))),
            RoomBrowserDefs.CreateRoom(onCreateRoom ?? throw new ArgumentNullException(nameof(onCreateRoom))),
        ]);

        _list = new MenuList(0, RoomBrowserDefs.ListX, RoomBrowserDefs.FirstRowY,
            RoomBrowserDefs.ListWidth, RoomBrowserDefs.RowHeight, RoomBrowserDefs.VisibleRows);
    }

    internal void ShowMessage(string message)
        => _message = message ?? throw new ArgumentNullException(nameof(message));

    internal void Update()
    {
        ReadPointer();

        // Read straight from the directory: rooms come and go while the player is looking at the list,
        // and the answer to the request made on entry lands a frame or two after the screen opens.
        _listings = RoomListing.From(_directory.Listings);
        _list.RowCount = _listings.Count;

        MenuButtonDef? activated = _buttons.Update(_cursor, _pressed);
        _list.Update(_cursor);
        ScrollWithWheel();

        // A button took this click already if the cursor was over one.
        if (activated is null && _pressed) ActivateHoveredRow();
    }

    internal void Draw()
    {
        Pico8.Cls(PicoColor._17DarkerBlue);

        DrawHeader();
        DrawListings();

        if (_message is { } message)
            MenuChrome.Centered(message, RoomBrowserDefs.MessageY, PicoColor._08Red);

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

    private void ActivateHoveredRow()
    {
        int row = _list.ClickRow(_cursor);
        if (row < 0 || row >= _listings.Count) return;

        _onJoinRoom(_listings[row]);
    }

    /// <summary>
    /// The list has no scrollbar handle to drag - the wheel is how it scrolls, and only while the
    /// cursor is over it so the wheel stays free for anything else on screen.
    /// </summary>
    private void ScrollWithWheel()
    {
        int wheel = Pico8.MouseState().ScrollWheelValue;
        int delta = wheel - _lastWheelValue;
        _lastWheelValue = wheel;

        if (delta == 0 || !_list.Contains(_cursor)) return;

        _list.ScrollBy(delta > 0 ? -1 : 1);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Drawing
    // --------------------------------------------------------------------------

    private void DrawHeader()
    {
        MenuSprites.DrawTinted(RoomArrows.HeaderUp, RoomBrowserDefs.HeaderArrowX,
            RoomBrowserDefs.HeaderArrowY, PicoColor._06LightGrey);

        MenuChrome.Centered(RoomBrowserDefs.Title, RoomBrowserDefs.TitleY, PicoColor._07White);
    }

    private void DrawListings()
    {
        MenuListDrawer.Draw(_list, RoomSpriteAtlas.ListStyle, DrawListing);

        if (Placeholder() is { } placeholder)
        {
            MenuChrome.Centered(placeholder, RoomBrowserDefs.FirstRowY + RoomBrowserDefs.RowTextY,
                PicoColor._06LightGrey, RoomBrowserDefs.ListX, RoomBrowserDefs.ListWidth);
        }
    }

    /// <summary>
    /// What an empty list means, or null while it is simply still arriving. An empty list and a list
    /// that could not be fetched look identical on screen, and only one of them is the player's fault.
    /// </summary>
    private string? Placeholder() => _directory.Status switch
    {
        RoomDirectoryStatus.NotConfigured or RoomDirectoryStatus.Failed => "room list unavailable",
        RoomDirectoryStatus.Connected when _listings.Count == 0 => "no rooms found",
        _ => null,
    };

    private void DrawListing(MenuRowContext row)
    {
        RoomListing listing = _listings[row.Index];
        Color text = row.Style.TextColor(row.Hover);

        MenuSprites.DrawPair(RoomSpriteAtlas.RowPerson,
            row.X + RoomBrowserDefs.RowPersonX, row.Y + RoomBrowserDefs.RowPersonY, row.Hover);

        Pico8.Print(listing.Name, row.X + RoomBrowserDefs.RowNameX, row.Y + RoomBrowserDefs.RowTextY, text);

        if (listing.RequiresCode)
            MenuSprites.DrawPair(RoomSpriteAtlas.Lock,
                row.X + RoomBrowserDefs.RowLockX, row.Y + RoomBrowserDefs.RowLockY, row.Hover);

        Pico8.Print(RoomDisplay.PlayerCount(listing.PlayerCount, listing.MaxPlayers),
            row.X + RoomBrowserDefs.RowCountX, row.Y + RoomBrowserDefs.RowTextY, text);
    }

    // --------------------------------------------------------------------------
    #endregion
}
