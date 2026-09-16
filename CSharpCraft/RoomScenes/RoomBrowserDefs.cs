using CSharpCraft.MenuShared;
using PSharp8.Graphics;

namespace CSharpCraft.RoomScenes;

internal static class RoomBrowserDefs
{
    internal const string Title = "public rooms";

    // back icon and arrow
    internal const int HeaderArrowX = 68;
    internal const int HeaderArrowY = 3;
    internal const int HeaderIconX = 63;
    internal const int HeaderIconY = 8;
    internal const int TitleY = 29;

    // room list 
    internal const int ListX = 11;
    internal const int ListWidth = 119;
    internal const int FirstRowY = 42;
    internal const int RowHeight = 9;
    internal const int VisibleRows = 7;

    // row contents
    internal const int RowNameX = 2;
    internal const int RowTextY = 3;
    internal const int RowLockX = 75;
    internal const int RowLockY = 3;
    internal const int RowPersonX = 89;
    internal const int RowPersonY = 3;
    internal const int RowCountX = 95;

    internal const int MessageY = 107;
    internal const int DividerY = 114;
    internal const int DividerMargin = 6;

    // bottom buttons
    internal const int JoinLabelX = 20;
    internal const int JoinLabelY = 114;
    internal const int JoinIconX = 46;
    internal const int JoinIconY = 117;
    internal const int CreateIconX = 79;
    internal const int CreateIconY = 116;
    internal const int CreateLabelX = 98;
    internal const int CreateLabelY = 114;

    internal static MenuButtonDef Back(Action onBack) => new(
        Icon: RoomSpriteAtlas.BrowserBack,
        DestX: HeaderIconX,
        DestY: HeaderIconY,
        Action: onBack);

    internal static MenuButtonDef JoinHiddenRoom(Action onJoinHiddenRoom) => new(
        Icon: RoomSpriteAtlas.JoinRoom,
        DestX: JoinIconX,
        DestY: JoinIconY,
        Label: " join\nhidden\n room",
        LabelX: JoinLabelX,
        LabelY: JoinLabelY,
        LabelCol: (int)PicoColor._04Brown,
        Action: onJoinHiddenRoom);

    internal static MenuButtonDef CreateRoom(Action onCreateRoom) => new(
        Icon: RoomSpriteAtlas.CreateRoom,
        DestX: CreateIconX,
        DestY: CreateIconY,
        Label: "create\ncustom\n room",
        LabelX: CreateLabelX,
        LabelY: CreateLabelY,
        LabelCol: (int)PicoColor._04Brown,
        Action: onCreateRoom);
}
