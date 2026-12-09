using PSharp8.Graphics;

namespace CSharpCraft.PcraftA;

internal class Item(string name, int sprite, List<PicoColor> pal) {
    internal string Name = name;
    internal int Sprite = sprite;
    internal List<PicoColor> Pal = pal;
}

internal abstract class ItemStack(Item item, int? count) {
    internal Item Item = item;
    internal int? Count = count;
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

internal enum Power {
    Wood = 1,
    Stone = 2,
    Iron = 3,
    Gold = 4,
    Gem = 5,
}

internal class Recipe(Item result, List<ItemStack> ingredients, int count = 1) : ItemStack(result, count) {
    internal List<ItemStack> Ingredients = ingredients;
}
