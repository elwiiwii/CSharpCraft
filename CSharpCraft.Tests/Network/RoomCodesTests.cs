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
        // I, O, 0 and 1 are excluded so a code can be read aloud and retyped reliably.
        for (int i = 0; i < 200; i++)
        {
            string code = RoomCodes.Create();

            code.Should().NotContainAny("I", "O", "0", "1");
        }
    }

    [Fact]
    public void Create_ReturnsUppercaseAlphanumericCode()
    {
        for (int i = 0; i < 200; i++)
        {
            string code = RoomCodes.Create();

            code.Should().MatchRegex("^[A-Z2-9]+$");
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
    [InlineData("ABC")]     // too short
    [InlineData("ABCDEFG")] // too long
    [InlineData("ABCDE0")]  // contains an excluded character
    [InlineData("abcdef")]  // lowercase is not normalised yet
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
    [InlineData("  abcdef  ", "ABCDEF")] // trims and uppercases
    [InlineData("ABCDEF", "ABCDEF")]     // already normal
    [InlineData(null, "")]               // missing becomes empty
    public void Normalize_TrimsAndUppercases(string? input, string expected)
    {
        RoomCodes.Normalize(input).Should().Be(expected);
    }

    [Fact]
    public void Normalize_MakesLowercaseCodeValid()
    {
        string code = RoomCodes.Create();

        RoomCodes.IsValid(RoomCodes.Normalize(code.ToLowerInvariant())).Should().BeTrue();
    }

    // --------------------------------------------------------------------------
    #endregion
}
