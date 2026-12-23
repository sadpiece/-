using System;
using System.Collections.Generic;

namespace DiploMna
{
    public class TerritoryManager
    {
        public int CityRadius { get; set; }
        public List<(int x, int y)> Territories { get; private set; }
        public List<(int x, int y)> Outposts { get; private set; }

        // ВИПРАВЛЕНО: Виносимо масиви напрямків на рівень класу, щоб не перестворювати їх тисячі разів (Принцип DRY)
        private readonly int[] _dx = { 0, 0, -1, 1, -1, 1, -1, 1 };
        private readonly int[] _dy = { -1, 1, 0, 0, -1, -1, 1, 1 };

        public TerritoryManager(int startRadius)
        {
            CityRadius = startRadius;
            Territories = new List<(int x, int y)>();
            Outposts = new List<(int x, int y)>();
        }

        private int EvaluateTileUtility(World world, int tx, int ty, int centerX, int centerY)
        {
            int score = 0;
            int scanRadius = GameConfig.TerritoryScanRadius;

            // 1. ОЦІНКА РЕСУРСІВ (ВИПРАВЛЕНО: Використовуємо GameConfig замість world.Width/world.Height)
            int minX = Math.Max(0, tx - scanRadius);
            int maxX = Math.Min(GameConfig.MapWidth - 1, tx + scanRadius);
            int minY = Math.Max(0, ty - scanRadius);
            int maxY = Math.Min(GameConfig.MapHeight - 1, ty + scanRadius);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    TileType sym = world.Map[x, y].Type;

                    if (sym == TileType.TreeBig)
                    {
                        score += GameConfig.ScoreTreeBig;
                    }
                    else if (sym == TileType.TreeMedium)
                    {
                        score += GameConfig.ScoreTreeMedium;
                    }
                    else if (sym == TileType.Sapling)
                    {
                        score += GameConfig.ScoreSapling;
                    }
                }
            }

            // 2. БОНУС ЗА КОМПАКТНІСТЬ
            int friendlyNeighbors = 0;

            for (int i = 0; i < 8; i++)
            {
                int nx = tx + _dx[i];
                int ny = ty + _dy[i];

                // ВИПРАВЛЕНО: Використовуємо наш єдиний перевіряльник меж карти!
                if (world.IsValidPosition(nx, ny))
                {
                    if (world.Map[nx, ny].Zone != ZoneType.Wilderness)
                    {
                        friendlyNeighbors++;
                    }
                }
            }
            score += friendlyNeighbors * GameConfig.ScoreFriendlyNeighbor;

            // 3. ПРІОРИТЕТ ЯДРА МІСТА
            double distToCenter = Math.Sqrt(Math.Pow(tx - centerX, 2) + Math.Pow(ty - centerY, 2));

            if (distToCenter <= CityRadius)
            {
                score += GameConfig.CoreCityBonus - (int)distToCenter * GameConfig.CoreCityPenaltyMultiplier;
            }
            else
            {
                score -= (int)distToCenter * GameConfig.DistPenaltyMultiplier; // Застосовуємо штраф за віддаленість
            }

            return score;
        }

        public void ExpandBorders(World world, int centerX, int centerY, int currentPopulation)
        {
            // ВИПРАВЛЕНО: Замінили магічне число 2 на константу з конфігу
            if (Territories.Count >= currentPopulation * GameConfig.TilesPerCitizen)
            {
                return;
            }

            int bestX = -1;
            int bestY = -1;
            int bestScore = -1;

            foreach (var tile in Territories)
            {
                for (int i = 0; i < 8; i++)
                {
                    int nx = tile.x + _dx[i];
                    int ny = tile.y + _dy[i];

                    if (world.IsValidPosition(nx, ny))
                    {
                        if (world.Map[nx, ny].Zone == ZoneType.Wilderness &&
                            world.Map[nx, ny].Type != TileType.Water &&
                            world.Map[nx, ny].Type != TileType.Mountain)
                        {
                            int score = EvaluateTileUtility(world, nx, ny, centerX, centerY);

                            // ВИПРАВЛЕНО: Замінили магічне число 3
                            score += world.Rand.Next(0, GameConfig.TerritoryRandomBonusMax);

                            if (score > bestScore)
                            {
                                bestScore = score;
                                bestX = nx;
                                bestY = ny;
                            }
                        }
                    }
                }
            }

            if (bestX != -1)
            {
                Territories.Add((bestX, bestY));
                world.Map[bestX, bestY].Zone = ZoneType.Country;

                UpdateCityZone(world, centerX, centerY);
            }
        }

        private void UpdateCityZone(World world, int centerX, int centerY)
        {
            foreach (var tile in Territories)
            {
                double dist = Math.Sqrt(Math.Pow(tile.x - centerX, 2) + Math.Pow(tile.y - centerY, 2));

                if (dist <= CityRadius)
                {
                    world.Map[tile.x, tile.y].Zone = ZoneType.City;
                }
                else
                {
                    world.Map[tile.x, tile.y].Zone = ZoneType.Country;
                }
            }
        }

        public void InitializeStartingTerritory(World world, int centerX, int centerY)
        {
            Territories.Clear();

            int minX = Math.Max(0, centerX - CityRadius);
            int maxX = Math.Min(GameConfig.MapWidth - 1, centerX + CityRadius);
            int minY = Math.Max(0, centerY - CityRadius);
            int maxY = Math.Min(GameConfig.MapHeight - 1, centerY + CityRadius);

            bool hasCenter = false;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    double dist = Math.Sqrt(Math.Pow(x - centerX, 2) + Math.Pow(y - centerY, 2));
                    if (dist <= CityRadius)
                    {
                        bool isCenter = (x == centerX && y == centerY);
                        TileType type = world.Map[x, y].Type;

                        if (!isCenter && (type == TileType.Water || type == TileType.Mountain))
                        {
                            continue;
                        }

                        Territories.Add((x, y));
                        world.Map[x, y].Zone = ZoneType.City;

                        if (isCenter)
                        {
                            hasCenter = true;
                        }
                    }
                }
            }

            if (!hasCenter && world.IsValidPosition(centerX, centerY))
            {
                Territories.Add((centerX, centerY));
                world.Map[centerX, centerY].Zone = ZoneType.City;
            }
        }

        public static bool IsNaturalBuildableTerrain(TileType type)
        {
            return type == TileType.Grass
                || type == TileType.TreeBig
                || type == TileType.TreeMedium
                || type == TileType.Sapling
                || type == TileType.BerryBush
                || type == TileType.BerryBushEmpty;
        }

        public bool TryExpandForFarm(World world, int width, int height, int maxSearchDistance, out int bestX, out int bestY)
        {
            bestX = -1;
            bestY = -1;

            if (Territories.Count == 0 || width <= 0 || height <= 0)
            {
                return false;
            }

            var owned = new HashSet<(int x, int y)>(Territories);
            int minTX = int.MaxValue, maxTX = int.MinValue;
            int minTY = int.MaxValue, maxTY = int.MinValue;
            long sumX = 0, sumY = 0;

            foreach (var (tx, ty) in Territories)
            {
                if (tx < minTX) minTX = tx;
                if (tx > maxTX) maxTX = tx;
                if (ty < minTY) minTY = ty;
                if (ty > maxTY) maxTY = ty;
                sumX += tx;
                sumY += ty;
            }

            float centerX = (float)sumX / Territories.Count;
            float centerY = (float)sumY / Territories.Count;

            int searchMinX = Math.Max(0, minTX - maxSearchDistance);
            int searchMaxX = Math.Min(GameConfig.MapWidth - width, maxTX + maxSearchDistance);
            int searchMinY = Math.Max(0, minTY - maxSearchDistance);
            int searchMaxY = Math.Min(GameConfig.MapHeight - height, maxTY + maxSearchDistance);

            // 1. Шукаємо найближчий прямокутник, напряму суміжний із поточною територією (без містків)
            float bestDistSq = float.MaxValue;
            for (int y = searchMinY; y <= searchMaxY; y++)
            {
                for (int x = searchMinX; x <= searchMaxX; x++)
                {
                    if (!IsRectAnnexable(world, owned, x, y, width, height, out bool touchesOwned, out bool hasWilderness))
                    {
                        continue;
                    }

                    if (!touchesOwned || !hasWilderness)
                    {
                        continue;
                    }

                    float dx = (x + (width - 1) * 0.5f) - centerX;
                    float dy = (y + (height - 1) * 0.5f) - centerY;
                    float distSq = dx * dx + dy * dy;

                    if (distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        bestX = x;
                        bestY = y;
                    }
                }
            }

            if (bestX != -1)
            {
                AnnexRectangle(world, owned, bestX, bestY, width, height);
                return true;
            }

            // 2. Запасний варіант: шукаємо найближчий придатний прямокутник із мінімальним прохідним містком
            List<(int x, int y)>? bestBridge = null;
            for (int y = searchMinY; y <= searchMaxY; y++)
            {
                for (int x = searchMinX; x <= searchMaxX; x++)
                {
                    if (!IsRectAnnexable(world, owned, x, y, width, height, out _, out bool hasWilderness) || !hasWilderness)
                    {
                        continue;
                    }

                    List<(int x, int y)>? bridge = FindLandBridge(world, owned, x, y, width, height, maxSearchDistance);
                    if (bridge == null)
                    {
                        continue;
                    }

                    float dx = (x + (width - 1) * 0.5f) - centerX;
                    float dy = (y + (height - 1) * 0.5f) - centerY;
                    float distSq = dx * dx + dy * dy;

                    if (distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        bestX = x;
                        bestY = y;
                        bestBridge = bridge;
                    }
                }
            }

            if (bestX != -1)
            {
                if (bestBridge != null)
                {
                    foreach (var (bx, by) in bestBridge)
                    {
                        if (owned.Add((bx, by)))
                        {
                            Territories.Add((bx, by));
                            world.Map[bx, by].Zone = ZoneType.Country;
                        }
                    }
                }

                AnnexRectangle(world, owned, bestX, bestY, width, height);
                return true;
            }

            return false;
        }

        private static bool IsRectAnnexable(
            World world,
            HashSet<(int x, int y)> owned,
            int startX,
            int startY,
            int width,
            int height,
            out bool touchesOwned,
            out bool hasWilderness)
        {
            touchesOwned = false;
            hasWilderness = false;

            int[] ox = { 0, 0, -1, 1 };
            int[] oy = { -1, 1, 0, 0 };

            for (int dy = 0; dy < height; dy++)
            {
                for (int dx = 0; dx < width; dx++)
                {
                    int x = startX + dx;
                    int y = startY + dy;

                    if (!world.IsValidPosition(x, y))
                    {
                        return false;
                    }

                    Tile tile = world.Map[x, y];
                    if (!IsNaturalBuildableTerrain(tile.Type))
                    {
                        return false;
                    }

                    bool isOwned = owned.Contains((x, y));
                    if (!isOwned && tile.Zone != ZoneType.Wilderness)
                    {
                        return false;
                    }

                    if (!isOwned)
                    {
                        hasWilderness = true;
                    }
                    else
                    {
                        touchesOwned = true;
                    }

                    if (!touchesOwned)
                    {
                        for (int i = 0; i < 4; i++)
                        {
                            if (owned.Contains((x + ox[i], y + oy[i])))
                            {
                                touchesOwned = true;
                                break;
                            }
                        }
                    }
                }
            }

            return true;
        }

        private static List<(int x, int y)>? FindLandBridge(
            World world,
            HashSet<(int x, int y)> owned,
            int rectX,
            int rectY,
            int width,
            int height,
            int maxDistance)
        {
            var rectCells = new HashSet<(int x, int y)>();
            var queue = new Queue<(int x, int y, int dist)>();
            var parent = new Dictionary<(int x, int y), (int x, int y)?>();

            for (int dy = 0; dy < height; dy++)
            {
                for (int dx = 0; dx < width; dx++)
                {
                    var cell = (rectX + dx, rectY + dy);
                    rectCells.Add(cell);
                    queue.Enqueue((cell.Item1, cell.Item2, 0));
                    parent[cell] = null;
                }
            }

            int[] ox = { 0, 0, -1, 1 };
            int[] oy = { -1, 1, 0, 0 };

            while (queue.Count > 0)
            {
                var (cx, cy, dist) = queue.Dequeue();
                if (dist >= maxDistance)
                {
                    continue;
                }

                for (int i = 0; i < 4; i++)
                {
                    int nx = cx + ox[i];
                    int ny = cy + oy[i];
                    var next = (nx, ny);

                    if (!world.IsValidPosition(nx, ny) || parent.ContainsKey(next))
                    {
                        continue;
                    }

                    if (owned.Contains(next))
                    {
                        var bridge = new List<(int x, int y)>();
                        (int x, int y)? trace = (cx, cy);
                        while (trace.HasValue)
                        {
                            if (!rectCells.Contains(trace.Value) && !owned.Contains(trace.Value))
                            {
                                bridge.Add(trace.Value);
                            }
                            trace = parent[trace.Value];
                        }
                        return bridge;
                    }

                    Tile tile = world.Map[nx, ny];
                    if (tile.Zone != ZoneType.Wilderness || !IsNaturalBuildableTerrain(tile.Type))
                    {
                        continue;
                    }

                    parent[next] = (cx, cy);
                    queue.Enqueue((nx, ny, dist + 1));
                }
            }

            return null;
        }

        private void AnnexRectangle(World world, HashSet<(int x, int y)> owned, int startX, int startY, int width, int height)
        {
            for (int dy = 0; dy < height; dy++)
            {
                for (int dx = 0; dx < width; dx++)
                {
                    int x = startX + dx;
                    int y = startY + dy;
                    if (owned.Add((x, y)))
                    {
                        Territories.Add((x, y));
                        world.Map[x, y].Zone = ZoneType.Country;
                    }
                }
            }
        }
    }
}