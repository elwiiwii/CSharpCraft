namespace CSharpCraft.PcraftA;

internal abstract class Level {
    internal int X;
    internal int Y;
    internal int Size;
    internal Tile[,] TileGrid;
    internal List<Entity> Entities;
    internal List<Player> Players;
    internal List<Zombie> Zombies;
    internal int Time;
    internal Level(int x, int y, int size) {
        X = x;
        Y = y;
        int nextPow2 = 4;
        while (nextPow2 < size) nextPow2 <<= 1;
        Size = nextPow2;
        TileGrid = new Tile[Size, Size];
        Entities = [];
        Players = [];
        Zombies = [];
    }
    // update
    internal virtual void GenerateLevel() {
        Tile[,] tileGrid;
        while (true) {
            if (!TryGenerateValidTileGrid(out tileGrid)) continue;
            List<(int, int)> checkedIndexes = [];
            int margin = Size / 8;
            int spawnSize = Size - margin * 2;
            while (checkedIndexes.Count < spawnSize * spawnSize) {
                int x = margin + F32.FloorToInt(Pico8.Rnd(spawnSize));
                int y = margin + F32.FloorToInt(Pico8.Rnd(spawnSize));
                if (checkedIndexes.Contains((x, y))) continue;
                checkedIndexes.Add((x, y));
                Tile tile = TileGrid[x, y];
                if (tile is not SpawnableTile) continue;
                Players.Add(new(F32.FromInt(x * 16 + 8), F32.FromInt(y * 16 + 8)));
                break;
            }
            if (Players.Count > 0) break;
        }
        TileGrid = tileGrid;
        int center = Size / 2;
        for (int i = -1; i <= 1; i++) {
            for (int j = -1; j <= 1; j++) {
                ReplaceLadderRing(center + i, center + j);
            }
        }
        TileGrid[center, center] = new GrLadder();
    }
    internal virtual bool TryGenerateValidTileGrid(out Tile[,] tileGrid) {
        tileGrid = new Tile[Size, Size];
        double[,] baseNoise = GenerateNoiseGrid(0.9, 0.2, Size);
        double[,] borderNoise = GenerateNoiseGrid(0.9, 0.4, 8);
        double[,] clumpNoise = GenerateNoiseGrid(0.9, 0.3, 8);
        double[,] scatterNoise = GenerateNoiseGrid(0.8, 1.1, 4);
        for (int x = 0; x < Size; x++) {
            for (int y = 0; y < Size; y++) {
                double borderScore = Math.Abs(baseNoise[x, y] - borderNoise[x, y]);
                double clumpScore = Math.Abs(baseNoise[x, y] - clumpNoise[x, y]);
                double scatterScore = Math.Abs(baseNoise[x, y] - scatterNoise[x, y]);
                double xDist2Center = Math.Abs((double)x / Size - 0.5) * 2;
                double yDist2Center = Math.Abs((double)y / Size - 0.5) * 2;
                double distanceToCenter = Math.Max(xDist2Center, yDist2Center);
                distanceToCenter = Math.Pow(distanceToCenter, 4);
                double insideScore = (borderScore - distanceToCenter) * 4;
                tileGrid[x, y] = insideScore switch {
                    > 0.6 => scatterScore > 0.5 ? GetScatterTile() : GetInsideTile(),
                    > 0.3 => clumpScore > 0.5 ? GetClumpTile() : GetBorderTile(),
                    _ => GetOutsideTile()
                };
            }
        }
        return IsValid(tileGrid);
    }
    internal virtual double[,] GenerateNoiseGrid(double startScale, double scaleModifier, int featureSize) {
        int gridSize = Size + 1;
        const int randomRange = 1;
        const double startValue = randomRange / 2.0;
        double[,] noiseGrid = new double[gridSize, gridSize];
        for (int i = 0; i < gridSize; i++) {
            for (int j = 0; j < gridSize; j++) {
                noiseGrid[i, j] = startValue;
            }
        }
        int cellSize = Size;
        double scale = startScale;
        const int minSize = 1;
        while (cellSize > minSize) {
            double curScale = (cellSize == featureSize) ? 1 : scale;
            for (int leftX = 0; leftX < Size; leftX += cellSize) {
                for (int topY = 0; topY < Size; topY += cellSize) {
                    double topLeft = noiseGrid[leftX, topY];
                    double topRight = noiseGrid[leftX + cellSize, topY];
                    double botLeft = noiseGrid[leftX, topY + cellSize];
                    double botRight = noiseGrid[leftX + cellSize, topY + cellSize];

                    double topAvg = (topLeft + topRight) / 2.0;
                    double leftAvg = (topLeft + botLeft) / 2.0;
                    double midAvg = (topLeft + topRight + botLeft + botRight) / 4.0;

                    int midX = leftX + cellSize / 2;
                    int midY = topY + cellSize / 2;
                    noiseGrid[midX, topY] = topAvg + (Pico8.Rnd(randomRange).Double - startValue) * curScale;
                    noiseGrid[leftX, midY] = leftAvg + (Pico8.Rnd(randomRange).Double - startValue) * curScale;
                    noiseGrid[midX, midY] = midAvg + (Pico8.Rnd(randomRange).Double - startValue) * curScale;
                }
            }
            cellSize /= 2;
            scale *= scaleModifier;
        }
        return noiseGrid;
    }
    internal abstract Tile GetOutsideTile();
    internal abstract Tile GetBorderTile();
    internal abstract Tile GetInsideTile();
    internal abstract Tile GetClumpTile();
    internal abstract Tile GetScatterTile();
    internal virtual bool IsValid(Tile[,] tileGrid) { return true; }
    internal abstract void ReplaceLadderRing(int x, int y);
    internal virtual void SpawnZombies(Player player) {
        Zombies = [];
        for (int i = 0; i < Size; i++) {
            for (int j = 0; j < Size; j++) {
                Tile tile = GetTile(i, j);
                int zombieX = i * 16 + 8;
                int zombieY = j * 16 + 8;
                F32 xDist = F32.Abs(zombieX - player.X);
                F32 yDist = F32.Abs(zombieY - player.Y);
                F32 dist = F32.Max(xDist, yDist);
                if (Pico8.Rnd(100) < 3 && tile is SpawnableTile && dist > 50) {
                    Zombies.Add(new Zombie(zombieX, zombieY));
                }
            }
        }
    }
    internal abstract Tile GetTile(int x, int y);
}

internal class Island(int x, int y, int size) : Level(x, y, size) {
    // update
    internal override Tile GetOutsideTile() { return new GrWater(); }
    internal override Tile GetBorderTile() { return new GrSand(); }
    internal override Tile GetInsideTile() { return new GrGrass(); }
    internal override Tile GetClumpTile() { return new GrStone(); }
    internal override Tile GetScatterTile() { return new GrTree(); }
    internal override bool IsValid(Tile[,] tiles) {
        return tiles.OfType<GrStone>().Count() >= 30 &&
               tiles.OfType<GrTree>().Count() >= 30;
    }
    internal override void ReplaceLadderRing(int x, int y) {
        TileGrid[x, y] = new GrStone();
    }
    internal override Tile GetTile(int x, int y) {
        throw new NotImplementedException();
    }
}

internal class Cave(int x, int y, int size) : Level(x, y, size) {
    // update
    internal override Tile GetOutsideTile() { return new GrStone(); }
    internal override Tile GetBorderTile() { return new GrIron(); }
    internal override Tile GetInsideTile() { return new GrSand(); }
    internal override Tile GetClumpTile() { return new GrGold(); }
    internal override Tile GetScatterTile() { return new GrGem(); }
    internal override bool IsValid(Tile[,] tiles) {
        return tiles.OfType<GrIron>().Count() >= 30 &&
               tiles.OfType<GrGold>().Count() >= 20 &&
               tiles.OfType<GrGem>().Count() >= 15;
    }
    internal override void ReplaceLadderRing(int x, int y) {
        TileGrid[x, y] = new GrSand();
    }
    internal override Tile GetTile(int x, int y) {
        throw new NotImplementedException();
    }
}
