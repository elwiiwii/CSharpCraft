namespace CSharpCraft.PcraftA;

internal abstract class Tile {
    protected Station? Station;
    // update
    internal virtual bool TryGetStation(out Station? station) {
        station = null;
        if (Station is null) return false;
        station = Station;
        return true;
    }
    internal virtual bool IsPlaceable() { return false; }
    internal virtual bool IsWall() { return false; }
}

internal abstract class SingleHitTile : Tile {

}

internal abstract class PlaceableTile : SingleHitTile {
    // update
    internal override bool IsPlaceable() { return true; }
}

internal abstract class WallTile : Tile {
    internal int Health;
    // update
    internal override bool IsWall() { return true; }
}

internal class GrWater : SingleHitTile {

}

internal class GrSand : PlaceableTile {

}

internal class GrGrass : PlaceableTile {

}

internal class GrFarm : SingleHitTile {

}

internal class GrWheat : SingleHitTile {

}

internal class GrTree : WallTile {

}

internal class GrStone : WallTile {
}

internal class GrIron : WallTile {

}

internal class GrGold : WallTile {

}

internal class GrGem : WallTile {

}

internal class GrLadder : Tile {

}
