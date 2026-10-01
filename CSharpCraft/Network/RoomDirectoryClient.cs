using System.Net;
using System.Net.Sockets;
using LiteNetLib;
using LiteNetLib.Utils;
using RoomNet;

namespace CSharpCraft.Network;

/// <summary>
/// The game's connection to the shared room server: it publishes the room we are hosting and asks for
/// the rooms everyone else is hosting.
/// </summary>
/// <remarks>
/// <para>
/// Polled rather than event-driven, like the rest of the network layer: <see cref="Poll"/> once per
/// frame and read <see cref="Listings"/> whenever it is needed.
/// </para>
/// <para>
/// The connection <em>is</em> the lease on a published room, which is why <see cref="Withdraw"/> drops
/// the link rather than sending a message and why a dropped link unlists the room on its own.
/// </para>
/// </remarks>
internal sealed class RoomDirectoryClient : IRoomDirectory, IDisposable
{
    /// <summary>
    /// How long a silent directory is given before it is called unreachable - both while waiting for an
    /// answer to our handshake and, once connected, while waiting for a keepalive. Shorter than the room
    /// transport's timeout because this is a control channel that carries a heartbeat every few seconds;
    /// a player waiting on a browser should be told it is unavailable, not left guessing.
    /// </summary>
    private const int UnreachableTimeoutMs = 3000;

    /// <summary>How long to wait after a failure before trying the directory again.</summary>
    private const int RetryIntervalMs = 2000;

    private readonly EventBasedNetListener _listener = new();
    private readonly NetManager _manager;
    private readonly NetDataWriter _writer = new();
    private readonly string? _host;
    private readonly int _port;
    private RoomAdvertisement? _pendingPublish;
    private bool _pendingListRequest;
    private bool _started;
    private long _lastAttemptMs;

    internal RoomDirectoryClient(string? host, int port)
    {
        _host = string.IsNullOrWhiteSpace(host) ? null : host;
        _port = port;

        _manager = new NetManager(_listener) { AutoRecycle = true, DisconnectTimeout = UnreachableTimeoutMs };

        _listener.PeerConnectedEvent += OnPeerConnected;
        _listener.PeerDisconnectedEvent += OnPeerDisconnected;
        _listener.NetworkErrorEvent += OnNetworkError;
        _listener.NetworkReceiveEvent += (_, reader, _, _) => OnNetworkReceive(reader);

        Status = _host is null || _port <= 0 ? RoomDirectoryStatus.NotConfigured : RoomDirectoryStatus.Idle;
    }

    public RoomDirectoryStatus Status { get; private set; }

    public bool PublishRejected { get; private set; }

    public string? FailureReason { get; private set; }

    public IReadOnlyList<RoomAdvertisement> Listings { get; private set; } = [];

    // --------------------------------------------------------------------------
    #region Requests
    // --------------------------------------------------------------------------

    public void RequestListings()
    {
        if (Status is RoomDirectoryStatus.NotConfigured) return;

        _pendingListRequest = true;
        Flush();
    }

    public void Publish(RoomAdvertisement room)
    {
        if (Status is RoomDirectoryStatus.NotConfigured) return;

        _pendingPublish = room;

        // A refusal is not final - the directory may have room by the next heartbeat - so clear it
        // here and let the server refuse again if it still cannot take us.
        PublishRejected = false;
        Flush();
    }

    public void Withdraw()
    {
        _pendingPublish = null;
        _pendingListRequest = false;
        Listings = [];

        if (Status is RoomDirectoryStatus.NotConfigured) return;

        Stop();
        Status = RoomDirectoryStatus.Idle;
        FailureReason = null;

        // A deliberate withdrawal is not a failure, so the next request may connect at once.
        _lastAttemptMs = 0;
    }

    public void Poll()
    {
        if (_started) _manager.PollEvents();

        long now = Environment.TickCount64;

        // An outgoing handshake that is never answered is not reported or timed out by LiteNetLib, so
        // the deadline is ours: without it a browser would sit on "connecting" forever.
        if (Status is RoomDirectoryStatus.Connecting && now - _lastAttemptMs >= UnreachableTimeoutMs)
            FailLink("could not reach the room directory.");

        // Nothing to say and nothing asked for: staying connected would only burn a socket.
        if (_pendingPublish is null && !_pendingListRequest) return;

        Connect();
        Flush();
    }

    public void Dispose() => Stop();

    // --------------------------------------------------------------------------
    #endregion
    #region Connection
    // --------------------------------------------------------------------------

    /// <summary>
    /// Opens the link if there is not one already, retrying failures at a fixed interval. The retry wait
    /// also follows a failed attempt, which is what keeps a failure observable instead of being erased by
    /// the next attempt in the same frame.
    /// </summary>
    private void Connect()
    {
        if (Status is RoomDirectoryStatus.Connecting or RoomDirectoryStatus.Connected) return;

        long now = Environment.TickCount64;
        if (now - _lastAttemptMs < RetryIntervalMs) return;

        _lastAttemptMs = now;

        // A previous attempt may have left a socket behind, and Start refuses to reuse one.
        Stop();

        if (!_manager.Start(0))
        {
            FailLink("could not open a socket for the room directory.");
            return;
        }

        _started = true;
        Status = RoomDirectoryStatus.Connecting;
        FailureReason = null;

        try
        {
            _manager.Connect(_host!, _port, RoomLink.ConnectionKey);
        }
        catch (Exception exception) when (exception is SocketException or ArgumentException)
        {
            // An unresolvable or malformed address - worth reporting rather than retrying forever.
            FailLink($"'{_host}' is not a usable room directory address.");
        }
    }

    /// <summary>Gives up on the link and closes the socket, leaving the retry wait to run out first.</summary>
    private void FailLink(string reason)
    {
        _lastAttemptMs = Environment.TickCount64;
        Stop();
        Status = RoomDirectoryStatus.Failed;
        FailureReason = reason;
    }

    private void Stop()
    {
        if (!_started) return;

        // Cleared before stopping: the stop itself raises a disconnect, and a deliberate close must
        // not be reported as a lost directory.
        _started = false;
        _manager.Stop();
    }

    /// <summary>Sends whatever is waiting, if a directory is listening for it.</summary>
    private void Flush()
    {
        if (_manager.ConnectedPeersCount == 0 || _manager.FirstPeer is not { } peer) return;

        if (_pendingPublish is { } room)
        {
            _pendingPublish = null;
            DirectoryProtocol.WriteRegister(_writer, room);
            peer.Send(_writer, 0, DeliveryMethod.ReliableOrdered);
        }

        if (_pendingListRequest)
        {
            _pendingListRequest = false;
            DirectoryProtocol.WriteListRooms(_writer);
            peer.Send(_writer, 0, DeliveryMethod.ReliableOrdered);
        }
    }

    // --------------------------------------------------------------------------
    #endregion
    #region Transport events
    // --------------------------------------------------------------------------

    private void OnPeerConnected(NetPeer peer)
    {
        Status = RoomDirectoryStatus.Connected;
        FailureReason = null;

        // Anything queued before the link existed only became sendable now.
        Flush();
    }

    private void OnPeerDisconnected(NetPeer peer, DisconnectInfo info)
    {
        // Withdraw and Dispose stop the manager first, so a disconnect here is always a real loss.
        if (!_started) return;

        FailLink($"lost the room directory ({info.Reason}).");
    }

    private void OnNetworkError(IPEndPoint endPoint, SocketError error)
    {
        // Only worth acting on before the link is up: that is the "nothing is listening" case. Once
        // connected, a stray socket error is not a reason to tear down a link carrying rooms. The
        // socket is left alone here because this runs inside event dispatch.
        if (Status is not RoomDirectoryStatus.Connecting) return;

        _lastAttemptMs = Environment.TickCount64;
        Status = RoomDirectoryStatus.Failed;
        FailureReason = $"could not reach the room directory ({error}).";
    }

    private void OnNetworkReceive(NetDataReader reader)
    {
        // Dispatch on the peeked type: the TryRead* helpers consume bytes before they can tell a
        // message is not theirs, so trying them in turn would corrupt the stream.
        if (!DirectoryProtocol.TryPeekType(reader, out byte type)) return;

        if (type == DirectoryProtocol.RoomListType
            && DirectoryProtocol.TryReadRoomList(reader, out IReadOnlyList<RoomAdvertisement> rooms))
        {
            Listings = rooms;
            return;
        }

        if (type == DirectoryProtocol.RegisterRejectedType
            && DirectoryProtocol.TryReadRegisterRejected(reader))
        {
            PublishRejected = true;
            FailureReason = "the room directory is full, so this room is not listed.";
        }
    }

    // --------------------------------------------------------------------------
    #endregion
}
