using CSharpCraft.MenuShared;
using CSharpCraft.PcraftScenes;

namespace CSharpCraft.Settings.Menu;

internal static class SettingsMenuDefs {
    internal static readonly MenuButtonDef[] All =
    [
        // return to main menu
        new(Icon: MenuSpritePair.SameSize(60, 34, 74, 34, 14, 14),
            DestX: 63, DestY: 12,
            Action: () => Pico8.ScheduleScene(() => new MainScene())),
    ];
}
