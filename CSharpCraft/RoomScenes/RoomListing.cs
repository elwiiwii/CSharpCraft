using RoomNet;

namespace CSharpCraft.RoomScenes;

/// <summary>
/// One row of the room browser: the parts of a published room the list actually shows, plus the token
/// needed to join it. Kept apart from <see cref="RoomAdvertisement"/> so the screens do not have to
/// know the wire format, the same way a roster row is a projection of a player slot.
/// </summary>
internal readonly record struct RoomListing(
    string Token,
    string Name,
    bool RequiresCode,
    int PlayerCount,
    int MaxPlayers)
{
    internal static RoomListing From(RoomAdvertisement room) => new(
        Token: room.Token,
        Name: room.Name,
        RequiresCode: room.RequiresCode,
        PlayerCount: room.PlayerCount,
        MaxPlayers: room.MaxPlayers);

    internal static IReadOnlyList<RoomListing> From(IReadOnlyList<RoomAdvertisement> rooms)
    {
        ArgumentNullException.ThrowIfNull(rooms);

        return [.. rooms.Select(From)];
    }
}

