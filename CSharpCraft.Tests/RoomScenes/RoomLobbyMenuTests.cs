using CSharpCraft.Network;
using CSharpCraft.RoomScenes;
using CSharpCraft.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace CSharpCraft.Tests.RoomScenes;

/// <summary>
/// The line under the room code. It is the only place a host is told that their room cannot be found,
/// and joining is done by looking a code up, so a host who is not listed is hosting for nobody.
/// </summary>
public sealed class RoomLobbyMenuTests
{
    private static RoomLobbyMenu Lobby(RoomNetworkManager network) => new(network, () => { });

    private static RoomNetworkManager Hosting(FakeRoomDirectory directory)
    {
        RoomNetworkManager host = new(
            new RoomNetworkSettings(DirectoryHost: "127.0.0.1", DirectoryPort: 1),
            _ => directory);

        host.StartHost(port: 0).Should().BeTrue();
        return host;
    }

    // --------------------------------------------------------------------------
    #region Directory state of a host
    // --------------------------------------------------------------------------

    [Fact]
    public void StatusLine_TellsTheHost_WhenTheDirectoryRefusedTheRoom()
    {
        FakeRoomDirectory directory = new() { PublishRejected = true };
        using RoomNetworkManager host = Hosting(directory);

        Lobby(host).StatusLine().Should().Be(("room is not listed", PSharp8.Graphics.PicoColor._10Yellow));
    }

    [Fact]
    public void StatusLine_TellsTheHost_WhenTheDirectoryCannotBeReached()
    {
        FakeRoomDirectory directory = new(RoomDirectoryStatus.Failed);
        using RoomNetworkManager host = Hosting(directory);

        Lobby(host).StatusLine()!.Value.Text.Should().Be("room is not listed");
    }

    [Fact]
    public void StatusLine_IsQuiet_WhileTheFirstListingIsStillInFlight()
    {
        // The directory starts out idle, so warning here would flash a message that is about to
        // become untrue.
        FakeRoomDirectory directory = new(RoomDirectoryStatus.Idle);
        using RoomNetworkManager host = Hosting(directory);

        Lobby(host).StatusLine().Should().BeNull();
    }

    [Fact]
    public void StatusLine_IsQuiet_ForAHostThatIsListed()
    {
        FakeRoomDirectory directory = new();
        using RoomNetworkManager host = Hosting(directory);

        Lobby(host).StatusLine().Should().BeNull();
    }

    // --------------------------------------------------------------------------
    #endregion
}
