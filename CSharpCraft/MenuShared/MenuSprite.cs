namespace CSharpCraft.MenuShared;

internal readonly record struct MenuSprite(int Sx, int Sy, int Sw, int Sh) {
    internal bool FlipX { get; init; }
    internal bool FlipY { get; init; }
    internal int Width => Sw;
    internal int Height => Sh;
    internal MenuSprite FlippedX() => this with { FlipX = !FlipX };
    internal MenuSprite FlippedY() => this with { FlipY = !FlipY };
}
