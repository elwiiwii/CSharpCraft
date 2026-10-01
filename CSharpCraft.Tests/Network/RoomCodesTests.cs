using CSharpCraft.Network;
using FluentAssertions;
using Xunit;

namespace CSharpCraft.Tests.Network;

/// <summary>
/// Room codes are the only thing players exchange out-of-band, so they are generated from an
/// unambiguous alphabet (no I/O/0/1) and are validated before being sent to a punch server.
/// </summary>
public sealed class RoomCodesTests
{
    private const int Length = NetworkConfig.RoomCodeLength;

    // --------------------------------------------------------------------------
    #region Create
    // --------------------------------------------------------------------------

    [Fact]
    public void Create_ReturnsCodeOfDefaultLength()
    {
        string code = RoomCodes.Create();

        code.Should().HaveLength(Length);
    }

    [Fact]
    public void Create_OmitsVisuallyAmbiguousCharacters()
    {
        // i, o, 0 and 1 are excluded so a code can be read aloud and retyped reliably.
        for (int i = 0; i < 200; i++)
        {
            string code = RoomCodes.Create();

            code.Should().NotContainAny("i", "o", "0", "1");
        }
    }

    [Fact]
    public void Create_ReturnsLowercaseAlphanumericCode()
    {
        for (int i = 0; i < 200; i++)
        {
            string code = RoomCodes.Create();

            code.Should().MatchRegex("^[a-z2-9]+$");
        }
    }

    [Fact]
    public void Create_ThrowsArgumentOutOfRangeException_ForNonPositiveLength()
    {
        var act = () => RoomCodes.Create(0);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region IsValid
    // --------------------------------------------------------------------------

    [Fact]
    public void IsValid_ReturnsTrue_ForGeneratedCode()
    {
        string code = RoomCodes.Create();

        RoomCodes.IsValid(code).Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]      // missing
    [InlineData("")]        // empty
    [InlineData("abc")]     // too short
    [InlineData("abcdefg")] // too long
    [InlineData("abcde0")]  // contains an excluded character
    [InlineData("ABCDEF")]  // uppercase is not a code; codes are lowercase
    public void IsValid_ReturnsFalse_ForMalformedCode(string? code)
    {
        RoomCodes.IsValid(code).Should().BeFalse();
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Normalize
    // --------------------------------------------------------------------------

    [Theory]
    [InlineData("  ABCDEF  ", "abcdef")] // trims and lowercases
    [InlineData("abcdef", "abcdef")]     // already normal
    [InlineData(null, "")]               // missing becomes empty
    public void Normalize_TrimsAndLowercases(string? input, string expected)
    {
        RoomCodes.Normalize(input).Should().Be(expected);
    }

    [Fact]
    public void Normalize_MakesUppercaseCodeValid()
    {
        string code = RoomCodes.Create();

        RoomCodes.IsValid(RoomCodes.Normalize(code.ToUpperInvariant())).Should().BeTrue();
    }

    // --------------------------------------------------------------------------
    #endregion
}
