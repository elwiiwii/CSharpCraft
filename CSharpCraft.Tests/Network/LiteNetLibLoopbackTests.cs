using System.Diagnostics;
using FluentAssertions;
using LiteNetLib;
using LiteNetLib.Utils;
using Xunit;

namespace CSharpCraft.Tests.Network;

/// <summary>
/// Phase 0 transport spike. Verifies that LiteNetLib 2.1 can bind a UDP socket, accept a
/// localhost connection, deliver reliable messages in both directions, and report a
/// disconnect on this platform, before the room layer is built on top of it.
/// Pure networking — no FNA graphics or audio required.
/// </summary>
public sealed class LiteNetLibLoopbackTests
{
    private const string AppKey = "CSharpCraftTest";
    private const int MaxMessageLength = 256;
    private const int PumpTimeoutMs = 5000;
    private const int PumpIntervalMs = 10;

    // --------------------------------------------------------------------------
    #region Connect
    // --------------------------------------------------------------------------

    [Fact]
    public void Connect_EstablishesPeerOnBothSides_OverLocalhost()
    {
        using TestPeer host = new();
        using TestPeer client = new();

        Connect(host, client);

        host.ConnectedPeersCount.Should().Be(1);
        client.ConnectedPeersCount.Should().Be(1);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Reliable delivery
    // --------------------------------------------------------------------------

    [Fact]
    public void Send_DeliversMessage_FromHostToClient()
    {
        using TestPeer host = new();
        using TestPeer client = new();
        Connect(host, client);

        host.SendToPeer("hello-from-host");

        PumpUntil(() => client.Received.Count == 1, host, client)
            .Should().BeTrue($"the client should receive the message within {PumpTimeoutMs}ms");

        client.Received.Should().ContainSingle().Which.Should().Be("hello-from-host");
    }

    [Fact]
    public void Send_DeliversMessage_FromClientToHost()
    {
        using TestPeer host = new();
        using TestPeer client = new();
        Connect(host, client);

        client.SendToPeer("hello-from-client");

        PumpUntil(() => host.Received.Count == 1, host, client)
            .Should().BeTrue($"the host should receive the message within {PumpTimeoutMs}ms");

        host.Received.Should().ContainSingle().Which.Should().Be("hello-from-client");
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Disconnect
    // --------------------------------------------------------------------------

    [Fact]
    public void Disconnect_NotifiesHost_WhenClientLeaves()
    {
        using TestPeer host = new();
        using TestPeer client = new();
        Connect(host, client);

        client.DisconnectFromPeer();

        PumpUntil(() => host.DisconnectCount == 1, host, client)
            .Should().BeTrue($"the host should observe the disconnect within {PumpTimeoutMs}ms");

        host.ConnectedPeersCount.Should().Be(0);
        host.LastDisconnectReason.Should().Be(DisconnectReason.RemoteConnectionClose);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Test harness
    // --------------------------------------------------------------------------

    private static void Connect(TestPeer host, TestPeer client)
    {
        host.Start().Should().BeTrue("the host socket should bind to an ephemeral local port");
        client.Start();
        client.ConnectTo(host.LocalPort);

        PumpUntil(() => host.ConnectedPeersCount == 1 && client.ConnectedPeersCount == 1, host, client)
            .Should().BeTrue($"both peers should connect within {PumpTimeoutMs}ms");
    }

    /// <summary>
    /// Pumps every peer until <paramref name="condition"/> holds or the timeout elapses.
    /// </summary>
    /// <returns><c>true</c> when the condition was met before the timeout.</returns>
    private static bool PumpUntil(Func<bool> condition, params TestPeer[] peers)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        while (!condition())
        {
            if (stopwatch.ElapsedMilliseconds >= PumpTimeoutMs) return false;

            foreach (TestPeer peer in peers) peer.Poll();
            Thread.Sleep(PumpIntervalMs);
        }

        return true;
    }

    /// <summary>
    /// Minimal LiteNetLib wrapper that binds an ephemeral UDP port on localhost and records
    /// connection, message and disconnect events so tests can pump and assert on them.
    /// </summary>
    private sealed class TestPeer : IDisposable
    {
        private readonly EventBasedNetListener _listener = new();

        internal TestPeer()
        {
            Manager = new NetManager(_listener) { DisconnectTimeout = 1000 };

            _listener.ConnectionRequestEvent += request => request.AcceptIfKey(AppKey);
            _listener.PeerDisconnectedEvent += (_, info) =>
            {
                DisconnectCount++;
                LastDisconnectReason = info.Reason;
            };
            _listener.NetworkReceiveEvent += (_, reader, _, _) =>
                Received.Enqueue(reader.GetString(MaxMessageLength));
        }

        private NetManager Manager { get; }

        internal int LocalPort => Manager.LocalPort;
        internal int ConnectedPeersCount => Manager.ConnectedPeersCount;
        internal int DisconnectCount { get; private set; }
        internal DisconnectReason? LastDisconnectReason { get; private set; }
        internal Queue<string> Received { get; } = new();

        internal bool Start() => Manager.Start(0);

        internal void ConnectTo(int port) => Manager.Connect("127.0.0.1", port, AppKey);

        internal void SendToPeer(string message)
        {
            NetDataWriter writer = new();
            writer.Put(message);
            Manager.FirstPeer!.Send(writer, 0, DeliveryMethod.ReliableOrdered);
        }

        internal void DisconnectFromPeer() => Manager.DisconnectPeer(Manager.FirstPeer!);

        internal void Poll() => Manager.PollEvents();

        public void Dispose() => Manager.Stop();
    }

    // --------------------------------------------------------------------------
    #endregion
}
