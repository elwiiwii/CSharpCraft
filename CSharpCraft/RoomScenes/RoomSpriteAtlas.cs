using CSharpCraft.MenuShared;
using PSharp8.Graphics;

namespace CSharpCraft.RoomScenes;

internal static class RoomSpriteAtlas
{
    // --------------------------------------------------------------------------
    #region Level 1 - public room browser
    // --------------------------------------------------------------------------

    internal static readonly MenuSpritePair BrowserBack = MenuSpritePair.SameSize(0, 0, 15, 0, 15, 17);
    internal static readonly MenuSpritePair CreateRoom = MenuSpritePair.SameSize(30, 0, 46, 0, 16, 17);
    internal static readonly MenuSpritePair RowPerson = MenuSpritePair.SameSize(10, 46, 14, 46, 4, 5);

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Level 2 - code entry
    // --------------------------------------------------------------------------

    internal static readonly MenuSpritePair CodeBack = MenuSpritePair.SameSize(0, 17, 15, 17, 15, 14);

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Level 3 - lobby
    // --------------------------------------------------------------------------

    internal static readonly MenuSpritePair LeaveRoom = MenuSpritePair.SameSize(0, 31, 13, 31, 13, 13);
    internal static readonly MenuSpritePair RoomSettings = MenuSpritePair.SameSize(26, 31, 41, 31, 15, 15);
    internal static readonly MenuSpritePair ReadyUp = MenuSpritePair.SameSize(56, 31, 67, 31, 11, 15);
    internal static readonly MenuSprite Player = new(27, 46, 9, 5);
    internal static readonly MenuSprite Spectator = new(18, 46, 9, 5);
    internal static readonly MenuSprite ReadyTick = new(36, 46, 4, 5);
    internal static readonly MenuSprite Admin = new(40, 46, 5, 5);
    internal static readonly MenuSprite Owner = new(45, 46, 5, 3);
    internal static readonly MenuSprite Network = new(50, 46, 5, 5);

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Shared
    // --------------------------------------------------------------------------

    internal static readonly MenuSpritePair JoinRoom = MenuSpritePair.SameSize(30, 17, 44, 17, 14, 14);
    internal static readonly MenuSpritePair Lock = MenuSpritePair.SameSize(0, 46, 5, 46, 5, 5);
    internal static readonly MenuListStyle ListStyle = new(
        FirstBand: new MenuListRowStyle(PicoColor._01DarkBlue, PicoColor._06LightGrey, PicoColor._07White),
        SecondBand: new MenuListRowStyle(PicoColor._17DarkerBlue, PicoColor._13Lavender, PicoColor._06LightGrey),
        ScrollBar: PicoColor._13Lavender,
        ScrollUpArrow: RoomArrows.ScrollUp,
        ScrollDownArrow: RoomArrows.ScrollDown);

    // --------------------------------------------------------------------------
    #endregion
}
