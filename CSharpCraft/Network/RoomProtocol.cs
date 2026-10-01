using LiteNetLib.Utils;

namespace CSharpCraft.Network;

/// <summary>
/// Wire format for the custom-room lobby. Each message is a type byte followed by its
/// payload, written into a reusable <see cref="NetDataWriter"/>.
/// </summary>
/// <remarks>
/// The protocol is deliberately minimal because the host is authoritative: clients send
/// intent (<see cref="WriteSetReady"/>) and the host answers with the whole roster
/// (<see cref="WriteSnapshot"/>), so there is no partial state to reconcile. Every
/// <c>TryRead</c> method is defensive — a malformed or truncated packet returns
/// <c>false</c> rather than throwing, because the bytes come from the network.
/// </remarks>
internal static class RoomProtocol
{
    // Player numbers travel as a single byte, so 255 is the max
    internal const int MaxPlayers = byte.MaxValue;

    internal const byte WelcomeType = 1;
    internal const byte SnapshotType = 2;
    internal const byte SetReadyType = 3;

    /// <summary>
    /// Reads the leading message type <em>without consuming it</em>, so a receiver can dispatch
    /// to the matching reader.
    /// </summary>
    /// <remarks>
    /// Dispatching matters: the <c>TryRead</c> methods consume bytes before they can tell the
    /// message is not theirs, so trying them in turn would corrupt the stream.
    /// </remarks>
    /// <returns><c>false</c> for an empty message or one whose type this build does not know.</returns>
    internal static bool TryPeekType(NetDataReader reader, out byte type)
    {
        ArgumentNullException.ThrowIfNull(reader);
        type = 0;

        if (reader.AvailableBytes < 1) return false;

        byte candidate = reader.PeekByte();
        if (candidate is not (WelcomeType or SnapshotType or SetReadyType)) return false;

        type = candidate;
        return true;
    }

    // --------------------------------------------------------------------------
    #region Welcome -- host tells a joiner which player number it got
    // --------------------------------------------------------------------------

    internal static void WriteWelcome(NetDataWriter writer, int playerNumber, RoomInfo room)
    {
        ArgumentNullException.ThrowIfNull(writer);
        if (playerNumber is < 1 or > MaxPlayers)
        {
            throw new ArgumentOutOfRangeException(nameof(playerNumber), playerNumber,
                $"Player number must be between 1 and {MaxPlayers}.");
        }

        ThrowIfRoomNameUnsendable(room.Name);

        writer.Reset();
        writer.Put(WelcomeType);
        writer.Put((byte)playerNumber);
        writer.Put(room.Name);
        writer.Put(room.RequiresCode);
    }

    internal static bool TryReadWelcome(NetDataReader reader, out int playerNumber, out RoomInfo room)
    {
        ArgumentNullException.ThrowIfNull(reader);
        playerNumber = 0;
        room = default;

        if (!reader.TryGetByte(out byte type) || type != WelcomeType) return false;
        if (!reader.TryGetByte(out byte number)) return false;
        if (!reader.TryGetString(out string name)) return false;
        if (!reader.TryGetBool(out bool requiresCode)) return false;

        // TryGetString allocates whatever length the sender claimed, so bound it before trusting it.
        if (!IsSendableRoomName(name)) return false;

        playerNumber = number;
        room = new RoomInfo(name, requiresCode);
        return true;
    }

    private static bool IsSendableRoomName(string? name)
        => !string.IsNullOrWhiteSpace(name) && name.Length <= NetworkConfig.MaxRoomNameLength;

    private static void ThrowIfRoomNameUnsendable(string name)
    {
        if (!IsSendableRoomName(name))
        {
            throw new ArgumentException(
                $"A room name must be 1-{NetworkConfig.MaxRoomNameLength} characters.", nameof(name));
        }
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Snapshot -- host broadcasts the whole roster
    // --------------------------------------------------------------------------

    internal static void WriteSnapshot(NetDataWriter writer, IReadOnlyList<PlayerSlot> slots)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(slots);
        if (slots.Count > MaxPlayers)
        {
            throw new ArgumentException(
                $"A room can hold at most {MaxPlayers} players.", nameof(slots));
        }

        writer.Reset();
        writer.Put(SnapshotType);
        writer.Put((byte)slots.Count);

        foreach (PlayerSlot slot in slots)
        {
            writer.Put((byte)slot.Number);
            writer.Put(slot.IsHost);
            writer.Put(slot.IsReady);
        }
    }

    internal static bool TryReadSnapshot(NetDataReader reader, out IReadOnlyList<PlayerSlot> slots)
    {
        ArgumentNullException.ThrowIfNull(reader);
        slots = [];

        if (!reader.TryGetByte(out byte type) || type != SnapshotType) return false;
        if (!reader.TryGetByte(out byte count)) return false;

        var result = new List<PlayerSlot>(count);
        for (int i = 0; i < count; i++)
        {
            if (!reader.TryGetByte(out byte number)) return false;
            if (!reader.TryGetBool(out bool isHost)) return false;
            if (!reader.TryGetBool(out bool isReady)) return false;

            result.Add(new PlayerSlot(number, isHost, isReady));
        }

        slots = result;
        return true;
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region SetReady -- client asks the host to flip its readiness
    // --------------------------------------------------------------------------

    internal static void WriteSetReady(NetDataWriter writer, bool ready)
    {
        ArgumentNullException.ThrowIfNull(writer);

        writer.Reset();
        writer.Put(SetReadyType);
        writer.Put(ready);
    }

    internal static bool TryReadSetReady(NetDataReader reader, out bool ready)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ready = false;

        if (!reader.TryGetByte(out byte type) || type != SetReadyType) return false;
        if (!reader.TryGetBool(out ready)) return false;

        return true;
    }

    // --------------------------------------------------------------------------
    #endregion
}
