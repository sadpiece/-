using System;
using System.Collections.Generic;

namespace DiploMna
{
    public class Simulation
    {
        public int Seed { get; }
        public Random Rand { get; }
        public World World { get; }
        public List<Settlement> Settlements { get; }
        public int CurrentTurn { get; private set; }

        private readonly List<Settlement> _newSettlementsBuffer;

        public Simulation(int seed)
        {
            Seed = seed;
            Rand = new Random(seed);
            World = new World(Rand);
            Settlements = new List<Settlement>();
            _newSettlementsBuffer = new List<Settlement>();
            CurrentTurn = 0;
        }

        public void Initialize(LeaderTraits? capitalTraits = null)
        {
            Settlements.Clear();
            _newSettlementsBuffer.Clear();
            CurrentTurn = 0;

            World.Generate();

            var (startX, startY) = FindNearestValidStart(World, GameConfig.MapWidth / 2, GameConfig.MapHeight / 2);

            Settlement capital = new Settlement(
                startX,
                startY,
                GameConfig.InitialWorkers,
                GameConfig.InitialWood,
                GameConfig.InitialFood,
                GameConfig.InitialStone,
                capitalTraits
            );

            Settlements.Add(capital);
            capital.Territory.InitializeStartingTerritory(World, capital.CenterX, capital.CenterY);

            if (World.IsValidPosition(capital.CenterX, capital.CenterY))
            {
                World.Map[capital.CenterX, capital.CenterY].Type = TileType.CityHall;
                World.Map[capital.CenterX, capital.CenterY].Zone = ZoneType.City;
            }
        }

        public void Step()
        {
            World.Update(CurrentTurn);

            for (int i = Settlements.Count - 1; i >= 0; i--)
            {
                var city = Settlements[i];

                if (city.Demographics.TotalPopulation <= 0)
                {
                    city.Collapse(World);
                    Settlements.RemoveAt(i);
                    continue;
                }

                city.Update(World, CurrentTurn);

                if (city.Demographics.TotalPopulation <= 0)
                {
                    Settlements.RemoveAt(i);
                }
            }

            if (_newSettlementsBuffer.Count > 0)
            {
                foreach (var nc in _newSettlementsBuffer)
                {
                    Settlements.Add(nc);

                    if (World.IsValidPosition(nc.CenterX, nc.CenterY))
                    {
                        World.Map[nc.CenterX, nc.CenterY].Type = TileType.CityHall;
                        World.Map[nc.CenterX, nc.CenterY].Zone = ZoneType.City;
                    }
                }
                _newSettlementsBuffer.Clear();
            }

            CurrentTurn++;
        }

        private static (int x, int y) FindNearestValidStart(World world, int originX, int originY)
        {
            int bestGrassX = -1, bestGrassY = -1, bestGrassDistSq = int.MaxValue;
            int bestFallbackX = originX, bestFallbackY = originY, bestFallbackDistSq = int.MaxValue;

            for (int y = 0; y < GameConfig.MapHeight; y++)
            {
                for (int x = 0; x < GameConfig.MapWidth; x++)
                {
                    TileType type = world.Map[x, y].Type;
                    if (type == TileType.Water || type == TileType.Mountain)
                    {
                        continue;
                    }

                    int dx = x - originX;
                    int dy = y - originY;
                    int distSq = dx * dx + dy * dy;

                    if (type == TileType.Grass && distSq < bestGrassDistSq)
                    {
                        bestGrassDistSq = distSq;
                        bestGrassX = x;
                        bestGrassY = y;
                    }

                    if (distSq < bestFallbackDistSq)
                    {
                        bestFallbackDistSq = distSq;
                        bestFallbackX = x;
                        bestFallbackY = y;
                    }
                }
            }

            return bestGrassX != -1 ? (bestGrassX, bestGrassY) : (bestFallbackX, bestFallbackY);
        }
    }
}
