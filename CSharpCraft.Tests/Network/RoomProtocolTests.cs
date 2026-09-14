using CSharpCraft.Network;
using FluentAssertions;
using LiteNetLib.Utils;
using Xunit;

namespace CSharpCraft.Tests.Network;

/// <summary>
/// Wire format for the custom-room lobby. Every message is a type byte followed by its
/// payload, written into a reusable <see cref="NetDataWriter"/>. Readers are defensive:
/// malformed or truncated packets return <c>false</c> instead of throwing.
/// </summary>
public sealed class RoomProtocolTests
{
    private static readonly PlayerSlot[] TwoSlots =
    [
        new(1, IsHost: true, IsReady: false),
        new(2, IsHost: false, IsReady: true),
    ];

    /// <summary>Reads back exactly what was written, as a receiver would see it.</summary>
    private static NetDataReader ReadBack(NetDataWriter writer)
    {
        var reader = new NetDataReader();
        reader.SetSource(writer.Data, 0, writer.Length);
        return reader;
    }

    // --------------------------------------------------------------------------
    #region Welcome
    // --------------------------------------------------------------------------

    [Fact]
    public void Welcome_RoundTripsPlayerNumber()
    {
        var writer = new NetDataWriter();

        RoomProtocol.WriteWelcome(writer, 3);

        RoomProtocol.TryReadWelcome(ReadBack(writer), out int playerNumber).Should().BeTrue();
        playerNumber.Should().Be(3);
    }

    [Theory]
    [InlineData(0)]   // player numbers are 1-based
    [InlineData(-1)]  // negative
    [InlineData(256)] // exceeds the single-byte wire format
    public void WriteWelcome_ThrowsArgumentOutOfRangeException_ForUnsendableNumber(int playerNumber)
    {
        var writer = new NetDataWriter();

        var act = () => RoomProtocol.WriteWelcome(writer, playerNumber);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void TryReadWelcome_ReturnsFalse_WhenMessageTypeIsNotWelcome()
    {
        var writer = new NetDataWriter();
        RoomProtocol.WriteSetReady(writer, ready: true);

        RoomProtocol.TryReadWelcome(ReadBack(writer), out int playerNumber).Should().BeFalse();
        playerNumber.Should().Be(0);
    }

    [Fact]
    public void TryReadWelcome_ReturnsFalse_WhenPayloadIsTruncated()
    {
        var writer = new NetDataWriter();
        writer.Put(RoomProtocol.WelcomeType); // type byte with no player number

        RoomProtocol.TryReadWelcome(ReadBack(writer), out _).Should().BeFalse();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Snapshot
    // --------------------------------------------------------------------------

    [Fact]
    public void Snapshot_RoundTripsAllSlots_InOrder()
    {
        var writer = new NetDataWriter();

        RoomProtocol.WriteSnapshot(writer, TwoSlots);

        RoomProtocol.TryReadSnapshot(ReadBack(writer), out var slots).Should().BeTrue();
        slots.Should().HaveCount(2);
        slots[0].Should().Be(TwoSlots[0]);
        slots[1].Should().Be(TwoSlots[1]);
    }

    [Fact]
    public void Snapshot_RoundTripsEmptyRoster()
    {
        var writer = new NetDataWriter();

        RoomProtocol.WriteSnapshot(writer, []);

        RoomProtocol.TryReadSnapshot(ReadBack(writer), out var slots).Should().BeTrue();
        slots.Should().BeEmpty();
    }

    [Fact]
    public void TryReadSnapshot_ReturnsFalse_WhenRosterIsTruncated()
    {
        var writer = new NetDataWriter();
        writer.Put(RoomProtocol.SnapshotType);
        writer.Put((byte)2); // claims two slots but supplies none

        RoomProtocol.TryReadSnapshot(ReadBack(writer), out var slots).Should().BeFalse();
        slots.Should().BeEmpty();
    }

    [Fact]
    public void TryReadSnapshot_ReturnsFalse_WhenSlotPayloadIsIncomplete()
    {
        var writer = new NetDataWriter();
        writer.Put(RoomProtocol.SnapshotType);
        writer.Put((byte)1);
        writer.Put((byte)1); // slot number only -- host/ready flags missing

        RoomProtocol.TryReadSnapshot(ReadBack(writer), out _).Should().BeFalse();
    }

    [Fact]
    public void TryReadSnapshot_ReturnsFalse_WhenMessageTypeIsNotSnapshot()
    {
        var writer = new NetDataWriter();
        RoomProtocol.WriteWelcome(writer, 1);

        RoomProtocol.TryReadSnapshot(ReadBack(writer), out _).Should().BeFalse();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region SetReady
    // --------------------------------------------------------------------------

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SetReady_RoundTripsReadiness(bool ready)
    {
        var writer = new NetDataWriter();

        RoomProtocol.WriteSetReady(writer, ready);

        RoomProtocol.TryReadSetReady(ReadBack(writer), out bool readReady).Should().BeTrue();
        readReady.Should().Be(ready);
    }

    [Fact]
    public void TryReadSetReady_ReturnsFalse_WhenPayloadIsTruncated()
    {
        var writer = new NetDataWriter();
        writer.Put(RoomProtocol.SetReadyType); // type byte with no readiness flag

        RoomProtocol.TryReadSetReady(ReadBack(writer), out _).Should().BeFalse();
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
        RoomProtocol.WriteWelcome(writer, 4);
        NetDataReader reader = ReadBack(writer);

        RoomProtocol.TryPeekType(reader, out byte type).Should().BeTrue();
        type.Should().Be(RoomProtocol.WelcomeType);

        // The peek must not have advanced the reader, or the matching reader would misparse.
        RoomProtocol.TryReadWelcome(reader, out int playerNumber).Should().BeTrue();
        playerNumber.Should().Be(4);
    }

    [Fact]
    public void TryPeekType_ReturnsSnapshotType_ForSnapshotMessage()
    {
        var writer = new NetDataWriter();
        RoomProtocol.WriteSnapshot(writer, TwoSlots);

        RoomProtocol.TryPeekType(ReadBack(writer), out byte type).Should().BeTrue();
        type.Should().Be(RoomProtocol.SnapshotType);
    }

    [Fact]
    public void TryPeekType_ReturnsFalse_WhenMessageIsEmpty()
    {
        var writer = new NetDataWriter();

        RoomProtocol.TryPeekType(ReadBack(writer), out byte type).Should().BeFalse();
        type.Should().Be(0);
    }

    [Fact]
    public void TryPeekType_ReturnsFalse_WhenTypeIsUnknown()
    {
        var writer = new NetDataWriter();
        writer.Put((byte)99); // a message type from a future version

        RoomProtocol.TryPeekType(ReadBack(writer), out _).Should().BeFalse();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Writer reuse
    // --------------------------------------------------------------------------

    [Fact]
    public void Write_ReplacesPreviousContent_WhenWriterIsReused()
    {
        var writer = new NetDataWriter();
        RoomProtocol.WriteSnapshot(writer, TwoSlots);

        RoomProtocol.WriteWelcome(writer, 7);

        RoomProtocol.TryReadWelcome(ReadBack(writer), out int playerNumber).Should().BeTrue();
        playerNumber.Should().Be(7);
    }

    // --------------------------------------------------------------------------
    #endregion
}
