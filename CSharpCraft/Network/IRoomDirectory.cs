using RoomNet;

namespace CSharpCraft.Network;

internal enum RoomDirectoryStatus
{
    /// <summary>No usable server address, so there is nothing to list and nowhere to publish.</summary>
    NotConfigured,
    Idle,
    Connecting,
    Connected,
    Failed,
}

/// <summary>
/// The shared room server as the game sees it: the public rooms a player can browse, and the slot a
/// host occupies to appear in that list.
/// </summary>
/// <remarks>
/// Polled like the rest of the network layer - call <see cref="Poll"/> once per frame and read
/// <see cref="Listings"/> whenever the result is needed. This is an interface so scenes can be
/// driven by a fake instead of a real socket.
/// </remarks>
internal interface IRoomDirectory
{
    RoomDirectoryStatus Status { get; }

    /// <summary>
    /// True when the server refused our room, which leaves it joinable by code but absent from the
    /// browser. Cleared by the next publish, so a directory that frees up recovers on its own.
    /// </summary>
    bool PublishRejected { get; }

    /// <summary>Why the link failed or the room was refused, for display. Null while all is well.</summary>
    string? FailureReason { get; }

    /// <summary>The rooms from the most recent list the server sent; empty until one arrives.</summary>
    IReadOnlyList<RoomAdvertisement> Listings { get; }

    /// <summary>Asks the server for the public rooms. Safe to call every frame.</summary>
    void RequestListings();

    /// <summary>Publishes or refreshes our room. Safe to call repeatedly, which is how it stays fresh.</summary>
    void Publish(RoomAdvertisement room);

    /// <summary>Withdraws our room. The connection is the lease, so this also drops the link.</summary>
    void Withdraw();

    void Poll();
}
