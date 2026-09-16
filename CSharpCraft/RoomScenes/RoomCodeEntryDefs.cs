using CSharpCraft.MenuShared;
using PSharp8.Graphics;

namespace CSharpCraft.RoomScenes;

internal static class RoomCodeEntryDefs
{
    internal const int HeaderArrowX = 68;
    internal const int HeaderArrowY = 14;
    internal const int HeaderIconX = 63;
    internal const int HeaderIconY = 21;

    internal static readonly TextInputStyle CodeBox = new(
        X: 47,
        Y: 56,
        Width: 47,
        Height: 25,
        Title: "room code",
        CellSpacing: 6);

    internal const int JoinIconX = 54;
    internal const int JoinIconY = 102;
    internal const int JoinLabelX = 72;
    internal const int JoinLabelY = 103;

    internal const int MessageY = 87;

    internal static MenuButtonDef Back(Action onBack) => new(
        Icon: RoomSpriteAtlas.CodeBack,
        DestX: HeaderIconX,
        DestY: HeaderIconY,
        Action: onBack);

    internal static MenuButtonDef JoinRoom(Action onJoinRoom) => new(
        Icon: RoomSpriteAtlas.JoinRoom,
        DestX: JoinIconX,
        DestY: JoinIconY,
        Label: "join\nroom",
        LabelX: JoinLabelX,
        LabelY: JoinLabelY,
        LabelCol: (int)PicoColor._04Brown,
        Action: onJoinRoom);
}
