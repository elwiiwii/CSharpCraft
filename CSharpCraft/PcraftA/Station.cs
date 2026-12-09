namespace CSharpCraft.PcraftA;

internal abstract class Station(int x, int y) {
    internal int X = x;
    internal int Y = y;
    internal virtual Menu OpenStationMenu(InventoryMenu inventory) {
        return inventory;
    }
}

internal class ChestStation(int x, int y) : Station(x, y) {
    internal List<ItemStack> Contents = [];
    // update
    internal override Menu OpenStationMenu(InventoryMenu inventory) {
        return new ChestMenu(ref Contents, ref inventory);
    }
}

internal abstract class CraftingStation(int x, int y) : Station(x, y) {
    internal List<ItemStack> Recipes = [];
    // update
    internal override Menu OpenStationMenu(InventoryMenu inventory) {
        return new CraftingMenu(Recipes, ref inventory.Contents, "");
    }
}