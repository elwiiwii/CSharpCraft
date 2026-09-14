namespace CSharpCraft.Network;

internal static class NetworkConfig
{
    internal const int DefaultHostPort = 47777;
    internal const int DefaultMaxPlayers = 8;
    internal const int RoomCodeLength = 6;
    internal const string ConnectionKey = "CSharpCraft-Room-V1";
}

internal sealed record RoomNetworkSettings(
    int MaxPlayers = NetworkConfig.DefaultMaxPlayers,
    string? PunchServerHost = null,
    int PunchServerPort = 0);
