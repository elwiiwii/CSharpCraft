using RoomNet;

namespace CSharpCraft.Network;

internal static class NetworkConfig
{
    internal const int DefaultHostPort = 47777;
    internal const int DefaultMaxPlayers = 8;
    internal const int RoomCodeLength = 6;
    internal const string DefaultRoomName = "custom room";
    internal const int MaxRoomNameLength = 16;

    /// <summary>
    /// Where the room directory and punch server runs. Defaults to a server on this machine so two
    /// local instances can find each other with no configuration; <c>general.json</c> overrides it.
    /// </summary>
    internal const string DefaultDirectoryHost = "127.0.0.1";
    internal const int DefaultDirectoryPort = RoomLink.DefaultPort;
}

/// <summary>
/// Everything a room session needs to know before it starts. One endpoint covers both jobs the
/// server does - listing public rooms and introducing peers - because they are the same process.
/// </summary>
internal sealed record RoomNetworkSettings(
    int MaxPlayers = NetworkConfig.DefaultMaxPlayers,
    string? DirectoryHost = NetworkConfig.DefaultDirectoryHost,
    int DirectoryPort = NetworkConfig.DefaultDirectoryPort,
    string RoomName = NetworkConfig.DefaultRoomName,
    bool RequiresCode = true);

