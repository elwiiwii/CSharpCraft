using CSharpCraft.MenuShared;
using CSharpCraft.PcraftScenes;
using CSharpCraft.RoomScenes;

namespace CSharpCraft.MainMenu;

internal static class MainMenuDefs
{
    internal static readonly MenuButtonDef[] All =
    [
        // ranked
        new(Icon: MenuSpritePair.SameSize(0, 0, 19, 0, 19, 17),
            DestX: 39, DestY: 11,
            Label: "ranked", LabelX: 37, LabelY: 30, LabelCol: 9,
            IsEnabled: false),

        // casual
        new(Icon: MenuSpritePair.SameSize(38, 0, 57, 0, 19, 17),
            DestX: 83, DestY: 11,
            Label: "casual", LabelX: 81, LabelY: 30, LabelCol: 10,
            IsEnabled: false),

        // events
        new(Icon: MenuSpritePair.SameSize(0, 17, 15, 17, 15, 17),
            DestX: 19, DestY: 47,
            Label: "events", LabelX: 15, LabelY: 66, LabelCol: 8,
            IsEnabled: false),

        // temple
        new(Icon: MenuSpritePair.SameSize(30, 17, 53, 17, 23, 17),
            DestX: 59, DestY: 47,
            Label: "temple", LabelX: 59, LabelY: 66, LabelCol: 15,
            IsEnabled: false),

        // speedrun
        new(Icon: MenuSpritePair.SameSize(76, 0, 76, 17, 15, 17),
            DestX: 107, DestY: 47,
            Label: "speedrun", LabelX: 99, LabelY: 66, LabelCol: 22,
            IsEnabled: false),

        // custom
        new(Icon: MenuSpritePair.SameSize(0, 34, 15, 34, 15, 17),
            DestX: 41, DestY: 83,
            Label: "custom", LabelX: 37, LabelY: 102, LabelCol: 29,
            Action: () => Pico8.ScheduleScene(() => new RoomBrowserScene())),

        // practice
        new(Icon: MenuSpritePair.SameSize(30, 34, 45, 34, 15, 17),
            DestX: 85, DestY: 83,
            Label: "practice", LabelX: 77, LabelY: 102, LabelCol: 3,
            IsEnabled: false),
        
        

        // profile
        new(Icon: MenuSpritePair.SameSize(0, 51, 11, 51, 11, 14),
            DestX: 6, DestY: 114,
            IsEnabled: false),

        // statistics
        new(Icon: MenuSpritePair.SameSize(22, 51, 36, 51, 14, 11),
            DestX: 23, DestY: 119,
            IsEnabled: false),

        // search
        new(Icon: MenuSpritePair.SameSize(50, 51, 63, 51, 13, 13),
            DestX: 43, DestY: 121,
            IsEnabled: false),

        // library
        new(Icon: MenuSpritePair.SameSize(0, 65, 17, 65, 17, 13),
            DestX: 62, DestY: 122,
            IsEnabled: false),

        // help
        new(Icon: MenuSpritePair.SameSize(34, 65, 44, 65, 10, 13),
            DestX: 85, DestY: 121,
            IsEnabled: false),

        // credits
        new(Icon: MenuSpritePair.SameSize(54, 65, 68, 65, 14, 11),
            DestX: 101, DestY: 119,
            Action: () => Pico8.ScheduleScene(() => new CreditsScene())),

        // settings
        new(Icon: MenuSpritePair.SameSize(60, 34, 74, 34, 14, 14),
            DestX: 121, DestY: 114,
            Action: () => Pico8.ScheduleScene(() => new SettingsScene())),
    ];
}
