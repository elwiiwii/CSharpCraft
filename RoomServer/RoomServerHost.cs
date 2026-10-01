using System.Net;
using LiteNetLib;
using LiteNetLib.Utils;
using RoomNet;

namespace RoomServer;

public sealed class RoomServerHost : INatPunchListener, IDisposable
{
    private static readonly TimeSpan SweepInterval = TimeSpan.FromSeconds(5);
    private readonly RoomServerOptions _options;
    private readonly EventBasedNetListener _listener = new();
    private readonly NetManager _manager;
    private readonly NetDataWriter _writer = new();
    private readonly RoomRegistry _registry;
    private readonly PunchCoordinator _punch;
    private readonly Dictionary<NetPeer, string> _tokensByPeer = [];
    private bool _running;
    private DateTimeOffset _lastSweep;

    public RoomServerHost(RoomServerOptions? options = null)
    {
        _options = options ?? new RoomServerOptions();
        _registry = new RoomRegistry(_options.RoomCapacity, _options.RoomTtl);
        _punch = new PunchCoordinator(_options.PunchCapacity, _options.PunchTtl);
        _manager = new NetManager(_listener) { AutoRecycle = true, NatPunchEnabled = true };

        _listener.ConnectionRequestEvent += OnConnectionRequest;
        _listener.PeerDisconnectedEvent += OnPeerDisconnected;
        _listener.NetworkReceiveEvent += OnNetworkReceive;
    }

    public int Port => _manager.LocalPort;
    public RoomRegistry Registry => _registry;
    public PunchCoordinator Punch => _punch;

    public bool Start(int port)
    {
        if (!_manager.Start(port)) return false;

        _manager.NatPunchModule.Init(this);
        _running = true;
        _lastSweep = DateTimeOffset.UtcNow;
        return true;
    }

    public void Poll()
    {
        if (!_running) return;

        _manager.PollEvents();
        _manager.NatPunchModule.PollEvents();

        DateTimeOffset now = DateTimeOffset.UtcNow;
        if (now - _lastSweep < SweepInterval) return;

        _lastSweep = now;
        _registry.Prune(now);
        _punch.Prune(now);
    }

    public void Dispose()
    {
        if (_running) _manager.Stop();

        _running = false;
    }

    // --------------------------------------------------------------------------
    #region Directory
    // --------------------------------------------------------------------------

    private void OnConnectionRequest(ConnectionRequest request)
    {
        request.AcceptIfKey(_options.ConnectionKey);
    }

    private void OnPeerDisconnected(NetPeer peer, DisconnectInfo info)
    {
        if (!_tokensByPeer.Remove(peer, out string? token)) return;

        // The connection is the room's lease, so losing it withdraws the listing immediately
        // instead of leaving browsers showing a room until the sweep catches up.
        _registry.TryUnregister(token);
    }

    private void OnNetworkReceive(NetPeer peer, NetDataReader reader, byte channel, DeliveryMethod method)
    {
        // Dispatch on the peeked type: the TryRead* helpers consume bytes before they can tell a
        // message is not theirs, so trying them in turn would corrupt the stream.
        if (!DirectoryProtocol.TryPeekType(reader, out byte type)) return;

        if (type == DirectoryProtocol.RegisterType
            && DirectoryProtocol.TryReadRegister(reader, out RoomAdvertisement room))
        {
            if (_registry.TryRegister(room, DateTimeOffset.UtcNow))
            {
                _tokensByPeer[peer] = room.Token;
                return;
            }

            // Staying silent would leave the host believing it is listed and waiting for players.
            DirectoryProtocol.WriteRegisterRejected(_writer);
            peer.Send(_writer, 0, DeliveryMethod.ReliableOrdered);
            return;
        }

        if (type == DirectoryProtocol.ListRoomsType && DirectoryProtocol.TryReadListRooms(reader))
        {
            DirectoryProtocol.WriteRoomList(_writer, _registry.List(DateTimeOffset.UtcNow));
            peer.Send(_writer, 0, DeliveryMethod.ReliableOrdered);
        }
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region NAT punch
    // --------------------------------------------------------------------------

    public void OnNatIntroductionRequest(IPEndPoint localEndPoint, IPEndPoint remoteEndPoint, string token)
    {
        PunchPlan plan = _punch.Plan(token, localEndPoint, remoteEndPoint, DateTimeOffset.UtcNow);

        if (!plan.ShouldIntroduce) return;

        _manager.NatPunchModule.NatIntroduce(
            plan.HostInternal!, plan.HostExternal!, localEndPoint, remoteEndPoint, token);
    }

    public void OnNatIntroductionSuccess(IPEndPoint targetEndPoint, NatAddressType type, string token)
    {
    }

    // --------------------------------------------------------------------------
    #endregion
}
