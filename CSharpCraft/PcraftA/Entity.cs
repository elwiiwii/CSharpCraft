namespace CSharpCraft.PcraftA;

internal abstract class Entity(F32 x, F32 y) {
    internal F32 X = x;
    internal F32 Y = y;
    internal Level CurLevel = new();
    // update
    internal abstract void Update();
    internal virtual (F32 deltaX, F32 deltaY) ReflectCollision(F32 deltaX, F32 deltaY, F32 dampFactor) {
        F32 newX = X + deltaX;
        F32 newY = Y + deltaY;
        bool isColliding = IsColliding(X, Y);
        bool willHorCollide = IsColliding(newX, Y);
        bool willVerCollide = IsColliding(X, newY);
        bool willNewCollide = IsColliding(newX, newY);
        if (isColliding) return (deltaX, deltaY); // allows you to move freely if inside collision object
        if (willHorCollide && willVerCollide) { // stops you from moving between diagonally adjacent walls
            deltaX *= -dampFactor;
            deltaY *= -dampFactor;
        } else {
            if (!willNewCollide) return (deltaX, deltaY); // small corner cutting possible
            if (willHorCollide) deltaX *= -dampFactor;
            else deltaY *= -dampFactor; // only vertical delta gets reflected on corner collision
        }
        return (deltaX, deltaY);
    }
    internal virtual bool IsColliding(F32 x, F32 y) {
        Tile tile = CurLevel.GetTile(x, y);
        return tile.IsWall();
    }
    // draw
    internal abstract void Draw();
}

internal class ItemEntity(F32 x, F32 y, F32 vx = default, F32 vy = default) : Entity(x, y) {
    internal F32 Vx = vx;
    internal F32 Vy = vy;
    // update
    internal override void Update() { }
    // draw
    internal override void Draw() { }
}
