namespace RoomNet;

/// <summary>
/// The part of the room protocol both sides must agree on: the key every peer presents, the port
/// the directory listens on, and the leases that decide how long a silent room stays reachable.
/// </summary>
/// <remarks>
/// These live here rather than in either project so the server's expiries and the client's
/// heartbeats cannot drift apart. A heartbeat slower than its lease unlists a room that is still
/// being hosted, and the failure is invisible from both ends.
/// </remarks>
public static class RoomLink
{
    /// <summary>Every peer, host and directory connection must present this key.</summary>
    public const string ConnectionKey = "CSharpCraft-Room-V2";

    /// <summary>The UDP port a room server listens on.</summary>
    public const int DefaultPort = 47778;

    /// <summary>How long the directory keeps a room that has gone quiet.</summary>
    public static readonly TimeSpan RoomLease = TimeSpan.FromSeconds(30);

    /// <summary>How long the punch table remembers a room token that has gone quiet.</summary>
    public static readonly TimeSpan PunchLease = TimeSpan.FromMinutes(10);

    /// <summary>How often a host re-publishes its room. Comfortably inside <see cref="RoomLease"/>.</summary>
    public static readonly TimeSpan RoomRefreshInterval = TimeSpan.FromSeconds(10);

    /// <summary>How often a host re-announces itself. Comfortably inside <see cref="PunchLease"/>.</summary>
    public static readonly TimeSpan PunchRefreshInterval = TimeSpan.FromMinutes(3);
}

