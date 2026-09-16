using System.Security.Cryptography;

namespace CSharpCraft.Network;

internal static class RoomCodes
{
    private const string AllowedChars = "abcdefghjklmnpqrstuvwxyz23456789";

    internal static string Create(int length = NetworkConfig.RoomCodeLength)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(length, 1);

        return RandomNumberGenerator.GetString(AllowedChars, length);
    }

    internal static string Normalize(string? code) => (code ?? string.Empty).Trim().ToLowerInvariant();

    internal static bool IsAllowedCharacter(char c) => AllowedChars.IndexOf(c) >= 0;

    internal static bool IsValid(string? code, int length = NetworkConfig.RoomCodeLength)
    {
        if (code is null || code.Length != length) return false;

        foreach (char c in code)
        {
            if (!IsAllowedCharacter(c)) return false;
        }

        return true;
    }
}
