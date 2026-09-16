using CSharpCraft.MenuShared;
using CSharpCraft.Settings.Menu;
using PSharp8.Audio;

namespace CSharpCraft.PcraftScenes;

internal class SettingsScene : MenuSceneBase
{
    public override string Name => "Settings";

    private readonly SpriteMenu _menu = new(SettingsMenuDefs.All);

    public override void Update() => _menu.Update();

    public override void Draw() => _menu.Draw();

    public override string SpritesPath => "Spritesheet_Main";

    public override IReadOnlyList<Soundtrack> Music => [
        new(name: "original",
        tracks: [
            new Track(parts: [new(filename: "pcraft_og_cave_0", loop: false),
                              new(filename: "pcraft_og_cave_1", loop: true)], channel: 0),
            
            new Track(parts: [new(filename: "pcraft_og_surface", loop: true)], channel: 1),

            new Track(parts: [new(filename: "pcraft_og_cave_0", loop: false),
                              new(filename: "pcraft_og_cave_1", loop: true)], channel: 2),

            new Track(parts: [new(filename: "pcraft_og_cave_0", loop: false),
                              new(filename: "pcraft_og_cave_1", loop: true)], channel: 3),

            new Track(parts: [new(filename: "pcraft_og_cave_0", loop: false),
                              new(filename: "pcraft_og_cave_1", loop: true)], channel: 4)]
        ),
        
        new(name: "new!",
        tracks: [
            new Track(parts: [new(filename: "pcraft_new_title", loop: true)], channel: 0),

            new Track(parts: [new(filename: "pcraft_new_surface", loop: true)], channel: 1),

            new Track(parts: [new(filename: "pcraft_new_cave", loop: true)], channel: 1),

            new Track(parts: [new(filename: "pcraft_new_title", loop: false),
                              new(filename: "pcraft_new_title", loop: true)], channel: 3),
            
            new Track(parts: [new(filename: "pcraft_new_death", loop: true)], channel: 4)]
        ),

        new(name: "pog edition",
        tracks: [
            new Track(parts: [new(filename: "pcraft_pe_title_0", loop: false),
                              new(filename: "pcraft_pe_title_1", loop: true)], channel: 0),
            
            new Track(parts: [new(filename: "pcraft_pe_surface_0", loop: false),
                              new(filename: "pcraft_pe_surface_1", loop: true)], channel: 1),
            
            new Track(parts: [new(filename: "pcraft_pe_cave_0", loop: false),
                              new(filename: "pcraft_pe_cave_1", loop: true)], channel: 2),
            
            new Track(parts: [new(filename: "pcraft_pe_win", loop: false)], channel: 3),

            new Track(parts: [new(filename: "pcraft_pe_death", loop: true)], channel: 4)]
        )
    ];

    public override IReadOnlyList<SfxPack> Sfx => [
        new(name: "original", prefix: "pcraft_og_"),
        new(name: "soft", prefix: "pcraft_soft_"),
        new(name: "pog edition", prefix: "pcraft_pe_")
    ];
} 