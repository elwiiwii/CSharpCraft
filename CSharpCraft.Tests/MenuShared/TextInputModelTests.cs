using CSharpCraft.MenuShared;
using FluentAssertions;
using Xunit;

namespace CSharpCraft.Tests.MenuShared;

/// <summary>
/// A fixed-length text field. The rule for which characters are accepted is injected, so these tests
/// use a room-code-like rule (uppercase, no letters that look like digits) without the field itself
/// knowing anything about room codes.
/// </summary>
public sealed class TextInputModelTests
{
    private const int Length = 6;

    private static readonly char[] Excluded = ['i', 'o', '0', '1'];

    /// <summary>Uppercases letters and digits, rejects anything outside A-Z and 0-9, and rejects
    /// the characters room codes omit.</summary>
    private static char? AcceptRoomCodeChar(char c)
    {
        char lower = char.ToLowerInvariant(c);

        if (lower is not (>= 'a' and <= 'z') and not (>= '0' and <= '9')) return null;
        if (Array.IndexOf(Excluded, lower) >= 0) return null;

        return lower;
    }

    private static TextInputModel Field(int maxLength = Length)
        => new(maxLength, AcceptRoomCodeChar);

    private static TextInputModel Filled(string text)
    {
        TextInputModel field = Field();
        foreach (char c in text) field.Append(c);

        return field;
    }

    // --------------------------------------------------------------------------
    #region Constructor argument validation
    // --------------------------------------------------------------------------

    [Theory]
    [InlineData(0)]   // a zero-length field can never accept anything
    [InlineData(-6)]
    public void Constructor_Throws_WhenMaxLengthIsNotPositive(int maxLength)
    {
        var act = () => new TextInputModel(maxLength, AcceptRoomCodeChar);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("maxLength");
    }

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenAcceptIsNull()
    {
        var act = () => new TextInputModel(Length, null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("accept");
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Initial state
    // --------------------------------------------------------------------------

    [Fact]
    public void NewField_IsEmptyAndIncomplete()
    {
        TextInputModel sut = Field();

        sut.Text.Should().BeEmpty();
        sut.IsEmpty.Should().BeTrue();
        sut.IsComplete.Should().BeFalse();
        sut.MaxLength.Should().Be(Length);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Appending
    // --------------------------------------------------------------------------

    [Fact]
    public void Append_AcceptsAllowedCharacters_InOrder()
    {
        TextInputModel sut = Field();

        sut.Append('a');
        sut.Append('b');
        sut.Append('2');

        sut.Text.Should().Be("ab2");
    }

    [Fact]
    public void Append_StoresWhatTheAcceptRuleReturns()
    {
        TextInputModel sut = Field();

        sut.Append('A').Should().BeTrue();

        sut.Text.Should().Be("a");
    }

    [Theory]
    [InlineData('i')]  // looks like 1
    [InlineData('o')]  // looks like 0
    [InlineData('0')]  // omitted from the alphabet
    [InlineData('1')]  // omitted from the alphabet
    [InlineData('!')]  // punctuation
    [InlineData(' ')]  // whitespace
    public void Append_RejectsCharactersTheRuleRefuses(char c)
    {
        TextInputModel sut = Field();

        sut.Append(c).Should().BeFalse();
        sut.Text.Should().BeEmpty();
    }

    [Fact]
    public void Append_RejectsInput_OnceTheFieldIsFull()
    {
        TextInputModel sut = Filled("ABCDEF");

        sut.Append('G').Should().BeFalse();
        sut.Text.Should().HaveLength(Length);
    }

    [Fact]
    public void IsComplete_BecomesTrue_OnlyOnTheLastCharacter()
    {
        TextInputModel sut = Filled("ABCDE");

        sut.IsComplete.Should().BeFalse();

        sut.Append('F');

        sut.IsComplete.Should().BeTrue();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Editing
    // --------------------------------------------------------------------------

    [Fact]
    public void Backspace_RemovesTheLastCharacter()
    {
        TextInputModel sut = Filled("AB");

        sut.Backspace().Should().BeTrue();
        sut.Text.Should().Be("A");
    }

    [Fact]
    public void Backspace_ReturnsFalse_WhenTheFieldIsEmpty()
    {
        TextInputModel sut = Field();

        sut.Backspace().Should().BeFalse();
        sut.Text.Should().BeEmpty();
    }

    [Fact]
    public void Backspace_ReopensACompleteField()
    {
        TextInputModel sut = Filled("ABCDEF");

        sut.Backspace();

        sut.IsComplete.Should().BeFalse();
    }

    [Fact]
    public void Clear_EmptiesTheField()
    {
        TextInputModel sut = Filled("ABCD");

        sut.Clear();

        sut.Text.Should().BeEmpty();
        sut.IsEmpty.Should().BeTrue();
    }

    // --------------------------------------------------------------------------
    #endregion
}
