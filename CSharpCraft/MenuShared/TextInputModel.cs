namespace CSharpCraft.MenuShared;

internal sealed class TextInputModel
{
    private readonly Func<char, char?> _accept;

    internal TextInputModel(int maxLength, Func<char, char?> accept)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxLength);
        ArgumentNullException.ThrowIfNull(accept);

        MaxLength = maxLength;
        _accept = accept;
    }

    internal int MaxLength { get; }
    internal string Text { get; private set; } = string.Empty;
    internal bool IsEmpty => Text.Length == 0;
    internal bool IsComplete => Text.Length == MaxLength;

    internal bool Append(char typed)
    {
        if (Text.Length >= MaxLength) return false;
        if (_accept(typed) is not { } accepted) return false;

        Text += accepted;
        return true;
    }

    internal bool Backspace()
    {
        if (Text.Length == 0) return false;

        Text = Text[..^1];
        return true;
    }

    internal void Clear() => Text = string.Empty;
}
