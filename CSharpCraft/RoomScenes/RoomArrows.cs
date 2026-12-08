using CSharpCraft.MenuShared;

namespace CSharpCraft.RoomScenes;

internal static class RoomArrows {
    private static readonly MenuSprite Source = new(55, 46, 3, 5);
    internal static readonly MenuSprite HeaderUp = Source;
    internal static readonly MenuSprite ScrollUp = Source;
    internal static readonly MenuSprite ScrollDown = Source.FlippedY();
    internal static readonly MenuSprite RowCursor = Source.FlippedX();
}
