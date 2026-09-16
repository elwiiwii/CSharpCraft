namespace CSharpCraft.MenuShared;

internal readonly record struct MenuSpritePair
{
    internal MenuSpritePair(MenuSprite mono, MenuSprite color)
    {
        if (mono.Width != color.Width || mono.Height != color.Height)
            throw new ArgumentException(
                $"A sprite pair must be one size, but the mono art is {mono.Width}x{mono.Height} " +
                $"and the colour art is {color.Width}x{color.Height}.",
                nameof(color));

        Mono = mono;
        Color = color;
    }

    internal static MenuSpritePair SameSize(int monoSx, int monoSy, int colorSx, int colorSy, int width, int height)
        => new(new MenuSprite(monoSx, monoSy, width, height),
               new MenuSprite(colorSx, colorSy, width, height));

    internal MenuSprite Mono { get; init; }
    internal MenuSprite Color { get; init; }
    internal int Width => Mono.Width;
    internal int Height => Mono.Height;
}
