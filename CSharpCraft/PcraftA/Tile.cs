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
}

internal abstract class SingleHitTile : Tile {

}

internal abstract class SpawnableTile : SingleHitTile {

}

internal abstract class WallTile : Tile {
    internal int Health;
}

internal class GrWater : SingleHitTile {

}

internal class GrSand : SpawnableTile {

}

internal class GrGrass : SpawnableTile {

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
