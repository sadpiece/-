using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace DiploMna
{
    class Program
    {
        static void Main(string[] args)
        {
            bool headless = false;
            int ticks = 1000;
            int seed = Environment.TickCount;
            string traitsName = "default";

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (arg == "--headless")
                {
                    headless = true;
                    if (i + 1 < args.Length && int.TryParse(args[i + 1], out int parsedTicks) && parsedTicks > 0)
                    {
                        ticks = parsedTicks;
                        i++;
                    }
                }
                else if (arg == "--seed" && i + 1 < args.Length && int.TryParse(args[i + 1], out int parsedSeed))
                {
                    seed = parsedSeed;
                    i++;
                }
                else if (arg == "--traits" && i + 1 < args.Length)
                {
                    traitsName = args[i + 1].ToLowerInvariant();
                    i++;
                }
            }

            LeaderTraits traits = ResolveTraits(traitsName);
            Simulation simulation = new Simulation(seed);
            simulation.Initialize(traits);

            if (headless)
            {
                RunHeadless(simulation, ticks, traitsName, traits);
                return;
            }

            RunInteractive(simulation);
        }

        private static LeaderTraits ResolveTraits(string traitsName)
        {
            return traitsName switch
            {
                "cautious" => new LeaderTraits(0.2f, 0.3f, 0.9f, 0.8f, 0.1f),
                "ambitious" => new LeaderTraits(0.5f, 0.95f, 0.25f, 0.6f, 0.6f),
                "greedy" => new LeaderTraits(0.95f, 0.7f, 0.2f, 0.4f, 0.4f),
                _ => new LeaderTraits(0.5f, 0.5f, 0.5f, 0.8f, 0.3f)
            };
        }

        private static void RunInteractive(Simulation simulation)
        {
            Console.CursorVisible = false;
            Renderer renderer = new Renderer();
            Stopwatch gameTimer = new Stopwatch();
            gameTimer.Start();

            while (true)
            {
                if (gameTimer.ElapsedMilliseconds >= GameConfig.TickRateMs)
                {
                    gameTimer.Restart();
                    simulation.Step();
                    renderer.DrawFrame(simulation.World, simulation.Settlements, simulation.CurrentTurn);
                }
                else
                {
                    Thread.Sleep(1);
                }
            }
        }

        private static void RunHeadless(Simulation simulation, int ticks, string traitsName, LeaderTraits traits)
        {
            Settlement? trackedCity = simulation.Settlements.FirstOrDefault();

            Console.WriteLine($"=== HEADLESS | Seed={simulation.Seed} | Ticks={ticks} | Traits={traitsName} " +
                              $"(G:{traits.Greed:F2} A:{traits.Ambition:F2} C:{traits.Caution:F2}) ===");
            PrintMapStats(simulation.World);

            if (trackedCity != null)
            {
                Console.WriteLine($"Старт столиці: ({trackedCity.CenterX}, {trackedCity.CenterY}), територія: {trackedCity.Territory.Territories.Count}");
            }

            Console.WriteLine();
            Console.WriteLine("Turn | Season | Pop (Ch/W/E) | Resources (W/F/S) | Cap  | Built (F/S/M/H) | Under (F/S/M/H) | Terr");
            Console.WriteLine("-----+--------+--------------+-------------------+------+-----------------+-----------------+-----");

            for (int t = 0; t < ticks; t++)
            {
                simulation.Step();

                if (simulation.Settlements.Count == 0)
                {
                    Console.WriteLine($"[Turn {simulation.CurrentTurn}] Усі поселення вимерли!");
                    break;
                }

                if (simulation.CurrentTurn % 100 == 0 || t == ticks - 1)
                {
                    PrintCitySnapshot(simulation, simulation.Settlements[0]);
                }
            }

            Console.WriteLine();
            Console.WriteLine("Останні 10 записів AgentLog:");
            if (trackedCity != null)
            {
                var recent = trackedCity.Log.GetRecent(10);
                if (recent.Count == 0)
                {
                    Console.WriteLine("  (порожньо)");
                }
                else
                {
                    foreach (var entry in recent)
                    {
                        Console.WriteLine($"  [{entry.Turn}] {entry.AgentName}: {entry.Action} — {entry.Reason}");
                    }
                }
            }
        }

        private static void PrintMapStats(World world)
        {
            int water = 0, grass = 0, treeBig = 0, mountain = 0, other = 0;
            for (int y = 0; y < GameConfig.MapHeight; y++)
            {
                for (int x = 0; x < GameConfig.MapWidth; x++)
                {
                    switch (world.Map[x, y].Type)
                    {
                        case TileType.Water: water++; break;
                        case TileType.Grass: grass++; break;
                        case TileType.TreeBig: treeBig++; break;
                        case TileType.Mountain: mountain++; break;
                        default: other++; break;
                    }
                }
            }

            Console.WriteLine($"Карта {GameConfig.MapWidth}x{GameConfig.MapHeight}: Water={water}, Grass={grass}, TreeBig={treeBig}, Mountain={mountain}, Other={other}");
        }

        private static void PrintCitySnapshot(Simulation simulation, Settlement city)
        {
            var d = city.Demographics;
            var e = city.Economy;
            var buildings = city.Planner.Buildings;

            int cap = e.GetStorageCap(ResourceType.Food, buildings);
            int w = e.GetResourceAmount(ResourceType.Wood);
            int f = e.GetResourceAmount(ResourceType.Food);
            int s = e.GetResourceAmount(ResourceType.Stone);

            string built = $"{CountType(buildings, BuildingType.Farm, true)}/" +
                           $"{CountType(buildings, BuildingType.Sawmill, true)}/" +
                           $"{CountType(buildings, BuildingType.Mine, true)}/" +
                           $"{CountType(buildings, BuildingType.Warehouse, true)}";

            string under = $"{CountType(buildings, BuildingType.Farm, false)}/" +
                           $"{CountType(buildings, BuildingType.Sawmill, false)}/" +
                           $"{CountType(buildings, BuildingType.Mine, false)}/" +
                           $"{CountType(buildings, BuildingType.Warehouse, false)}";

            Console.WriteLine(
                $"{simulation.CurrentTurn,4} | {simulation.World.CurrentSeason,-6} | " +
                $"{d.TotalPopulation,3} ({d.Children}/{d.Workers}/{d.Elderly})".PadRight(12) +
                $" | {w,4}/{f,4}/{s,4} | {cap,4} | {built,-15} | {under,-15} | {city.Territory.Territories.Count,4}"
            );
        }

        private static int CountType(List<BuildingInstance> buildings, BuildingType type, bool constructed)
        {
            int count = 0;
            foreach (var b in buildings)
            {
                if (b.Type == type && b.IsConstructed == constructed)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
