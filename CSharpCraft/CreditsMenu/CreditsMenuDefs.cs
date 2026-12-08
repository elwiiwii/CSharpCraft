using CSharpCraft.MenuShared;
using CSharpCraft.PcraftScenes;

namespace CSharpCraft.CreditsMenu;

internal static class CreditsMenuDefs {
    internal static readonly MenuButtonDef[] All =
    [
        // return to main menu
        new(Icon: MenuSpritePair.SameSize(54, 65, 68, 65, 14, 11),
            DestX: 63, DestY: 12,
            Action: () => Pico8.ScheduleScene(() => new MainScene())),
    ];
}
