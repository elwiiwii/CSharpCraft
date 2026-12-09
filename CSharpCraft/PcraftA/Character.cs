using PSharp8.Graphics;
using PSharp8.Input;

namespace CSharpCraft.PcraftA;

internal class Character(F32 x, F32 y, int health) {
    internal F32 X = x;
    internal F32 Y = y;
    internal F32 Vx = default;
    internal F32 Vy = default;
    internal int Health = health;
    internal F32 Rotation = default;
    internal F32 LerpRot = default;
    internal F32 WalkFrame = default;
    internal F32 SwingFrame = default;
    internal ItemStack? CurItem = null;
    internal Level? CurLevel = null;
    // update
    internal virtual void Update() { }
    // draw
    internal virtual void Draw() {
        CharacterPalette palette = GetPalette();
        F32 cosRot = Pico8.Cos(Rotation);
        F32 sinRot = Pico8.Sin(Rotation);
        F32 cosPerp = -sinRot;
        F32 sinPerp = cosRot;

        F32 x = F32.Floor(X);
        F32 y = F32.Floor(Y - 4);

        F32 walkOffset = Pico8.Sin(WalkFrame * 2) * F32.FromDouble(1.5);
        Tile curGround = CurLevel.GetTile(X, Y);

        if (curGround.Type == GrWater) {
            y += 4;
            Pico8.Circ(x + (cosPerp * 3) + (cosRot * walkOffset),
                       y + (sinPerp * 3) + (sinRot * walkOffset),
                       F32.FromInt(3), PicoColor._06LightGrey);
            Pico8.Circ(x - (cosPerp * 3) - (cosRot * walkOffset),
                       y - (sinPerp * 3) - (sinRot * walkOffset),
                       F32.FromInt(3), PicoColor._06LightGrey);

            F32 rippleFrame = 3 + (CurLevel.Time * 3 % F32.One * 3);
            Pico8.Circ(x + (cosPerp * 3) + (cosRot * walkOffset),
                       y + (sinPerp * 3) + (sinRot * walkOffset),
                       rippleFrame, PicoColor._06LightGrey);
            Pico8.Circ(x - (cosPerp * 3) - (cosRot * walkOffset),
                       y - (sinPerp * 3) - (sinRot * walkOffset),
                       rippleFrame, PicoColor._06LightGrey);
        } else {
            Pico8.Circfill(x + (cosPerp * 2) - (cosRot * walkOffset),
                           y + 3 + (sinPerp * 2) - (sinRot * walkOffset),
                           F32.FromInt(3), palette.Leg);
            Pico8.Circfill(x - (cosPerp * 2) + (cosRot * walkOffset),
                           y + 3 - (sinPerp * 2) + (sinRot * walkOffset),
                           F32.FromInt(3), palette.Leg);
        }

        const int handSpr = 75;
        Pico8.Pal([palette.Arm, palette.Hand, palette.Outline]);

        if (curGround.Type != GrWater) {
            Pico8.Circfill(x + (cosPerp * 3) + (cosRot * walkOffset),
                           y + (sinPerp * 3) + (sinRot * walkOffset),
                           F32.FromInt(3), palette.Shoulder);
            Pico8.Circfill(x - (cosPerp * 3) - (cosRot * walkOffset),
                           y - (sinPerp * 3) - (sinRot * walkOffset),
                           F32.FromInt(3), palette.Shoulder);

            F32 lHandRot = (Rotation + F32.FromDouble(0.75)) % F32.One;
            (int lHandFlipX, int lHandFlipY) = Mirror(lHandRot);

            Pico8.Spr(handSpr,
                x.Double + (cosPerp.Double * 4) + (cosRot.Double * walkOffset.Double) - 8 + (lHandFlipX * 8) + 1,
                y.Double + (sinPerp.Double * 4) + (sinRot.Double * walkOffset.Double) + (lHandFlipY * 8) - 7,
                1, 1, lHandFlipX == 0, lHandFlipY == 1);
        }

        F32 rHandRot = (Rotation + F32.FromDouble(0.25)) % F32.One;
        if (SwingFrame > F32.Zero)
            rHandRot = rHandRot - F32.FromDouble(0.3) + (SwingFrame * F32.FromDouble(0.04));

        F32 cosHand = Pico8.Cos(rHandRot);
        F32 sinHand = Pico8.Sin(rHandRot);
        (int rHandFlipX, int rHandFlipY) = Mirror(rHandRot);

        int curItemSpr = handSpr;
        if (CurItem is not null) {
            Pico8.Pal();
            curItemSpr = CurItem.Type.Spr;
            if (CurItem is ToolItem curTool) {
                int power = curTool.Power - 1;
                if (power >= 0 && power < PcraftData.PwrPal.Length)
                    Pico8.Pal(PcraftData.PwrPal[power]);
            }
            if (CurItem.Type.Pal is not null)
                Pico8.Pal(CurItem.Type.Pal);
        }

        Pico8.Spr(curItemSpr,
            x.Double + (cosHand.Double * 4) - (cosRot.Double * walkOffset.Double) - (rHandFlipX * 8) + 1,
            y.Double + (sinHand.Double * 4) - (sinRot.Double * walkOffset.Double) + (rHandFlipY * 8) - 7,
            1, 1, rHandFlipX == 1, rHandFlipY == 1);

        Pico8.Circfill(x + cosRot, y + sinRot - 2, F32.FromInt(4), palette.Body);
        Pico8.Circfill(x + cosRot, y + sinRot, F32.FromInt(4), palette.Body);
        Pico8.Circfill(x.Double + cosRot.Double * 1.5, y.Double + sinRot.Double * 1.5 - 2, 2.5, palette.Face);
        Pico8.Circfill(x - cosRot, y - sinRot - 3, F32.FromInt(3), palette.Hair);
    }
    internal virtual CharacterPalette GetPalette() {
        return new(0, 0, 0, 0, 0, 0, 0, 0);
    }
    internal virtual (int flipX, int flipY) Mirror(F32 rot) {
        return rot.Double switch {
            < 0.125 => (0, 1),
            < 0.325 => (0, 0),
            < 0.625 => (1, 0),
            < 0.825 => (1, 1),
            _ => (0, 1),
        };
    }
}

internal class CharacterPalette(
    PicoColor leg,
    PicoColor body,
    PicoColor shoulder,
    PicoColor face,
    PicoColor hair,
    PicoColor arm,
    PicoColor hand,
    PicoColor outline) {
    internal PicoColor Leg = leg;
    internal PicoColor Body = body;
    internal PicoColor Shoulder = shoulder;
    internal PicoColor Face = face;
    internal PicoColor Hair = hair;
    internal PicoColor Arm = arm;
    internal PicoColor Hand = hand;
    internal PicoColor Outline = outline;
}

internal class Player : Character {
    internal F32 LastX;
    internal F32 LastY;
    internal double LerpHealth;
    internal int Stamina;
    internal double LerpStam;
    internal GroundType LastGround = default;
    internal List<IStack> Inventory = [];
    internal InventoryMenu InventoryMenu;
    internal Menu? CurMenu;
    internal bool IsSwitchingLevel = false;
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
        //if player.try_handle_menu() { return; }
        if (CurMenu is { } menu) {
            if (menu.HandleInput()) CurMenu = null; // if exit menu
            return;
        }

        //try_apply_level_change();
        //try_schedule_level_change();
        //clean_up_held_item();
        //update_ground();
        Ground curGround = UpdateGround();
        int speed = (curGround == GrWater || Stamina <= 0) ? 1 : 2;

        //player.handle_movement();
        HandleMovement(speed);

        //calculate_movement();
        //update_entities();
        //update_enemies();
        //apply_movement();

        //player.handle_action();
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
        (deltaX, deltaY) = ReflectCollision(deltaX, deltaY, F32.Zero); // ground
        (deltaX, deltaY) = ReflectCollision(deltaX, deltaY, F32.Zero); // bench
        LastX = X;
        LastY = Y;
        X += deltaX;
        Y += deltaY;
    }
    internal virtual F32 GetLength(F32 x, F32 y) {
        return F32.Sqrt(x * x + y * y + F32.FromDouble(0.001));
    }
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
            else deltaY *= -dampFactor; // only vertical delta gets reflected on direct corner collision
        }
        return (deltaX, deltaY);
    }
    internal virtual bool IsColliding(F32 x, F32 y) {
        Ground ground = GetGround(x, y);
        return ground.IsWall() || ground.HasStation().InCollisionRange(x, y);
    }
    internal virtual void HandleAction() {
        bool canAct = true;
        if (Pico8.Btnp(PicoButton.Primary, repeat: false)) {
            canAct = false; // source of 1f & plunch
            if (InStationRange()) { // uses previous position
                if (CurItem == PickupTool) PickUpStation();
                else OpenStationMenu();
            } else if (CurItem.IsStation()) {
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

internal class Zombie(int x, int y, int health = 10) : Character(x, y, health) {
    internal F32 OffsetX = default;
    internal F32 OffsetY = default;
    internal MovePattern MovePattern = default;
    internal F32 MoveTimer = default;
    // update
    internal override void Update() {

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
