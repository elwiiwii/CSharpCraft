namespace CSharpCraft.PcraftA;

internal class Level {
    internal int Time;
    // update
    internal virtual Tile GetTile(F32 x, F32 y) { return new GrSand(); }
}