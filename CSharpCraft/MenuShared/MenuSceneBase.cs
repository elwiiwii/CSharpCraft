using PSharp8.Audio;
using PSharp8.Scene;

namespace CSharpCraft.MenuShared;

internal abstract class MenuSceneBase : IScene {
    public abstract string Name { get; }

    public abstract string SpriteData { get; }

    public abstract void Update();

    public abstract void Draw();

    public virtual void Init(ISceneSetup setup)
        => setup.Resolution = (MenuChrome.ScreenWidth, MenuChrome.ScreenHeight);

    public string? MapData => null;

    public string? FlagData => null;

    public virtual IReadOnlyList<Soundtrack> Music => [];

    public virtual IReadOnlyList<SfxPack> Sfx => [];
}
