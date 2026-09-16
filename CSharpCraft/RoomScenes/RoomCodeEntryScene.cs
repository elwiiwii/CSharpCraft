using CSharpCraft.MenuShared;
using CSharpCraft.Network;
using PSharp8.Scene;

namespace CSharpCraft.RoomScenes;

internal sealed class RoomCodeEntryScene : MenuSceneBase
{
    public override string Name => "Join A Room";

    public override string SpritesPath => "Spritesheet_Custom";

    private RoomCodeEntryMenu? _menu;

    public override void Init(ISceneSetup setup)
    {
        base.Init(setup);

        _menu = new RoomCodeEntryMenu(onJoinRoom: JoinRoom, onBack: Back);
    }

    public override void Update() => _menu!.Update();

    public override void Draw() => _menu!.Draw();

    private static void Back() => Pico8.ScheduleScene(() => new RoomBrowserScene());

    private void JoinRoom(string code)
    {
        RoomNetworkManager network = RoomNetworkManager.Current;

        if (network.JoinRoomByCode(code))
        {
            Pico8.ScheduleScene(() => new RoomLobbyScene());
            return;
        }

        _menu!.ShowMessage(network.FailureReason ?? "could not join room");
    }
}
