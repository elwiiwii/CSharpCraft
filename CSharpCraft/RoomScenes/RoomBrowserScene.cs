using CSharpCraft.MenuShared;
using CSharpCraft.Network;
using CSharpCraft.PcraftScenes;
using PSharp8.Scene;

namespace CSharpCraft.RoomScenes;

internal sealed class RoomBrowserScene : MenuSceneBase
{
    public override string Name => "Custom Rooms";

    public override string SpritesPath => "Spritesheet_Custom";

    private readonly IRoomDirectory? _injectedDirectory;
    private RoomBrowserMenu? _menu;

    /// <summary>Browses the directory the running game is connected to.</summary>
    internal RoomBrowserScene()
    {
    }

    /// <summary>Browses a supplied directory, which is how the screens are tested without a server.</summary>
    internal RoomBrowserScene(IRoomDirectory directory)
        => _injectedDirectory = directory ?? throw new ArgumentNullException(nameof(directory));

    public override void Init(ISceneSetup setup)
    {
        base.Init(setup);

        IRoomDirectory directory = _injectedDirectory ?? RoomNetworkManager.Current.Directory;

        // Asked for once per visit. The client retries a directory that is not answering, so coming
        // back to this screen is all a player needs to do to try again.
        directory.RequestListings();

        _menu = new RoomBrowserMenu(
            directory: directory,
            onJoinRoom: JoinListedRoom,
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

    /// <summary>
    /// A listed room is joined by its token, which the directory already handed us. One that still asks
    /// for a code is only being advertised by name, so the player goes and types it.
    /// </summary>
    private void JoinListedRoom(RoomListing listing)
    {
        if (listing.RequiresCode)
        {
            Pico8.ScheduleScene(() => new RoomCodeEntryScene());
            return;
        }

        RoomNetworkManager network = RoomNetworkManager.Current;

        if (network.JoinRoomByCode(listing.Token))
        {
            Pico8.ScheduleScene(() => new RoomLobbyScene());
            return;
        }

        _menu!.ShowMessage(network.FailureReason ?? "could not join room");
    }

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
