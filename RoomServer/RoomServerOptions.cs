using RoomNet;

namespace RoomServer;

public sealed record RoomServerOptions(
    int Port = RoomLink.DefaultPort,
    int RoomCapacity = RoomServerOptions.DefaultRoomCapacity,
    int PunchCapacity = RoomServerOptions.DefaultPunchCapacity,
    TimeSpan? RoomTimeToLive = null,
    TimeSpan? PunchTimeToLive = null,
    string ConnectionKey = RoomLink.ConnectionKey)
{
    public const int DefaultRoomCapacity = 64;
    public const int DefaultPunchCapacity = 2048;
    public static readonly TimeSpan DefaultRoomTimeToLive = RoomLink.RoomLease;
    public static readonly TimeSpan DefaultPunchTimeToLive = RoomLink.PunchLease;
    public TimeSpan RoomTtl => RoomTimeToLive ?? DefaultRoomTimeToLive;
    public TimeSpan PunchTtl => PunchTimeToLive ?? DefaultPunchTimeToLive;
}
