using System.Security.Cryptography;

namespace CSharpCraft.Network;

internal static class RoomCodes
{
    private const string AllowedChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    internal static string Create(int length = NetworkConfig.RoomCodeLength)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(length, 1);

        return RandomNumberGenerator.GetString(AllowedChars, length);
    }

    internal static string Normalize(string? code) => (code ?? string.Empty).Trim().ToUpperInvariant();

    internal static bool IsValid(string? code, int length = NetworkConfig.RoomCodeLength)
    {
        if (code is null || code.Length != length) return false;

        foreach (char c in code)
        {
            if (AllowedChars.IndexOf(c) < 0) return false;
        }

        return true;
    }
}
