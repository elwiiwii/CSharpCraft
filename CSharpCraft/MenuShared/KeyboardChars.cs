using Microsoft.Xna.Framework.Input;

namespace CSharpCraft.MenuShared;

internal static class KeyboardChars
{
    internal static char? CharFor(Keys key)
    {
        int value = (int)key;

        if (value is >= (int)Keys.A and <= (int)Keys.Z)
            return (char)('A' + value - (int)Keys.A);

        if (value is >= (int)Keys.D0 and <= (int)Keys.D9)
            return (char)('0' + value - (int)Keys.D0);

        if (value is >= ((int)Keys.NumPad0) and <= ((int)Keys.NumPad9))
            return (char)('0' + value - (int)Keys.NumPad0);

        return null;
    }
}
