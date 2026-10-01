namespace RoomNet;

public readonly record struct RoomAdvertisement(
    string Token,
    string Name,
    int PlayerCount,
    int MaxPlayers,
    bool RequiresCode);
