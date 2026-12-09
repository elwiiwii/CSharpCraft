using PSharp8.Graphics;

namespace CSharpCraft.PcraftA;

internal abstract class Character(F32 x, F32 y, int health) : Entity(x, y) {
    internal int Health = health;
    internal F32 Rotation = default;
    internal F32 LerpRot = default;
    internal F32 WalkFrame = default;
    internal F32 SwingFrame = default;
    internal ItemStack? HeldStack;
    // update
    internal override void Update() { }
    // draw
    internal override void Draw() {
        CharacterPalette palette = GetPalette();
        F32 cosRot = Pico8.Cos(Rotation);
        F32 sinRot = Pico8.Sin(Rotation);
        F32 cosPerp = -sinRot;
        F32 sinPerp = cosRot;

        F32 x = F32.Floor(X);
        F32 y = F32.Floor(Y - 4);

        F32 walkOffset = Pico8.Sin(WalkFrame * 2) * F32.FromDouble(1.5);
        Tile curTile = CurLevel.GetTile(X, Y);

        if (curTile is GrWater) {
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

        if (curTile is not GrWater) {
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
        if (HeldStack is not null) {
            Pico8.Pal();
            curItemSpr = HeldStack.Item.Sprite;
            Pico8.Pal(HeldStack.Item.Pal);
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
    internal abstract CharacterPalette GetPalette();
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
