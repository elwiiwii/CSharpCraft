using PSharp8.Input;

namespace CSharpCraft.PcraftA;

internal class Menu(List<ItemStack> list, int selY = 0) {
    internal List<ItemStack> List = list;
    internal int SelY = selY;

    internal virtual bool HandleInput() {
        if (Pico8.Btnp(PicoButton.Up, repeat: true)) { MenuUp(); }
        if (Pico8.Btnp(PicoButton.Down, repeat: true)) { MenuDown(); }
        if (Pico8.Btnp(PicoButton.Primary, repeat: false)) { PrimaryAction(); }
        return Pico8.Btnp(PicoButton.Secondary, repeat: false) && ExitMenu();
    }

    internal virtual void MenuUp() { SelY--; SelY %= List.Count; }

    internal virtual void MenuDown() { SelY++; SelY %= List.Count; }

    internal virtual void PrimaryAction() { }

    internal virtual bool ExitMenu() { return true; }
}

internal class ChestMenu : Menu {
    internal InventoryMenu[] Panes;
    internal int SelX;

    internal ChestMenu(List<ItemStack> contents, ref InventoryMenu inventory) : base(contents) {
        Panes = [new(contents), inventory];
    }

    internal override bool HandleInput() {
        if (Pico8.Btnp(PicoButton.Left, repeat: true)) { MenuLeft(); }
        if (Pico8.Btnp(PicoButton.Right, repeat: true)) { MenuRight(); }
        return base.HandleInput();
    }

    internal virtual void MenuLeft() {
        SelX--;
        SelX %= Panes.Length;
    }

    internal virtual void MenuRight() {
        SelX++;
        SelX %= Panes.Length;
    }

    internal override void MenuUp() {
        Panes[SelX].MenuUp();
    }

    internal override void MenuDown() {
        Panes[SelX].MenuDown();
    }

    internal override void PrimaryAction() {
        // swap stack
    }
}

internal class CraftingMenu(Recipe[] recipes, List<ItemStack> inventory) : Menu(inventory) {
    internal Recipe[] Recipes = recipes;

    internal override void PrimaryAction() {
        // craft item
    }
}

internal class Recipe(ItemStack result, List<ItemStack> ingredients) {
    internal ItemStack Result = result;
    internal List<ItemStack> Ingredients = ingredients;
}

internal class Item(string name, int sprite) {
    internal string Name = name;
    internal int Sprite = sprite;
}

internal class ItemStack(Item item, int count) {
    internal Item Item = item;
    internal int Count = count;
}

internal class InventoryMenu(List<ItemStack> list, int selY = 0) : Menu(list, selY) {


    internal override void PrimaryAction() {
        // equip stack
    }
}
