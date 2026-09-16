using CSharpCraft.MenuShared;

namespace CSharpCraft.RoomScenes;

internal static class RoomLobbyDefs
{
    // header
    internal const int NameY = 9;
    internal const int CodeY = 19;
    internal const int CodeLockX = 56;
    internal const int CodeLockY = 19;
    internal const int CodeTextX = 63;

    // list
    internal const int ListX = 11;
    internal const int ListWidth = 119;
    internal const int FirstRowY = 30;
    internal const int RowHeight = 9;
    internal const int VisibleRows = 9;

    // rows
    internal const int RowCursorX = -5;
    internal const int RowCursorY = 2;
    internal const int RowRoleX = 2;
    internal const int RowRoleY = 2;
    internal const int RowNameX = 13;
    internal const int RowTextY = 2;
    internal const int RowTickX = 80;
    internal const int RowTickY = 2;
    internal const int RowAdminX = 92;
    internal const int RowAdminY = 2;
    internal const int RowOwnerX = 100;
    internal const int RowOwnerY = 3;
    internal const int RowNetworkX = 108;
    internal const int RowNetworkY = 2;

    // bottom
    internal const int StatusY = 112;
    internal const int LeaveX = 38;
    internal const int LeaveY = 119;
    internal const int SettingsX = 63;
    internal const int SettingsY = 118;
    internal const int ReadyX = 90;
    internal const int ReadyY = 119;

    internal static MenuButtonDef CodeLock(Action onToggleCode) => new(
        Icon: RoomSpriteAtlas.Lock,
        DestX: CodeLockX,
        DestY: CodeLockY,
        Action: onToggleCode);

    internal static MenuButtonDef Leave(Action onLeave) => new(
        Icon: RoomSpriteAtlas.LeaveRoom,
        DestX: LeaveX,
        DestY: LeaveY,
        Action: onLeave);

    internal static MenuButtonDef Settings(Action onOpenSettings) => new(
        Icon: RoomSpriteAtlas.RoomSettings,
        DestX: SettingsX,
        DestY: SettingsY,
        Action: onOpenSettings);

    internal static MenuButtonDef Ready(Action onToggleReady) => new(
        Icon: RoomSpriteAtlas.ReadyUp,
        DestX: ReadyX,
        DestY: ReadyY,
        Action: onToggleReady);
}
