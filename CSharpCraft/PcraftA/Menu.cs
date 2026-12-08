using PSharp8.Graphics;
using PSharp8.Input;

namespace CSharpCraft.PcraftA;

internal class Menu(string title, List<IStack> contents, int selY = 0, int offY = 0) {
    internal int SelY = selY;
    internal int OffY = offY;
    internal string Title = title;
    internal List<IStack> Contents = contents;

    internal virtual bool HandleInput() {
        if (Pico8.Btnp(PicoButton.Up, repeat: true)) { MenuUp(); }
        if (Pico8.Btnp(PicoButton.Down, repeat: true)) { MenuDown(); }
        if (Pico8.Btnp(PicoButton.Primary, repeat: false)) { PrimaryAction(); }
        return Pico8.Btnp(PicoButton.Secondary, repeat: false) && ExitMenu();
    }
    internal virtual void MenuUp() { }
    internal virtual void MenuDown() { }
    internal virtual void PrimaryAction() { }
    internal virtual bool ExitMenu() { return true; }

    internal virtual void Draw(int left, int top, int right, int bot, int elems) {
        Pico8.Camera();
        DrawPanel(Title, left, top, right, bot);
        if (Contents.Count < 1) return;
        if (OffY > Math.Max(0, SelY - 4)) { OffY = Math.Max(0, SelY - 4); }
        if (OffY < Math.Min(Contents.Count, SelY + 3) - elems) { OffY = Math.Min(Contents.Count, SelY + 3) - elems; }
        const int rowHeight = 8;
        int drawSelY = OffY + 3 + (SelY - OffY) * rowHeight;
        Pico8.Rectfill(left + 1, drawSelY, right - 3, drawSelY + 6, PicoColor._13Lavender);
        int count = Math.Min(OffY + elems, Contents.Count);
        DrawElements(left + 5, top + 12, right - 5, rowHeight, count);
    }
    internal virtual void DrawPanel(string title, int left, int top, int right, int bot) {
        Pico8.Rrectfill(left, top, right - left, bot - top, 2, PicoColor._01DarkBlue);
        Pico8.Rrect(left + 1, top + 1, right - left - 2, bot - top - 2, 2, PicoColor._13Lavender);
        double titleX = left + ((right - (title.Length * 4)) / 2.0);
        Pico8.Rectfill(titleX, top + 1, titleX + (title.Length * 4), top + 7, PicoColor._13Lavender);
        Pico8.Print(title, titleX + 1, top + 2, PicoColor._07White);
    }
    internal virtual void DrawElements(int left, int top, int right, int rowHeight, int count) {
        for (int i = OffY; i < count; i++) {
            int py = top + (i - OffY) * rowHeight;
            IStack stack = Contents[i];
            DrawStack(left, py, right, stack);
        }
    }
    internal virtual void DrawStack(int left, int top, int right, IStack stack) {
        Pico8.Pal();
        Item item = stack.Item;
        string name = item.Name;
        if (stack is ToolStack tool) {
            if ((int)tool.Power is >= (int)Power.Wood and <= (int)Power.Gem)
                _ = name.Insert(0, $"{tool.Power} ");
        }
        if (item.Pal.Count >= 0) Pico8.Pal(item.Pal);
        Pico8.Spr(item.Sprite, left, top - 2);
        Pico8.Pal();
        Pico8.Print(item.Name, left + 10, top, PicoColor._07White);
        if (stack.Count is null) return;
        string c = stack.Count.ToString()!;
        Pico8.Print(c, right - (c.Length * 4) - 10, top, PicoColor._07White);
    }
}

internal class ChestMenu : Menu {
    internal InventoryMenu[] Panes;
    internal int SelX;

    internal ChestMenu(List<IStack> contents, ref InventoryMenu inventory) : base("chest", contents) {
        Panes = [new(contents, "chest"), inventory];
    }

    internal override bool HandleInput() {
        if (Pico8.Btnp(PicoButton.Left, repeat: true)) { MenuLeft(); }
        if (Pico8.Btnp(PicoButton.Right, repeat: true)) { MenuRight(); }
        return base.HandleInput();
    }
    internal virtual void MenuLeft() { SelX--; SelX %= Panes.Length; }
    internal virtual void MenuRight() { SelX++; SelX %= Panes.Length; }
    internal override void MenuUp() { Panes[SelX].MenuUp(); }
    internal override void MenuDown() { Panes[SelX].MenuDown(); }
    internal override void PrimaryAction() {
        // swap stack
    }
}

internal class CraftingMenu(List<IStack> recipes, List<ItemStack> inventory, string title) : Menu(title, recipes) {
    internal List<ItemStack> Inventory = inventory;

    internal override void MenuUp() { SelY--; SelY %= Contents.Count; }
    internal override void MenuDown() { SelY++; SelY %= Contents.Count; }
    internal override void PrimaryAction() {
        // craft item
    }
}

internal class Recipe(Item result, List<ItemStack> ingredients, int count = 1) : ItemStack(result, count) {
    internal List<ItemStack> Ingredients = ingredients;
}

internal class Item(string name, int sprite, List<PicoColor> pal) {
    internal string Name = name;
    internal int Sprite = sprite;
    internal List<PicoColor> Pal = pal;
}

internal interface IStack {
    internal Item Item { get; }
    internal int? Count { get; }
}

internal class ItemStack(Item item, int? count) : IStack {
    public Item Item { get; } = item;
    public int? Count { get; } = count;
}

internal enum Power {
    Wood = 1,
    Stone = 2,
    Iron = 3,
    Gold = 4,
    Gem = 5,
}

internal class ToolStack : ItemStack {
    internal Power Power;

    internal ToolStack(Item item, Power power, List<PicoColor> pal) : base(item, null) {
        Power = power;
        for (int i = 0; i < pal.Count; i++) {
            if ((int)pal[i] != i + 1) { item.Pal[i] = pal[i]; }
        }
    }
}

internal class InventoryMenu(List<IStack> contents, string title, int selY = 0, int offY = 0) : Menu(title, contents, selY, offY) {
    internal override void MenuUp() { SelY--; SelY %= Contents.Count; }
    internal override void MenuDown() { SelY++; SelY %= Contents.Count; }
    internal override void PrimaryAction() {
        // equip stack
    }
}
