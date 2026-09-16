using CSharpCraft.MenuShared;
using CSharpCraft.Network;
using CSharpCraft.PcraftScenes;
using PSharp8.Scene;

namespace CSharpCraft.RoomScenes;

internal sealed class RoomBrowserScene : MenuSceneBase
{
    public override string Name => "Custom Rooms";

    public override string SpritesPath => "Spritesheet_Custom";

    private RoomBrowserMenu? _menu;

    internal RoomBrowserScene() : this([])
    {
    }

    internal RoomBrowserScene(IReadOnlyList<RoomListing> listings) => _listings = listings;

    private readonly IReadOnlyList<RoomListing> _listings;

    public override void Init(ISceneSetup setup)
    {
        base.Init(setup);

        _menu = new RoomBrowserMenu(
            listings: _listings,
            onBack: Back,
            onJoinHiddenRoom: JoinHiddenRoom,
            onCreateRoom: CreateRoom);
    }

    public override void Update() => _menu!.Update();

    public override void Draw() => _menu!.Draw();

    private static void Back()
    {
        RoomNetworkManager.Current.Leave();
        Pico8.ScheduleScene(() => new MainScene());
    }

    private static void JoinHiddenRoom() => Pico8.ScheduleScene(() => new RoomCodeEntryScene());

    private void CreateRoom()
    {
        RoomNetworkManager network = RoomNetworkManager.Current;

        if (network.StartHost())
        {
            Pico8.ScheduleScene(() => new RoomLobbyScene());
            return;
        }

        _menu!.ShowMessage(network.FailureReason ?? "could not create room");
    }
}
