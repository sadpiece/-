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

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    double dist = Math.Sqrt(Math.Pow(x - centerX, 2) + Math.Pow(y - centerY, 2));
                    if (dist <= CityRadius)
                    {
                        Territories.Add((x, y));
                        world.Map[x, y].Zone = ZoneType.City;
                    }
                }
            }
        }
    }
}