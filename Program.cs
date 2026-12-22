using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace DiploMna
{
    class Program
    {
        static void Main(string[] args)
        {
            int currentTurn = 0;
            Random globalRand = new Random();

            World world = new World(globalRand);
            List<Settlement> allSettlements = new List<Settlement>();
            List<Settlement> newSettlementsBuffer = new List<Settlement>();

            Console.CursorVisible = false;

            world.Generate();

            // СТВОРИЛИ СТОЛИЦЮ
            Settlement capital = new Settlement(
                GameConfig.MapWidth / 2,
                GameConfig.MapHeight / 2,
                GameConfig.InitialWorkers,
                GameConfig.InitialWood,
                GameConfig.InitialFood
            );

            allSettlements.Add(capital);

            capital.Territory.InitializeStartingTerritory(world, capital.CenterX, capital.CenterY);

            // Ставимо ратушу
            var startPos = capital.Territory.Territories[0];
            world.Map[startPos.x, startPos.y].Type = TileType.CityHall;
            world.Map[startPos.x, startPos.y].Zone = ZoneType.City;

            Renderer renderer = new Renderer();
            Stopwatch gameTimer = new Stopwatch();
            gameTimer.Start();

            while (true)
            {
                if (gameTimer.ElapsedMilliseconds >= GameConfig.TickRateMs)
                {
                    gameTimer.Restart();

                    // ==========================================
                    // 1. ОНОВЛЕННЯ ЛОГІКИ (UPDATE)
                    // ==========================================
                    world.Update(currentTurn);

                    for (int i = allSettlements.Count - 1; i >= 0; i--)
                    {
                        var city = allSettlements[i];

                        if (city.Demographics.TotalPopulation <= 0)
                        {
                            allSettlements.RemoveAt(i);
                            continue;
                        }

                        city.Update(world, currentTurn);
                    }

                    if (newSettlementsBuffer.Count > 0)
                    {
                        foreach (var nc in newSettlementsBuffer)
                        {
                            allSettlements.Add(nc);

                            var pos = nc.Territory.Territories[0];
                            world.Map[pos.x, pos.y].Type = TileType.CityHall;
                            world.Map[pos.x, pos.y].Zone = ZoneType.City;
                        }
                        newSettlementsBuffer.Clear();
                    }

                    // ==========================================
                    // 2. ВІДМАЛЬОВКА (RENDER)
                    // ==========================================
                    renderer.DrawFrame(world, allSettlements, currentTurn);

                    currentTurn++;
                }
                else
                {
                    Thread.Sleep(1);
                }
            }
        }
    }
}