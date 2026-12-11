using PSharp8.Graphics;
using PSharp8.Input;

namespace CSharpCraft.PcraftA;

internal class Player : Character {
    internal F32 LastX;
    internal F32 LastY;
    internal double LerpHealth;
    internal int Stamina;
    internal double LerpStam;
    internal Tile LastTile = new GrSand();
    internal List<ItemStack> Inventory = [];
    internal InventoryMenu InventoryMenu;
    internal Menu? CurMenu;
    internal bool IsSwitchingLevel;
    internal Player(F32 x, F32 y, int health = 100, int stamina = 100) : base(x, y, health) {
        LastX = x;
        LastY = y;
        LerpHealth = health;
        Stamina = stamina;
        LerpStam = stamina;
        InventoryMenu = new(ref Inventory, "inventory");
    }
    // update
    internal override void Update() {
        if (CurMenu is { } menu) {
            if (menu.HandleInput()) CurMenu = null; // if exit menu
            return;
        }

        if (HeldStack is not null && HeldStack.Count <= 0) HeldStack = null;
        if (IsSwitchingLevel) SwitchLevel();
        Tile curTile = CurLevel.GetTile(X, Y);
        if (curTile.GetType() != LastTile.GetType()) {
            if (curTile is GrLadder) IsSwitchingLevel = true;
            if (curTile is GrWater) Pico8.Sfx(11);
        }
        LastTile = curTile;

        int speed = (curTile is GrWater || Stamina <= 0) ? 1 : 2;
        HandleMovement(speed);

        //calculate_movement();
        //update_entities();
        //update_enemies();
        //apply_movement();

        HandleAction();

        //try_apply_death();
        //apply_stamina();
        //advance_time();
    }
    internal virtual void HandleMovement(int speed) {
        F32 deltaX = F32.Zero;
        F32 deltaY = F32.Zero;
        if (Pico8.Btn(PicoButton.Left)) deltaX -= speed;
        if (Pico8.Btn(PicoButton.Right)) deltaX += speed;
        if (Pico8.Btn(PicoButton.Up)) deltaY -= speed;
        if (Pico8.Btn(PicoButton.Down)) deltaY += speed;
        F32 deltaLength = F32.One / GetLength(deltaX, deltaY);
        deltaX *= deltaLength;
        deltaY *= deltaLength;
        (deltaX, deltaY) = ReflectCollision(deltaX, deltaY, F32.Zero);
        LastX = X;
        LastY = Y;
        X += deltaX;
        Y += deltaY;
    }
    internal virtual F32 GetLength(F32 x, F32 y) {
        return F32.Sqrt(x * x + y * y + F32.FromDouble(0.001));
    }
    internal override bool IsColliding(F32 x, F32 y) {
        Tile tile = CurLevel.GetTile(x, y);
        bool tileHasStation = tile.TryGetStation(out Station? station);
        return tile is WallTile || (tileHasStation && IsCollidingStation(station!));
    }
    internal virtual bool IsCollidingStation(Station station) {
        return F32.Max(F32.Abs(station.X - X), F32.Abs(station.Y - Y)) > 8;
    }
    internal virtual void HandleAction() {
        bool canAct = true;
        if (Pico8.Btnp(PicoButton.Primary, repeat: false)) {
            canAct = false; // source of 1f & plunch
            if (InStationRange()) { // uses previous position
                if (HeldStack == PickupTool) PickUpStation();
                else OpenStationMenu();
            } else if (HeldStack.IsStation()) {
                TryPlaceStation();
            } else {
                canAct = true;
            }
        }
        if (canAct && Pico8.Btn(PicoButton.Primary)) {
            if (InCombatRange()) HandleCombat();
            else if (InWallRange()) HandleDamage();
            else TryAction();
        }
        if (Pico8.Btnp(PicoButton.Secondary, repeat: false)) OpenInventory();
    }
    internal virtual void OpenInventory() { CurMenu = InventoryMenu; }
    // draw
    internal override CharacterPalette GetPalette() {
        return new(
            leg: PicoColor._01DarkBlue,
            body: PicoColor._02DarkPurple,
            shoulder: PicoColor._02DarkPurple,
            face: PicoColor._15LightPeach,
            hair: PicoColor._04Brown,
            arm: PicoColor._02DarkPurple,
            hand: PicoColor._15LightPeach,
            outline: PicoColor._01DarkBlue
        );
    }
}
