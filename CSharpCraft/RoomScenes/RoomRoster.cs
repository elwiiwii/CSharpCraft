using CSharpCraft.Network;

namespace CSharpCraft.RoomScenes;

internal readonly record struct RosterRow(
    string Name,
    bool IsSelf,
    bool IsReady,
    bool IsCreator,
    bool IsAdmin,
    bool IsHost,
    bool IsSpectator);

internal static class RoomRoster
{
    internal static RosterRow Describe(PlayerSlot slot, int? localPlayerNumber)
        => new(
            Name: RoomDisplay.PlayerLabel(slot.Number),
            IsSelf: slot.Number == localPlayerNumber,
            IsReady: slot.IsReady,
            IsCreator: slot.IsHost,
            IsAdmin: slot.IsHost,
            IsHost: slot.IsHost,
            IsSpectator: false);

    internal static IReadOnlyList<RosterRow> Describe(IReadOnlyList<PlayerSlot> slots, int? localPlayerNumber)
    {
        ArgumentNullException.ThrowIfNull(slots);

        return [.. slots.Select(slot => Describe(slot, localPlayerNumber))];
    }
}
