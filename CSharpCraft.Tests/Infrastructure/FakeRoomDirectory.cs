using CSharpCraft.Network;
using RoomNet;

namespace CSharpCraft.Tests.Infrastructure;

/// <summary>
/// A room directory that never touches a socket, so scene and manager tests can decide exactly what
/// a player would see. It records what was asked of it, which is how "the host publishes its room"
/// and "leaving withdraws it" are asserted without standing up a server.
/// </summary>
internal sealed class FakeRoomDirectory : IRoomDirectory
{
    internal FakeRoomDirectory(
        RoomDirectoryStatus status = RoomDirectoryStatus.Connected,
        IReadOnlyList<RoomAdvertisement>? listings = null)
    {
        Status = status;
        Listings = listings ?? [];
    }

    public RoomDirectoryStatus Status { get; set; }

    public bool PublishRejected { get; set; }

    public string? FailureReason { get; set; }

    public IReadOnlyList<RoomAdvertisement> Listings { get; set; }

    /// <summary>What the server currently holds for us: the last room published, or null once withdrawn.</summary>
    internal RoomAdvertisement? Published { get; private set; }

    /// <summary>How many publishes were sent, so a heartbeat can be told from a single publish.</summary>
    internal int PublishCount { get; private set; }

    internal int WithdrawCount { get; private set; }

    internal int ListRequestCount { get; private set; }

    internal int PollCount { get; private set; }

    public void RequestListings() => ListRequestCount++;

    public void Publish(RoomAdvertisement room)
    {
        Published = room;
        PublishCount++;
    }

    public void Withdraw()
    {
        Published = null;
        WithdrawCount++;
    }

    public void Poll() => PollCount++;
}

