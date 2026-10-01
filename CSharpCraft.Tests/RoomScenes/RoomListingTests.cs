using CSharpCraft.RoomScenes;
using FluentAssertions;
using RoomNet;
using Xunit;

namespace CSharpCraft.Tests.RoomScenes;

/// <summary>
/// The browser's view of a published room. The projection is where a listing would quietly lose the
/// token it needs to be joined, or swap the counts it displays, so it is tested on its own.
/// </summary>
public sealed class RoomListingTests
{
    [Fact]
    public void From_KeepsEveryFieldOfThePublishedRoom()
    {
        RoomAdvertisement room = new(
            Token: "abc123", Name: "friday race", PlayerCount: 3, MaxPlayers: 8, RequiresCode: false);

        RoomListing listing = RoomListing.From(room);

        listing.Should().Be(new RoomListing(
            Token: "abc123", Name: "friday race", PlayerCount: 3, MaxPlayers: 8, RequiresCode: false));
    }

    [Fact]
    public void From_ProjectsEveryRoom_InOrder()
    {
        RoomAdvertisement[] rooms =
        [
            new("aaaaaa", "first", 1, 8, RequiresCode: false),
            new("bbbbbb", "second", 2, 4, RequiresCode: true),
        ];

        IReadOnlyList<RoomListing> listings = RoomListing.From(rooms);

        listings.Should().HaveCount(2);
        listings[0].Token.Should().Be("aaaaaa");
        listings[1].Token.Should().Be("bbbbbb");
    }

    [Fact]
    public void From_ReturnsNothing_ForNoRooms()
    {
        RoomListing.From([]).Should().BeEmpty();
    }
}
