using System.Net;
using System.Net.Sockets;
using LiteNetLib;
using LiteNetLib.Utils;
using RoomNet;

namespace CSharpCraft.Network;

/// <summary>
/// How often a host re-asserts itself so neither of its leases lapses. Shortened by tests, which
/// cannot sit through the real intervals.
/// </summary>
internal readonly record struct RoomLeases(TimeSpan Room, TimeSpan Punch)
{
    internal static RoomLeases Default => new(RoomLink.RoomRefreshInterval, RoomLink.PunchRefreshInterval);
}

/// <summary>
/// Owns a room's UDP transport. Whoever creates the room is the authoritative host: it assigns
/// player numbers, keeps the roster, and re-broadcasts it after every change. Clients send
/// intent only (readiness) and mirror the roster the host broadcasts.
/// </summary>
/// <remarks>
/// State is polled rather than event-driven — read <see cref="Status"/> and <see cref="Players"/>
/// once per frame, matching how scenes already poll input. <see cref="PollEvents"/> must be
/// called once per frame to dispatch LiteNetLib's queued socket events.
/// </remarks>
internal sealed class RoomNetworkManager : INatPunchListener, IDisposable
{
    /// <summary>
    /// How long a join is given before it is called a failure.
    /// </summary>
    /// <remarks>
    /// Needed because a punched join may never send anything at all: if the other end has gone, no
    /// punch comes back, so there is no connection for LiteNetLib to time out and the lobby would sit
    /// on "joining room..." forever.
    /// </remarks>
    private const int JoinTimeoutMs = 6000;

    private static RoomNetworkManager? _instance;

    private readonly EventBasedNetListener _listener = new();
    private readonly NetManager _manager;
    private readonly NetDataWriter _writer = new();
    private readonly RoomState _room = new();
    private readonly Dictionary<NetPeer, int> _playerNumbers = [];
    private readonly Func<RoomNetworkSettings, IRoomDirectory> _directoryFactory;
    private readonly RoomLeases _leases;
    private RoomNetworkSettings _settings;
    private IRoomDirectory _directory;
    private IPEndPoint? _directoryEndPoint;
    private IPEndPoint? _punchOffer;
    private IPEndPoint? _joinTarget;
    private bool _running;
    private bool _everJoined;
    private long _joinStartedMs;
    private long _lastPublishedMs;
    private long _lastPunchRequestMs;

    /// <param name="directoryFactory">
    /// Builds the directory connection for a given settings object. Tests supply a fake; the game uses
    /// the real socket. A factory rather than an instance because changing the server address has to
    /// replace the connection, and that is decided by the settings.
    /// </param>
    /// <param name="leases">How often to refresh the room's leases. Defaults to the shared timings.</param>
    internal RoomNetworkManager(
        RoomNetworkSettings? settings = null,
        Func<RoomNetworkSettings, IRoomDirectory>? directoryFactory = null,
        RoomLeases? leases = null)
    {
        _settings = settings ?? new RoomNetworkSettings();
        _leases = leases ?? RoomLeases.Default;
        _directoryFactory = directoryFactory ?? DefaultDirectory;
        _directory = _directoryFactory(_settings);
        ResolveDirectoryEndPoint();
        // NatPunchEnabled is off by default and LiteNetLib drops punch packets without it, which would
        // leave both introductions and the punch that follows them silently ignored.
        _manager = new NetManager(_listener) { AutoRecycle = true, NatPunchEnabled = true };

        _listener.ConnectionRequestEvent += OnConnectionRequest;
        _listener.PeerConnectedEvent += OnPeerConnected;
        _listener.PeerDisconnectedEvent += OnPeerDisconnected;
        _listener.NetworkReceiveEvent += OnNetworkReceive;
    }

    private static IRoomDirectory DefaultDirectory(RoomNetworkSettings settings)
        => new RoomDirectoryClient(settings.DirectoryHost, settings.DirectoryPort);

    internal static RoomNetworkManager Current => _instance ??= new RoomNetworkManager();

    internal RoomNetworkStatus Status { get; private set; } = RoomNetworkStatus.Idle;
    internal string? RoomCode { get; private set; }
    internal string? RoomName { get; private set; }
    internal bool RequiresCode { get; private set; }
    internal string? FailureReason { get; private set; }
    internal bool IsHost { get; private set; }
    internal int? LocalPlayerNumber { get; private set; }
    internal IReadOnlyList<PlayerSlot> Players => _room.Slots;
    internal int LocalPort => _manager.LocalPort;

    /// <summary>The shared room server, for browsing public rooms and for publishing this one.</summary>
    internal IRoomDirectory Directory => _directory;

    // --------------------------------------------------------------------------
    #region Settings
    // --------------------------------------------------------------------------

    /// <summary>
    /// Points the session at the room server named in the settings file, leaving everything else about
    /// the session alone. Called at startup and on every hot reload, so it has to cope with the address
    /// changing underneath a room that is already open.
    /// </summary>
    internal void ApplyDirectory(string? host, int port)
    {
        if (host == _settings.DirectoryHost && port == _settings.DirectoryPort) return;

        _settings = _settings with { DirectoryHost = host, DirectoryPort = port };

        ResolveDirectoryEndPoint();
        _directory.Withdraw();
        _directory = _directoryFactory(_settings);
        _lastPublishedMs = 0;
        _lastPunchRequestMs = 0;

        // A room that is already up has to appear in the new directory straight away, and the new
        // server has never heard of the room code, so both halves of the announcement are redone.
        if (IsHost)
        {
            SendPunchRequest();
            PublishRoom();
        }
    }

    /// <summary>
    /// Turns the configured address into an endpoint once, up front.
    /// </summary>
    /// <remarks>
    /// Not done per request: LiteNetLib resolves a host name by throwing, so an unreachable or
    /// mistyped address would take the game down at room-creation time rather than simply leaving the
    /// room unlisted. Resolving here means an unusable address is a state the game can report.
    /// </remarks>
    private void ResolveDirectoryEndPoint()
    {
        _directoryEndPoint = null;

        if (_settings.DirectoryHost is not { Length: > 0 } host || _settings.DirectoryPort <= 0) return;

        try
        {
            _directoryEndPoint = NetUtils.MakeEndPoint(host, _settings.DirectoryPort);
        }
        catch (Exception exception) when (exception is SocketException or ArgumentException)
        {
            _directoryEndPoint = null;
        }
    }

    // --------------------------------------------------------------------------
    #endregion

    // --------------------------------------------------------------------------
    #region Lifecycle
    // --------------------------------------------------------------------------

    internal bool StartHost(string? roomCode = null, int port = NetworkConfig.DefaultHostPort)
    {
        Leave();

        string code = roomCode is null ? RoomCodes.Create() : RoomCodes.Normalize(roomCode);
        if (!RoomCodes.IsValid(code)) return Fail($"'{roomCode}' is not a valid room code.");
        if (string.IsNullOrWhiteSpace(_settings.RoomName)
            || _settings.RoomName.Length > NetworkConfig.MaxRoomNameLength)
        {
            return Fail($"room name must be 1-{NetworkConfig.MaxRoomNameLength} characters.");
        }

        if (!_manager.Start(port)) return Fail($"could not bind udp port {port}.");

        _running = true;
        IsHost = true;
        RoomCode = code;
        RoomName = _settings.RoomName;
        RequiresCode = _settings.RequiresCode;
        LocalPlayerNumber = _room.AddPlayer();
        Status = RoomNetworkStatus.Hosting;

        SendPunchRequest();
        PublishRoom();
        return true;
    }

    internal bool JoinRoomDirect(IPEndPoint hostEndPoint)
    {
        ArgumentNullException.ThrowIfNull(hostEndPoint);

        if (!StartClient()) return false;

        _manager.Connect(hostEndPoint, RoomLink.ConnectionKey);
        return true;
    }

    internal bool JoinRoomByCode(string roomCode)
    {
        string code = RoomCodes.Normalize(roomCode);
        if (!RoomCodes.IsValid(code)) return Fail($"'{roomCode}' is not a valid room code.");

        if (_directoryEndPoint is null)
            return Fail("no usable room directory is configured");

        if (!StartClient()) return false;

        RoomCode = code;
        SendPunchRequest();
        return true;
    }

    internal void Leave()
    {
        // Only a host has a listing to remove; a player who was browsing keeps the directory link.
        if (IsHost) _directory.Withdraw();

        if (_running) _manager.Stop();

        _running = false;
        _everJoined = false;
        IsHost = false;
        RoomCode = null;
        RoomName = null;
        RequiresCode = false;
        FailureReason = null;
        LocalPlayerNumber = null;
        _playerNumbers.Clear();
        _room.ApplySnapshot([]);
        _punchOffer = null;
        _joinTarget = null;
        Status = RoomNetworkStatus.Idle;
    }

    // Dispatches queued socket events, call once per frame
    internal void PollEvents()
    {
        // Polled even outside a room: browsing the directory does not require being in one.
        _directory.Poll();

        if (_running)
        {
            _manager.PollEvents();
            _manager.NatPunchModule.PollEvents();
        }

        if (IsHost) MaintainLeases();
        else MaintainJoin();
    }

    /// <summary>
    /// Turns the addresses a punch offered into a single join attempt, and gives up on a host that
    /// never answers.
    /// </summary>
    private void MaintainJoin()
    {
        long now = Environment.TickCount64;

        if (Status is RoomNetworkStatus.Connecting && now - _joinStartedMs >= JoinTimeoutMs)
        {
            Fail("could not reach the host.");
            return;
        }

        // Running only after this frame's punch events have all been delivered is what lets the
        // external address win, because it arrives immediately after the internal one.
        if (_joinTarget is not null || _punchOffer is not { } target) return;

        _joinTarget = target;
        _manager.Connect(target, RoomLink.ConnectionKey);
    }

    /// <summary>
    /// Keeps the room's leases alive by repeating the requests that started them. A directory that
    /// restarts, or a punch entry that expires while the room is still open, recovers on its own.
    /// </summary>
    private void MaintainLeases()
    {
        long now = Environment.TickCount64;

        if (now - _lastPublishedMs >= _leases.Room.TotalMilliseconds) PublishRoom();
        if (now - _lastPunchRequestMs >= _leases.Punch.TotalMilliseconds) SendPunchRequest();
    }

    /// <summary>
    /// Tells the directory our room exists so players can find it. Also the heartbeat, which is why
    /// it stamps the time: the player count in a browser is therefore up to one interval out of date.
    /// </summary>
    private void PublishRoom()
    {
        if (RoomCode is not { } code) return;

        _lastPublishedMs = Environment.TickCount64;

        _directory.Publish(new RoomAdvertisement(
            Token: code,
            Name: RoomName ?? NetworkConfig.DefaultRoomName,
            PlayerCount: _room.PlayerCount,
            MaxPlayers: _settings.MaxPlayers,
            RequiresCode: RequiresCode));
    }

    public void Dispose()
    {
        if (_running) _manager.Stop();
        _running = false;

        _directory.Withdraw();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Player actions
    // --------------------------------------------------------------------------

    internal void SetReady(bool ready)
    {
        if (!_running || LocalPlayerNumber is not { } number) return;

        if (IsHost)
        {
            _room.SetReady(number, ready);
            BroadcastSnapshot();
            return;
        }

        RoomProtocol.WriteSetReady(_writer, ready);
        _manager.FirstPeer?.Send(_writer, 0, DeliveryMethod.ReliableOrdered);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Transport events
    // --------------------------------------------------------------------------

    private void OnConnectionRequest(ConnectionRequest request)
    {
        if (!IsHost || _room.PlayerCount >= _settings.MaxPlayers)
        {
            request.Reject();
            return;
        }

        request.AcceptIfKey(RoomLink.ConnectionKey);
    }

    private void OnPeerConnected(NetPeer peer)
    {
        if (!IsHost) return;

        int number = _room.AddPlayer();
        _playerNumbers[peer] = number;

        RoomProtocol.WriteWelcome(_writer, number, new RoomInfo(RoomName!, RequiresCode));
        peer.Send(_writer, 0, DeliveryMethod.ReliableOrdered);

        BroadcastSnapshot();
    }

    private void OnPeerDisconnected(NetPeer peer, DisconnectInfo info)
    {
        if (IsHost)
        {
            if (_playerNumbers.Remove(peer, out int number))
            {
                _room.RemovePlayer(number);
                BroadcastSnapshot();
            }
            return;
        }

        // Client: either the host ended the room, or the connection never came up.
        Status = _everJoined ? RoomNetworkStatus.Closed : RoomNetworkStatus.Failed;
        FailureReason = info.Reason.ToString();
        _running = false;
    }

    private void OnNetworkReceive(NetPeer peer, NetDataReader reader, byte channel, DeliveryMethod method)
    {
        // Dispatch on the peeked type: the TryRead* helpers consume bytes before they can tell a
        // message is not theirs, so trying them in turn would corrupt the stream.
        if (!RoomProtocol.TryPeekType(reader, out byte type)) return;

        if (IsHost)
        {
            if (type == RoomProtocol.SetReadyType
                && RoomProtocol.TryReadSetReady(reader, out bool ready)
                && _playerNumbers.TryGetValue(peer, out int number))
            {
                _room.SetReady(number, ready);
                BroadcastSnapshot();
            }
            return;
        }

        if (type == RoomProtocol.WelcomeType
            && RoomProtocol.TryReadWelcome(reader, out int playerNumber, out RoomInfo room))
        {
            LocalPlayerNumber = playerNumber;
            RoomName = room.Name;
            RequiresCode = room.RequiresCode;
            return;
        }

        if (type == RoomProtocol.SnapshotType
            && RoomProtocol.TryReadSnapshot(reader, out IReadOnlyList<PlayerSlot> slots))
        {
            _room.ApplySnapshot(slots);

            // "Joined" means the roster has arrived, not merely that a number was assigned, so a
            // lobby can render straight from Players without an empty first frame.
            if (LocalPlayerNumber.HasValue)
            {
                _everJoined = true;
                Status = RoomNetworkStatus.Joined;
            }
        }
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region NAT punch
    // --------------------------------------------------------------------------

    /// <summary>
    /// Announces this room to the punch coordinator. For a host this is what makes it the peer that
    /// joiners are introduced to; for a joiner it is the request that brings back the host's address.
    /// </summary>
    private void SendPunchRequest()
    {
        if (_directoryEndPoint is not { } directory) return;
        if (RoomCode is not { } code) return;

        _lastPunchRequestMs = Environment.TickCount64;

        _manager.NatPunchModule.SendNatIntroduceRequest(directory, code);
    }

    public void OnNatIntroductionSuccess(IPEndPoint targetEndPoint, NatAddressType type, string token)
    {
        if (IsHost) return;

        // A peer is reachable at every address its punch arrived from - always both when two instances
        // share a machine, often both on one network - and LiteNetLib reports each punch separately.
        // Only one of them is ever tried, so one player can never look like two on the roster.
        if (_joinTarget is not null) return;
        if (_punchOffer is not null && type is not NatAddressType.External) return;

        _punchOffer = targetEndPoint;
    }

    public void OnNatIntroductionRequest(IPEndPoint remoteEndPoint, IPEndPoint localEndPoint, string token)
    {
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Helpers
    // --------------------------------------------------------------------------

    private bool StartClient()
    {
        Leave();

        if (!_manager.Start(0)) return Fail("could not open a local udp port.");

        _running = true;
        IsHost = false;
        _manager.NatPunchModule.Init(this);
        _joinStartedMs = Environment.TickCount64;
        Status = RoomNetworkStatus.Connecting;
        return true;
    }

    private void BroadcastSnapshot()
    {
        RoomProtocol.WriteSnapshot(_writer, _room.Slots);
        _manager.SendToAll(_writer, 0, DeliveryMethod.ReliableOrdered);
    }

    private bool Fail(string reason)
    {
        FailureReason = reason;
        Status = RoomNetworkStatus.Failed;
        return false;
    }

    // --------------------------------------------------------------------------
    #endregion
}
