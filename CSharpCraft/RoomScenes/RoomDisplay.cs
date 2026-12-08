namespace CSharpCraft.RoomScenes;

internal static class RoomDisplay {
    internal const string RoomName = "custom room";
    internal const string PlayerName = "player";
    internal const char HiddenCodeChar = '*';
    internal static string PlayerCount(int players, int maxPlayers) => $"{players:00}/{maxPlayers:00}";
    internal static string HiddenCode(int length) => new(HiddenCodeChar, length);
    internal static string PlayerLabel(int number) => $"{PlayerName} {number}";
}
