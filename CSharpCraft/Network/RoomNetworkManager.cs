using System.Net;
using LiteNetLib;
using LiteNetLib.Utils;

namespace CSharpCraft.Network;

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
    private static RoomNetworkManager? _instance;

    private readonly RoomNetworkSettings _settings;
    private readonly EventBasedNetListener _listener = new();
    private readonly NetManager _manager;
    private readonly NetDataWriter _writer = new();
    private readonly RoomState _room = new();
    private readonly Dictionary<NetPeer, int> _playerNumbers = [];
    private bool _running;
    private bool _everJoined;

    internal RoomNetworkManager(RoomNetworkSettings? settings = null)
    {
        _settings = settings ?? new RoomNetworkSettings();
        _manager = new NetManager(_listener) { AutoRecycle = true };

        _listener.ConnectionRequestEvent += OnConnectionRequest;
        _listener.PeerConnectedEvent += OnPeerConnected;
        _listener.PeerDisconnectedEvent += OnPeerDisconnected;
        _listener.NetworkReceiveEvent += OnNetworkReceive;
    }

    internal static RoomNetworkManager Current => _instance ??= new RoomNetworkManager();

    internal RoomNetworkStatus Status { get; private set; } = RoomNetworkStatus.Idle;
    internal string? RoomCode { get; private set; }
    internal string? FailureReason { get; private set; }
    internal bool IsHost { get; private set; }
    internal int? LocalPlayerNumber { get; private set; }
    internal IReadOnlyList<PlayerSlot> Players => _room.Slots;
    internal int LocalPort => _manager.LocalPort;

    // --------------------------------------------------------------------------
    #region Lifecycle
    // --------------------------------------------------------------------------

    internal bool StartHost(string? roomCode = null, int port = NetworkConfig.DefaultHostPort)
    {
        Leave();

        string code = roomCode is null ? RoomCodes.Create() : RoomCodes.Normalize(roomCode);
        if (!RoomCodes.IsValid(code)) return Fail($"'{roomCode}' is not a valid room code.");
        if (!_manager.Start(port)) return Fail($"Could not bind UDP port {port}.");

        _running = true;
        IsHost = true;
        RoomCode = code;
        LocalPlayerNumber = _room.AddPlayer();
        Status = RoomNetworkStatus.Hosting;

        RegisterWithPunchServer(code);
        return true;
    }

    internal bool JoinRoomDirect(IPEndPoint hostEndPoint)
    {
        ArgumentNullException.ThrowIfNull(hostEndPoint);

        if (!StartClient()) return false;

        _manager.Connect(hostEndPoint, NetworkConfig.ConnectionKey);
        return true;
    }

    internal bool JoinRoomByCode(string roomCode)
    {
        string code = RoomCodes.Normalize(roomCode);
        if (!RoomCodes.IsValid(code)) return Fail($"'{roomCode}' is not a valid room code.");

        if (_settings.PunchServerHost is null || _settings.PunchServerPort == 0)
            return Fail("No NAT punch server is configured.");

        if (!StartClient()) return false;

        RoomCode = code;
        RegisterWithPunchServer(code);
        return true;
    }

    internal void Leave()
    {
        if (_running) _manager.Stop();

        _running = false;
        _everJoined = false;
        IsHost = false;
        RoomCode = null;
        FailureReason = null;
        LocalPlayerNumber = null;
        _playerNumbers.Clear();
        _room.ApplySnapshot([]);
        Status = RoomNetworkStatus.Idle;
    }

    // Dispatches queued socket events, call once per frame
    internal void PollEvents()
    {
        if (!_running) return;

        _manager.PollEvents();
        _manager.NatPunchModule.PollEvents();
    }

    public void Dispose()
    {
        if (_running) _manager.Stop();
        _running = false;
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

        request.AcceptIfKey(NetworkConfig.ConnectionKey);
    }

    private void OnPeerConnected(NetPeer peer)
    {
        if (!IsHost) return;

        int number = _room.AddPlayer();
        _playerNumbers[peer] = number;

        RoomProtocol.WriteWelcome(_writer, number);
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
            && RoomProtocol.TryReadWelcome(reader, out int playerNumber))
        {
            LocalPlayerNumber = playerNumber;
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

    private void RegisterWithPunchServer(string roomCode)
    {
        if (_settings.PunchServerHost is null || _settings.PunchServerPort == 0) return;

        _manager.NatPunchModule.SendNatIntroduceRequest(
            _settings.PunchServerHost, _settings.PunchServerPort, roomCode);
    }

    public void OnNatIntroductionSuccess(IPEndPoint targetEndPoint, NatAddressType type, string token)
    {
        if (IsHost) return;

        _manager.Connect(targetEndPoint, NetworkConfig.ConnectionKey);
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

        if (!_manager.Start(0)) return Fail("Could not open a local UDP port.");

        _running = true;
        IsHost = false;
        _manager.NatPunchModule.Init(this);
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
