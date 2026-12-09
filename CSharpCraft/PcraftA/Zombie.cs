using PSharp8.Graphics;

namespace CSharpCraft.PcraftA;

internal class Zombie(F32 x, F32 y, int health = 10) : Character(x, y, health) {
    internal F32 OffsetX = default;
    internal F32 OffsetY = default;
    internal MovePattern MovePattern = default;
    internal F32 MoveTimer = default;
    // update
    internal override void Update() { }
    internal override bool IsColliding(F32 x, F32 y) {
        Tile tile = CurLevel.GetTile(x, y);
        return tile.IsWall() || tile is GrWater;
    }
    // draw
    internal override CharacterPalette GetPalette() {
        return new(
            leg: PicoColor._01DarkBlue,
            body: PicoColor._08Red,
            shoulder: PicoColor._08Red,
            face: PicoColor._03DarkGreen,
            hair: PicoColor._01DarkBlue,
            arm: PicoColor._08Red,
            hand: PicoColor._03DarkGreen,
            outline: PicoColor._01DarkBlue
        );
    }
}

internal enum MovePattern {
    Wait = 0,
    Walk = 1,
    Chase = 2,
    Patrol = 3,
}
