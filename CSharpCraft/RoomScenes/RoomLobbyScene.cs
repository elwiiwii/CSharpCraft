using CSharpCraft.MenuShared;
using CSharpCraft.Network;
using PSharp8.Scene;

namespace CSharpCraft.RoomScenes;

internal sealed class RoomLobbyScene : MenuSceneBase
{
    public override string Name => "Room Lobby";

    public override string SpritesPath => "Spritesheet_Custom";

    private RoomLobbyMenu? _menu;

    public override void Init(ISceneSetup setup)
    {
        base.Init(setup);

        _menu = new RoomLobbyMenu(RoomNetworkManager.Current, Leave);
    }

    public override void Update() => _menu!.Update();

    public override void Draw() => _menu!.Draw();

    private static void Leave()
    {
        RoomNetworkManager.Current.Leave();
        Pico8.ScheduleScene(() => new RoomBrowserScene());
    }
}
