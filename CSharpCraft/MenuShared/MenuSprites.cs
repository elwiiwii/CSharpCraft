using PSharp8.Graphics;

namespace CSharpCraft.MenuShared;

internal static class MenuSprites
{
    internal static void Reset()
    {
        Pico8.Pal();
        Pico8.Palt();
    }

    internal static void Draw(in MenuSprite sprite, int x, int y)
    {
        Reset();
        Blit(sprite, x, y);
    }

    internal static void DrawPair(in MenuSpritePair pair, int x, int y, float t)
    {
        Draw(pair.Mono, x, y);

        if (t <= 0f) return;

        Pico8.Pal();
        Pico8.PaltAll(Alpha(t));
        //Pico8.Palt(PicoColor._00Black, true);
        Blit(pair.Color, x, y);
        Reset();
    }

    internal static void DrawTinted(in MenuSprite sprite, int x, int y, PicoColor tint, int alpha = 255)
    {
        Pico8.Pal();
        Pico8.PalAll(tint);
        Pico8.PaltAll(alpha);
        //Pico8.Palt(PicoColor._00Black, true);
        Blit(sprite, x, y);
        Reset();
    }

    internal static void DrawDimmed(in MenuSprite sprite, int x, int y)
    {
        Pico8.Pal();
        Pico8.PalAll(PicoColor._17DarkerBlue);
        Pico8.PaltAll(200);
        //Pico8.Palt(PicoColor._00Black, true);
        Blit(sprite, x, y);
        Reset();
    }

    internal static int Alpha(float t) => (int)(255 * Math.Clamp(t, 0f, 1f));

    private static void Blit(in MenuSprite sprite, int x, int y)
        => Pico8.Sspr(sprite.Sx, sprite.Sy, sprite.Sw, sprite.Sh,
                      x, y, sprite.Width, sprite.Height, sprite.FlipX, sprite.FlipY);
}
