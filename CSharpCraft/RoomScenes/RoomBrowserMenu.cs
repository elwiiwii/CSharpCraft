using CSharpCraft.MenuShared;
using Microsoft.Xna.Framework;
using PSharp8.Graphics;
using PSharp8.Input;

namespace CSharpCraft.RoomScenes;

internal sealed class RoomBrowserMenu
{
    private readonly IReadOnlyList<RoomListing> _listings;
    private readonly MenuButtonGroup _buttons;
    private readonly MenuList _list;

    private string? _message;
    private Vector2 _cursor = new(-1f, -1f);
    private bool _pressed;
    private int _lastWheelValue;

    internal RoomBrowserMenu(
        IReadOnlyList<RoomListing> listings,
        Action onBack,
        Action onJoinHiddenRoom,
        Action onCreateRoom)
    {
        ArgumentNullException.ThrowIfNull(listings);

        _listings = listings;
        _buttons = new MenuButtonGroup([
            RoomBrowserDefs.Back(onBack ?? throw new ArgumentNullException(nameof(onBack))),
            RoomBrowserDefs.JoinHiddenRoom(
                onJoinHiddenRoom ?? throw new ArgumentNullException(nameof(onJoinHiddenRoom))),
            RoomBrowserDefs.CreateRoom(onCreateRoom ?? throw new ArgumentNullException(nameof(onCreateRoom))),
        ]);

        _list = new MenuList(listings.Count, RoomBrowserDefs.ListX, RoomBrowserDefs.FirstRowY,
            RoomBrowserDefs.ListWidth, RoomBrowserDefs.RowHeight, RoomBrowserDefs.VisibleRows);
    }

    internal void ShowMessage(string message)
        => _message = message ?? throw new ArgumentNullException(nameof(message));

    internal void Update()
    {
        ReadPointer();

        _buttons.Update(_cursor, _pressed);

        _list.RowCount = _listings.Count;
        _list.Update(_cursor);
        ScrollWithWheel();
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
    }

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
