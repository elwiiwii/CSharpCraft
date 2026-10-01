using CSharpCraft.MenuShared;
using CSharpCraft.Network;
using CSharpCraft.RoomScenes;
using CSharpCraft.Tests.Infrastructure;
using FluentAssertions;
using PSharp8;
using PSharp8.Audio;
using PSharp8.Scene;
using RoomNet;
using Xunit;

namespace CSharpCraft.Tests.RoomScenes;

/// <summary>
/// Render smoke tests for the three custom-room screens. Drawing is the only way to catch a bad
/// coordinate or a sprite that does not exist in the sheet, so these drive every screen through the
/// states it can be in rather than only the happy path.
/// </summary>
/// <remarks>
/// A <see cref="ProbeScene"/> lets a test draw a menu directly inside a real frame - needed because
/// some states (a full roster, an overflowing list) cannot be produced through a scene's own
/// constructor. Nothing is compared pixel by pixel; the assertion is that it renders at all.
/// </remarks>
[Collection("Fna")]
public sealed class RoomSceneRenderTests(FnaFixture fixture)
{
    /// <summary>The game's real graphics folder, which is where both sprite sheets live.</summary>
    private static string GraphicsDirectory => Path.GetFullPath(Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..", "CSharpCraft", "Content", "Graphics"));

    private GameOrchestrator BuildOrchestrator(IScene scene) => new(
        musicDirectory: ".",
        sfxDirectory: ".",
        texturesDirectory: GraphicsDirectory,
        defaultScene: scene,
        graphicsDevice: fixture.GraphicsDevice,
        graphicsDeviceManager: fixture.GraphicsDeviceManager,
        window: fixture.Window);

    /// <summary>Renders whatever <paramref name="draw"/> hands it, with the custom sheet loaded.</summary>
    private void AssertDraws(Action draw)
    {
        using GameOrchestrator orchestrator = BuildOrchestrator(new ProbeScene(draw));

        var act = () => orchestrator.Draw(TimeSpan.Zero);

        act.Should().NotThrow();
    }

    /// <summary>Published rooms shaped like real ones, so the rows exercise the lock, name and count.</summary>
    private static RoomAdvertisement[] Rooms(int count)
        => [.. Enumerable.Range(0, count).Select(i => new RoomAdvertisement(
            Token: $"code{1111 + i}",
            Name: $"CUSTOM-ROOM-{1111 + i}",
            PlayerCount: i,
            MaxPlayers: 10,
            RequiresCode: i % 2 == 0))];

    /// <summary>A browser pointed at a directory the test controls, so every list state can be drawn.</summary>
    private static RoomBrowserScene Browser(
        RoomDirectoryStatus status = RoomDirectoryStatus.Connected, int rooms = 0)
        => new(new FakeRoomDirectory(status, Rooms(rooms)));

    // --------------------------------------------------------------------------
    #region Level 1 - room browser
    // --------------------------------------------------------------------------

    [Fact]
    public void RoomBrowserScene_DrawsWithoutThrowing_WithNoPublicRooms()
    {
        using GameOrchestrator orchestrator = BuildOrchestrator(Browser());

        var act = () => orchestrator.Draw(TimeSpan.Zero);

        act.Should().NotThrow();
    }

    [Fact]
    public void RoomBrowserScene_DrawsWithoutThrowing_WhenNoDirectoryIsConfigured()
    {
        using GameOrchestrator orchestrator = BuildOrchestrator(Browser(RoomDirectoryStatus.NotConfigured));

        var act = () => orchestrator.Draw(TimeSpan.Zero);

        act.Should().NotThrow();
    }

    [Fact]
    public void RoomBrowserScene_DrawsWithoutThrowing_WhenTheDirectoryCannotBeReached()
    {
        using GameOrchestrator orchestrator = BuildOrchestrator(Browser(RoomDirectoryStatus.Failed));

        var act = () => orchestrator.Draw(TimeSpan.Zero);

        act.Should().NotThrow();
    }

    [Theory]
    [InlineData(1)]   // a single room
    [InlineData(5)]   // exactly filling the visible rows
    [InlineData(12)]  // overflowing, so the scrollbar is drawn
    public void RoomBrowserScene_DrawsWithoutThrowing_WithRoomsListed(int roomCount)
    {
        using GameOrchestrator orchestrator = BuildOrchestrator(Browser(rooms: roomCount));

        var act = () => orchestrator.Draw(TimeSpan.Zero);

        act.Should().NotThrow();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Level 2 - code entry
    // --------------------------------------------------------------------------

    [Fact]
    public void RoomCodeEntryScene_DrawsWithoutThrowing()
    {
        using GameOrchestrator orchestrator = BuildOrchestrator(new RoomCodeEntryScene());

        var act = () => orchestrator.Draw(TimeSpan.Zero);

        act.Should().NotThrow();
    }

    [Fact]
    public void TextInputDrawer_DrawsWithoutThrowing_ForPartiallyTypedAndFullCodes()
    {
        var field = new TextInputModel(6, RoomCodeEntryMenu.AcceptCodeChar);
        field.Append('A');
        field.Append('B');

        AssertDraws(() =>
        {
            TextInputDrawer.Draw(field, RoomCodeEntryDefs.CodeBox);
            field.Append('C');
            field.Append('D');
            field.Append('E');
            field.Append('F');
            TextInputDrawer.Draw(field, RoomCodeEntryDefs.CodeBox);
        });
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Level 3 - lobby
    // --------------------------------------------------------------------------

    [Fact]
    public void RoomLobbyScene_DrawsWithoutThrowing_WhenNotInARoom()
    {
        // No room is joined, so the roster is empty and every mark is absent.
        using GameOrchestrator orchestrator = BuildOrchestrator(new RoomLobbyScene());

        var act = () => orchestrator.Draw(TimeSpan.Zero);

        act.Should().NotThrow();
    }

    [Fact]
    public void RosterRows_DrawWithoutThrowing_ForEveryCombinationOfMarks()
    {
        IReadOnlyList<RosterRow> rows =
        [
            // the creator: self, ready, and every mark this build can show
            new(RoomDisplay.PlayerName, IsSelf: true, IsReady: true, IsCreator: true, IsAdmin: true,
                IsHost: true, IsSpectator: false),
            // a plain player who has not readied up
            new(RoomDisplay.PlayerName, IsSelf: false, IsReady: false, IsCreator: false, IsAdmin: false,
                IsHost: false, IsSpectator: false),
            // a spectator, whom the protocol cannot report yet but the row renderer already handles
            new(RoomDisplay.PlayerName, IsSelf: false, IsReady: false, IsCreator: false, IsAdmin: false,
                IsHost: false, IsSpectator: true),
        ];

        var list = new MenuList(rows.Count, RoomLobbyDefs.ListX, RoomLobbyDefs.FirstRowY,
            RoomLobbyDefs.ListWidth, RoomLobbyDefs.RowHeight, RoomLobbyDefs.VisibleRows);

        AssertDraws(() => MenuListDrawer.Draw(list, RoomSpriteAtlas.ListStyle,
            row => RoomLobbyMenu.DrawPlayerRow(row, rows[row.Index])));
    }

    [Fact]
    public void RosterRows_DrawWithoutThrowing_WhenTheRosterOverflows()
    {
        IReadOnlyList<RosterRow> rows =
            [.. Enumerable.Range(0, RoomLobbyDefs.VisibleRows + 4).Select(i =>
                new RosterRow(RoomDisplay.PlayerName, IsSelf: i == 0, IsReady: i % 2 == 0, IsCreator: i == 0,
                    IsAdmin: i == 0, IsHost: i == 0, IsSpectator: false))];

        var list = new MenuList(rows.Count, RoomLobbyDefs.ListX, RoomLobbyDefs.FirstRowY,
            RoomLobbyDefs.ListWidth, RoomLobbyDefs.RowHeight, RoomLobbyDefs.VisibleRows);
        list.ScrollBy(2);

        AssertDraws(() => MenuListDrawer.Draw(list, RoomSpriteAtlas.ListStyle,
            row => RoomLobbyMenu.DrawPlayerRow(row, rows[row.Index])));
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Probe scene
    // --------------------------------------------------------------------------

    /// <summary>Draws what a test hands it, so menus can be rendered outside their own scene.</summary>
    private sealed class ProbeScene(Action draw) : IScene
    {
        public string? Name => "Probe";

        public string? SpritesPath => "Spritesheet_Custom";

        public string? MapPath => null;

        public string? FlagData => null;

        public IReadOnlyList<Soundtrack> Music => [];

        public IReadOnlyList<SfxPack> Sfx => [];

        public void Init(ISceneSetup setup) => setup.Resolution = (141, 141);

        public void Update()
        {
        }

        public void Draw() => draw();
    }

    // --------------------------------------------------------------------------
    #endregion
}
