using LiteNetLib.Utils;

namespace RoomNet;

public static class DirectoryProtocol
{
    public const byte RegisterType = 1;
    public const byte ListRoomsType = 2;
    public const byte RoomListType = 3;
    public const byte RegisterRejectedType = 4;
    public const int MaxTokenLength = 64;
    public const int MaxNameLength = 64;
    public const int MaxRoomsPerList = 200;

    // --------------------------------------------------------------------------
    #region Shared
    // --------------------------------------------------------------------------

    public static bool TryPeekType(NetDataReader reader, out byte type)
    {
        ArgumentNullException.ThrowIfNull(reader);
        type = 0;

        if (reader.AvailableBytes < 1) return false;

        byte candidate = reader.PeekByte();
        if (candidate is not (RegisterType or ListRoomsType or RoomListType or RegisterRejectedType))
        {
            return false;
        }

        type = candidate;
        return true;
    }

    public static bool IsSendable(RoomAdvertisement room)
        => !string.IsNullOrWhiteSpace(room.Token)
        && room.Token.Length <= MaxTokenLength
        && !string.IsNullOrWhiteSpace(room.Name)
        && room.Name.Length <= MaxNameLength
        && room.MaxPlayers is >= 1 and <= byte.MaxValue
        && room.PlayerCount is >= 0 and <= byte.MaxValue
        && room.PlayerCount <= room.MaxPlayers;

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Register -- host publishes or refreshes its room
    // --------------------------------------------------------------------------

    public static void WriteRegister(NetDataWriter writer, RoomAdvertisement room)
    {
        ArgumentNullException.ThrowIfNull(writer);
        if (!IsSendable(room))
        {
            throw new ArgumentException("The room advertisement is not sendable.", nameof(room));
        }

        writer.Reset();
        writer.Put(RegisterType);
        WriteRoomBody(writer, room);
    }

    public static bool TryReadRegister(NetDataReader reader, out RoomAdvertisement room)
    {
        ArgumentNullException.ThrowIfNull(reader);
        room = default;

        if (!reader.TryGetByte(out byte type) || type != RegisterType) return false;
        if (!TryReadRoomBody(reader, out RoomAdvertisement candidate)) return false;

        room = candidate;
        return true;
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region ListRooms -- player asks for the published rooms
    // --------------------------------------------------------------------------

    public static void WriteListRooms(NetDataWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);

        writer.Reset();
        writer.Put(ListRoomsType);
    }

    public static bool TryReadListRooms(NetDataReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        return reader.TryGetByte(out byte type) && type == ListRoomsType;
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region RoomList -- server answers with the published rooms
    // --------------------------------------------------------------------------

    public static void WriteRoomList(NetDataWriter writer, IReadOnlyList<RoomAdvertisement> rooms)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(rooms);
        if (rooms.Count > MaxRoomsPerList)
        {
            throw new ArgumentException(
                $"A room list holds at most {MaxRoomsPerList} rooms.", nameof(rooms));
        }

        // Validated before anything is written, so a bad entry cannot leave a half-written packet.
        foreach (RoomAdvertisement room in rooms)
        {
            if (!IsSendable(room))
            {
                throw new ArgumentException(
                    "One of the rooms in the list is not sendable.", nameof(rooms));
            }
        }

        writer.Reset();
        writer.Put(RoomListType);
        writer.Put((byte)rooms.Count);

        foreach (RoomAdvertisement room in rooms)
            WriteRoomBody(writer, room);
    }

    public static bool TryReadRoomList(NetDataReader reader, out IReadOnlyList<RoomAdvertisement> rooms)
    {
        ArgumentNullException.ThrowIfNull(reader);
        rooms = [];

        if (!reader.TryGetByte(out byte type) || type != RoomListType) return false;
        if (!reader.TryGetByte(out byte count)) return false;
        if (count > MaxRoomsPerList) return false;

        var listed = new List<RoomAdvertisement>(count);
        for (int i = 0; i < count; i++)
        {
            if (!TryReadRoomBody(reader, out RoomAdvertisement room)) return false;

            listed.Add(room);
        }

        rooms = listed;
        return true;
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region RegisterRejected -- the directory would not take the room
    // --------------------------------------------------------------------------

    public static void WriteRegisterRejected(NetDataWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);

        writer.Reset();
        writer.Put(RegisterRejectedType);
    }

    public static bool TryReadRegisterRejected(NetDataReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        return reader.TryGetByte(out byte type) && type == RegisterRejectedType;
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Helpers
    // --------------------------------------------------------------------------

    private static void WriteRoomBody(NetDataWriter writer, RoomAdvertisement room)
    {
        writer.Put(room.Token);
        writer.Put(room.Name);
        writer.Put((byte)room.PlayerCount);
        writer.Put((byte)room.MaxPlayers);
        writer.Put(room.RequiresCode);
    }

    private static bool TryReadRoomBody(NetDataReader reader, out RoomAdvertisement room)
    {
        room = default;

        if (!reader.TryGetString(out string token)) return false;
        if (!reader.TryGetString(out string name)) return false;
        if (!reader.TryGetByte(out byte playerCount)) return false;
        if (!reader.TryGetByte(out byte maxPlayers)) return false;
        if (!reader.TryGetBool(out bool requiresCode)) return false;

        RoomAdvertisement candidate = new(token, name, playerCount, maxPlayers, requiresCode);

        // The sender may be hostile where the writer was not, so re-check rather than trust.
        if (!IsSendable(candidate)) return false;

        room = candidate;
        return true;
    }

    // --------------------------------------------------------------------------
    #endregion
}
