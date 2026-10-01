using System.Diagnostics;
using System.Net;
using FluentAssertions;
using LiteNetLib;
using LiteNetLib.Utils;
using RoomNet;
using RoomServer;
using Xunit;

namespace RoomServer.Tests;

/// <summary>
/// End-to-end checks for the room server: a real UDP socket, real LiteNetLib clients, and the
/// directory protocol travelling over loopback.
/// </summary>
public sealed class RoomServerHostTests : IDisposable
{
    private const string Key = "room-server-tests";
    private const int TimeoutMs = 5000;

    private readonly List<IDisposable> _owned = [];

    public void Dispose()
    {
        foreach (IDisposable owned in _owned) owned.Dispose();
    }

    // --------------------------------------------------------------------------
    #region Helpers
    // --------------------------------------------------------------------------

    private RoomServerHost StartServer(int roomCapacity = RoomServerOptions.DefaultRoomCapacity)
    {
        RoomServerHost server = new(new RoomServerOptions(
            Port: 0, RoomCapacity: roomCapacity, ConnectionKey: Key));
        _owned.Add(server);

        server.Start(0).Should().BeTrue();
        return server;
    }

    private DirectoryClient NewClient()
    {
        DirectoryClient client = new(Key);
        _owned.Add(client);
        return client;
    }

    private static IPEndPoint Loopback(RoomServerHost server) => new(IPAddress.Loopback, server.Port);

    private static RoomAdvertisement Room(
        string token = "abc123", string name = "custom room", int players = 1, int maxPlayers = 8)
        => new(token, name, players, maxPlayers, RequiresCode: true);

    /// <summary>Pumps the server and every client until the condition holds or the timeout elapses.</summary>
    private static bool PumpUntil(
        Func<bool> condition, RoomServerHost server, params DirectoryClient[] clients)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        while (!condition())
        {
            if (stopwatch.ElapsedMilliseconds >= TimeoutMs) return false;

            server.Poll();
            foreach (DirectoryClient client in clients) client.Poll();
            Thread.Sleep(5);
        }

        return true;
    }

    /// <summary>Connects a client and waits for the handshake to finish.</summary>
    private static void Connect(RoomServerHost server, DirectoryClient client)
    {
        client.Connect(Loopback(server));

        PumpUntil(() => client.IsConnected, server, client)
            .Should().BeTrue($"the client should connect within {TimeoutMs}ms");
    }

    /// <summary>A minimal browser: a real LiteNetLib peer that speaks the directory protocol.</summary>
    private sealed class DirectoryClient : IDisposable
    {
        private readonly EventBasedNetListener _listener = new();
        private readonly NetManager _manager;
        private readonly NetDataWriter _writer = new();
        private readonly string _connectionKey;

        internal DirectoryClient(string connectionKey)
        {
            _connectionKey = connectionKey;
            _manager = new NetManager(_listener) { AutoRecycle = true };
            _listener.NetworkReceiveEvent += (_, reader, _, _) => OnReceive(reader);
            _manager.Start(0);
        }

        /// <summary>Every room list this client has been sent, oldest first.</summary>
        internal List<IReadOnlyList<RoomAdvertisement>> RoomLists { get; } = [];

        internal int RegisterRejections { get; private set; }

        internal bool IsConnected => _manager.ConnectedPeersCount > 0;

        internal void Connect(IPEndPoint server) => _manager.Connect(server, _connectionKey);

        internal void Register(RoomAdvertisement room)
        {
            DirectoryProtocol.WriteRegister(_writer, room);
            _manager.FirstPeer!.Send(_writer, 0, DeliveryMethod.ReliableOrdered);
        }

        internal void ListRooms()
        {
            DirectoryProtocol.WriteListRooms(_writer);
            _manager.FirstPeer!.Send(_writer, 0, DeliveryMethod.ReliableOrdered);
        }

        internal void Poll() => _manager.PollEvents();

        public void Dispose() => _manager.Stop();

        private void OnReceive(NetDataReader reader)
        {
            if (!DirectoryProtocol.TryPeekType(reader, out byte type)) return;

            if (type == DirectoryProtocol.RoomListType
                && DirectoryProtocol.TryReadRoomList(reader, out IReadOnlyList<RoomAdvertisement> rooms))
            {
                RoomLists.Add(rooms);
                return;
            }

            if (type == DirectoryProtocol.RegisterRejectedType
                && DirectoryProtocol.TryReadRegisterRejected(reader))
            {
                RegisterRejections++;
            }
        }
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Starting up
    // --------------------------------------------------------------------------

    [Fact]
    public void Start_BindsTheRequestedPort()
    {
        RoomServerHost server = StartServer();

        server.Port.Should().BeGreaterThan(0);
    }

    [Fact]
    public void Start_ReportsFailure_WhenThePortIsAlreadyTaken()
    {
        RoomServerHost first = StartServer();

        using RoomServerHost second = new(new RoomServerOptions(ConnectionKey: Key));

        second.Start(first.Port).Should().BeFalse();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Directory over the wire
    // --------------------------------------------------------------------------

    [Fact]
    public void ListRooms_ReturnsAnEmptyList_WhenNothingIsPublished()
    {
        RoomServerHost server = StartServer();
        DirectoryClient browser = NewClient();
        Connect(server, browser);

        browser.ListRooms();

        PumpUntil(() => browser.RoomLists.Count == 1, server, browser)
            .Should().BeTrue($"the list should arrive within {TimeoutMs}ms");

        browser.RoomLists[0].Should().BeEmpty();
    }

    [Fact]
    public void Register_PublishesTheRoom_SoAnotherPeerCanFindIt()
    {
        RoomServerHost server = StartServer();
        DirectoryClient publisher = NewClient();
        DirectoryClient browser = NewClient();

        Connect(server, publisher);
        publisher.Register(Room());
        PumpUntil(() => server.Registry.Count == 1, server, publisher)
            .Should().BeTrue($"the server should take the room within {TimeoutMs}ms");

        Connect(server, browser);
        browser.ListRooms();

        PumpUntil(() => browser.RoomLists.Count == 1, server, browser)
            .Should().BeTrue($"the list should arrive within {TimeoutMs}ms");

        browser.RoomLists[0].Should().ContainSingle().Which.Should().Be(Room());
    }

    [Fact]
    public void Register_ListsSeveralRooms()
    {
        RoomServerHost server = StartServer();
        DirectoryClient first = NewClient();
        DirectoryClient second = NewClient();
        DirectoryClient browser = NewClient();

        Connect(server, first);
        first.Register(Room(token: "aaa111", name: "friday race", players: 3));
        Connect(server, second);
        second.Register(Room(token: "bbb222", name: "chill build", players: 1));
        PumpUntil(() => server.Registry.Count == 2, server, first, second)
            .Should().BeTrue($"the server should take both rooms within {TimeoutMs}ms");

        Connect(server, browser);
        browser.ListRooms();

        PumpUntil(() => browser.RoomLists.Count == 1, server, browser)
            .Should().BeTrue($"the list should arrive within {TimeoutMs}ms");

        // Fullest first, so the browser shows the liveliest room without scrolling.
        browser.RoomLists[0].Select(room => room.Token).Should().Equal("aaa111", "bbb222");
    }

    [Fact]
    public void Register_CanBeRefreshed_ToKeepARoomListed()
    {
        RoomServerHost server = StartServer();
        DirectoryClient publisher = NewClient();
        Connect(server, publisher);

        publisher.Register(Room(players: 1));
        PumpUntil(() => server.Registry.Count == 1, server, publisher).Should().BeTrue();

        publisher.Register(Room(players: 4));

        PumpUntil(() => server.Registry.List(DateTimeOffset.UtcNow).Any(room => room.PlayerCount == 4),
            server, publisher).Should().BeTrue($"the refresh should land within {TimeoutMs}ms");

        server.Registry.Count.Should().Be(1);
    }

    [Fact]
    public void Register_IsRejected_WhenTheDirectoryIsFull()
    {
        RoomServerHost server = StartServer(roomCapacity: 1);
        DirectoryClient publisher = NewClient();
        DirectoryClient latecomer = NewClient();

        Connect(server, publisher);
        publisher.Register(Room(token: "abc123"));
        PumpUntil(() => server.Registry.Count == 1, server, publisher).Should().BeTrue();

        Connect(server, latecomer);
        latecomer.Register(Room(token: "zzz999"));

        PumpUntil(() => latecomer.RegisterRejections == 1, server, latecomer)
            .Should().BeTrue($"the rejection should arrive within {TimeoutMs}ms");

        server.Registry.Count.Should().Be(1);
    }

    [Fact]
    public void Disconnecting_WithdrawsTheRoom_TheHostPublished()
    {
        RoomServerHost server = StartServer();
        DirectoryClient publisher = NewClient();
        DirectoryClient browser = NewClient();

        Connect(server, publisher);
        publisher.Register(Room());
        PumpUntil(() => server.Registry.Count == 1, server, publisher).Should().BeTrue();

        // The connection is the room's lease, so losing it must withdraw the listing.
        publisher.Dispose();

        PumpUntil(() => server.Registry.Count == 0, server, browser)
            .Should().BeTrue($"the room should be withdrawn within {TimeoutMs}ms");

        Connect(server, browser);
        browser.ListRooms();
        PumpUntil(() => browser.RoomLists.Count == 1, server, browser)
            .Should().BeTrue($"the list should arrive within {TimeoutMs}ms");

        browser.RoomLists[0].Should().BeEmpty();
    }

    // --------------------------------------------------------------------------
    #endregion
}
