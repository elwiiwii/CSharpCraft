namespace CSharpCraft.PcraftA;

internal class Station(int x, int y) {
    internal int X = x;
    internal int Y = y;

    internal virtual Menu OpenStationMenu(Inventory inventory) {
        return new();
    }
}

internal class ChestStation(int x, int y) : Station(x, y) {
    internal List<Item> Contents = [];

    internal override Menu OpenStationMenu(Inventory inventory) {
        return new ChestMenu(Contents, inventory);
    }
}

internal class CraftingStation(int x, int y) : Station(x, y) {
    internal Recipe[] Recipes = [];

    internal override Menu OpenStationMenu(Inventory inventory) {
        return new CraftingMenu(Recipes, inventory);
    }
}