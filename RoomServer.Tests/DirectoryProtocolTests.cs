using FluentAssertions;
using LiteNetLib.Utils;
using RoomNet;
using Xunit;

namespace RoomServer.Tests;

/// <summary>
/// Wire format for the room directory. Like the game's room protocol: a type byte then a payload,
/// and every reader is defensive because the bytes come off the network.
/// </summary>
public sealed class DirectoryProtocolTests
{
    private static RoomAdvertisement Room(
        string token = "abc123",
        string name = "custom room",
        int players = 1,
        int maxPlayers = 8,
        bool requiresCode = true)
        => new(token, name, players, maxPlayers, requiresCode);

    private static NetDataReader ReadBack(NetDataWriter writer)
    {
        var reader = new NetDataReader();
        reader.SetSource(writer.Data, 0, writer.Length);
        return reader;
    }

    // --------------------------------------------------------------------------
    #region Register
    // --------------------------------------------------------------------------

    [Fact]
    public void Register_RoundTripsEveryField()
    {
        var writer = new NetDataWriter();
        RoomAdvertisement room = Room();

        DirectoryProtocol.WriteRegister(writer, room);

        DirectoryProtocol.TryReadRegister(ReadBack(writer), out RoomAdvertisement read).Should().BeTrue();
        read.Should().Be(room);
    }

    [Theory]
    [InlineData("", "custom room", 1, 8)]       // unnamed token
    [InlineData("  ", "custom room", 1, 8)]     // whitespace token
    [InlineData("abc123", "", 1, 8)]            // unnamed room
    [InlineData("abc123", "custom room", 1, 0)] // a room that can hold nobody
    [InlineData("abc123", "custom room", 9, 8)] // more players than capacity
    public void WriteRegister_ThrowsArgumentException_ForUnsendableRoom(
        string token, string name, int players, int maxPlayers)
    {
        var writer = new NetDataWriter();

        var act = () => DirectoryProtocol.WriteRegister(writer, Room(token, name, players, maxPlayers));

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void WriteRegister_ThrowsArgumentException_ForOverlongToken()
    {
        var writer = new NetDataWriter();
        string token = new('a', DirectoryProtocol.MaxTokenLength + 1);

        var act = () => DirectoryProtocol.WriteRegister(writer, Room(token: token));

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void WriteRegister_ThrowsArgumentException_ForOverlongName()
    {
        var writer = new NetDataWriter();
        string name = new('a', DirectoryProtocol.MaxNameLength + 1);

        var act = () => DirectoryProtocol.WriteRegister(writer, Room(name: name));

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void TryReadRegister_ReturnsFalse_WhenMessageTypeIsNotRegister()
    {
        var writer = new NetDataWriter();
        DirectoryProtocol.WriteListRooms(writer);

        DirectoryProtocol.TryReadRegister(ReadBack(writer), out _).Should().BeFalse();
    }

    [Fact]
    public void TryReadRegister_ReturnsFalse_WhenPayloadIsTruncated()
    {
        var writer = new NetDataWriter();
        writer.Put(DirectoryProtocol.RegisterType);
        writer.Put("abc123"); // token only

        DirectoryProtocol.TryReadRegister(ReadBack(writer), out _).Should().BeFalse();
    }

    [Fact]
    public void TryReadRegister_ReturnsFalse_WhenSenderClaimsMorePlayersThanCapacity()
    {
        // Hand-built, because the writer refuses to produce this - a hostile peer might not.
        var writer = new NetDataWriter();
        writer.Put(DirectoryProtocol.RegisterType);
        writer.Put("abc123");
        writer.Put("custom room");
        writer.Put((byte)99);
        writer.Put((byte)8);
        writer.Put(true);

        DirectoryProtocol.TryReadRegister(ReadBack(writer), out _).Should().BeFalse();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region ListRooms
    // --------------------------------------------------------------------------

    [Fact]
    public void ListRooms_RoundTrips()
    {
        var writer = new NetDataWriter();

        DirectoryProtocol.WriteListRooms(writer);

        DirectoryProtocol.TryReadListRooms(ReadBack(writer)).Should().BeTrue();
    }

    [Fact]
    public void TryReadListRooms_ReturnsFalse_WhenMessageTypeIsNotAListRequest()
    {
        var writer = new NetDataWriter();
        DirectoryProtocol.WriteRegister(writer, Room());

        DirectoryProtocol.TryReadListRooms(ReadBack(writer)).Should().BeFalse();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region RoomList
    // --------------------------------------------------------------------------

    [Fact]
    public void RoomList_RoundTripsEmptyList()
    {
        var writer = new NetDataWriter();

        DirectoryProtocol.WriteRoomList(writer, []);

        DirectoryProtocol.TryReadRoomList(ReadBack(writer), out var rooms).Should().BeTrue();
        rooms.Should().BeEmpty();
    }

    [Fact]
    public void RoomList_RoundTripsEveryRoomInOrder()
    {
        var writer = new NetDataWriter();
        RoomAdvertisement[] rooms =
        [
            Room(token: "aaa111", name: "friday race", players: 3, maxPlayers: 8, requiresCode: false),
            Room(token: "bbb222", name: "chill build", players: 1, maxPlayers: 4, requiresCode: true),
        ];

        DirectoryProtocol.WriteRoomList(writer, rooms);

        DirectoryProtocol.TryReadRoomList(ReadBack(writer), out var read).Should().BeTrue();
        read.Should().Equal(rooms);
    }

    [Fact]
    public void WriteRoomList_ThrowsArgumentException_ForMoreRoomsThanAListHolds()
    {
        var writer = new NetDataWriter();
        RoomAdvertisement[] tooMany = [.. Enumerable.Range(0, DirectoryProtocol.MaxRoomsPerList + 1)
            .Select(i => Room(token: $"room{i:0000}"))];

        var act = () => DirectoryProtocol.WriteRoomList(writer, tooMany);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void TryReadRoomList_ReturnsFalse_WhenTheCountExceedsWhatAListHolds()
    {
        var writer = new NetDataWriter();
        writer.Put(DirectoryProtocol.RoomListType);
        writer.Put((byte)200); // claims a full list, supplies none

        DirectoryProtocol.TryReadRoomList(ReadBack(writer), out var rooms).Should().BeFalse();
        rooms.Should().BeEmpty();
    }

    [Fact]
    public void TryReadRoomList_ReturnsFalse_WhenTruncatedMidEntry()
    {
        var writer = new NetDataWriter();
        writer.Put(DirectoryProtocol.RoomListType);
        writer.Put((byte)2);
        writer.Put("abc123"); // token only, then the packet ends

        DirectoryProtocol.TryReadRoomList(ReadBack(writer), out _).Should().BeFalse();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region TryPeekType
    // --------------------------------------------------------------------------

    [Fact]
    public void TryPeekType_ReturnsType_WithoutConsumingTheMessage()
    {
        var writer = new NetDataWriter();
        DirectoryProtocol.WriteRegister(writer, Room());
        NetDataReader reader = ReadBack(writer);

        DirectoryProtocol.TryPeekType(reader, out byte type).Should().BeTrue();
        type.Should().Be(DirectoryProtocol.RegisterType);

        // The peek must not have advanced the reader, or the matching reader would misparse.
        DirectoryProtocol.TryReadRegister(reader, out _).Should().BeTrue();
    }

    [Fact]
    public void TryPeekType_ReturnsFalse_WhenMessageIsEmpty()
    {
        var writer = new NetDataWriter();

        DirectoryProtocol.TryPeekType(ReadBack(writer), out byte type).Should().BeFalse();
        type.Should().Be(0);
    }

    [Fact]
    public void TryPeekType_ReturnsFalse_WhenTypeIsUnknown()
    {
        var writer = new NetDataWriter();
        writer.Put((byte)99); // a message type from a future version

        DirectoryProtocol.TryPeekType(ReadBack(writer), out _).Should().BeFalse();
    }

    // --------------------------------------------------------------------------
    #endregion
}
