using System.Reflection;
using CSharpCraft.MenuShared;
using CSharpCraft.RoomScenes;
using CSharpCraft.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.Xna.Framework.Graphics;
using Xunit;

namespace CSharpCraft.Tests.RoomScenes;

/// <summary>
/// Guards the sprite atlas. A wrong rectangle is otherwise only visible as art drawn from the wrong
/// place on screen, so every entry declared anywhere in the atlas is checked against the real sheet.
/// </summary>
/// <remarks>
/// The sprite list is discovered by reflection rather than hand-listed, so a newly added atlas entry
/// is checked automatically and the list cannot drift out of date.
/// </remarks>
[Collection("Fna")]
public sealed class RoomSpriteAtlasTests(FnaFixture fixture)
{
    /// <summary>The atlas is authored to at least this size: the lowest, right-most art ends here.</summary>
    private const int MinimumSheetWidth = 78;
    private const int MinimumSheetHeight = 51;

    /// <summary>The game's real graphics folder - the test project does not copy it.</summary>
    private static string SheetPath => Path.GetFullPath(Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..", "CSharpCraft", "Content", "Graphics",
        "Spritesheet_Custom.png"));

    private Texture2D LoadSheet()
    {
        using var stream = File.OpenRead(SheetPath);
        return Texture2D.FromStream(fixture.GraphicsDevice, stream);
    }

    /// <summary>Every sprite the atlas and the arrow table declare, mono and colour alike.</summary>
    private static IEnumerable<MenuSprite> AllSprites()
    {
        foreach (Type type in new[] { typeof(RoomSpriteAtlas), typeof(RoomArrows) })
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

            foreach (FieldInfo field in type.GetFields(flags))
            {
                object? value = field.GetValue(null);

                if (value is MenuSprite sprite) yield return sprite;

                if (value is MenuSpritePair pair)
                {
                    yield return pair.Mono;
                    yield return pair.Color;
                }
            }
        }
    }

    // --------------------------------------------------------------------------
    #region Sheet
    // --------------------------------------------------------------------------

    [Fact]
    public void Sheet_IsAtLeastAsBigAsTheAtlasNeeds()
    {
        using Texture2D sheet = LoadSheet();

        sheet.Width.Should().BeGreaterThanOrEqualTo(MinimumSheetWidth);
        sheet.Height.Should().BeGreaterThanOrEqualTo(MinimumSheetHeight);
    }

    // --------------------------------------------------------------------------
    #endregion
    // --------------------------------------------------------------------------
    #region Atlas entries
    // --------------------------------------------------------------------------

    [Fact]
    public void EveryAtlasSprite_FitsInsideTheSheet()
    {
        using Texture2D sheet = LoadSheet();

        foreach (MenuSprite sprite in AllSprites())
        {
            sprite.Sx.Should().BeGreaterThanOrEqualTo(0);
            sprite.Sy.Should().BeGreaterThanOrEqualTo(0);
            sprite.Width.Should().BePositive();
            sprite.Height.Should().BePositive();

            (sprite.Sx + sprite.Width).Should().BeLessThanOrEqualTo(sheet.Width,
                $"the sprite at {sprite.Sx},{sprite.Sy} runs past the right edge of the sheet");
            (sprite.Sy + sprite.Height).Should().BeLessThanOrEqualTo(sheet.Height,
                $"the sprite at {sprite.Sx},{sprite.Sy} runs past the bottom edge of the sheet");
        }
    }

    [Fact]
    public void Atlas_DeclaresSprites()
    {
        AllSprites().Should().NotBeEmpty();
    }

    /// <summary>
    /// Touching the atlas runs its static initialiser, which builds every pair and so runs the guard
    /// that a mono sprite and its colour sprite are the same size.
    /// </summary>
    [Fact]
    public void Atlas_PairsEveryMonoSpriteWithAColourSpriteOfTheSameSize()
    {
        var act = () => _ = RoomSpriteAtlas.ListStyle;

        act.Should().NotThrow();
    }

    // --------------------------------------------------------------------------
    #endregion
}
