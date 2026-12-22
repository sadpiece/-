using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace DiploMna
{
    public class Settlement
    {
        public int CenterX { get; private set; }
        public int CenterY { get; private set; }

        // МЕНЕДЖЕРИ 
        public DemographicsManager Demographics { get; private set; }
        public EconomyManager Economy { get; private set; }
        public TerritoryManager Territory { get; private set; }
        public CityPlanner Planner { get; private set; }
        public WorkManager Workforce { get; private set; }

        // МАСИВИ ОПТИМІЗАЦІЇ
        public int[,] Reservations { get; private set; }
        public int[,] TileFailures { get; private set; }

        public Settlement(int startX, int startY, int startWorkers, int startWood, int startFood)
        {
            // ВИПРАВЛЕНО: Замінили 5 на GameConfig.InitialCityRadius
            Territory = new TerritoryManager(GameConfig.InitialCityRadius);
            Territory.Territories.Add((startX, startY));

            CenterX = startX;
            CenterY = startY;

            Reservations = new int[GameConfig.MapWidth, GameConfig.MapHeight];
            TileFailures = new int[GameConfig.MapWidth, GameConfig.MapHeight];

            Demographics = new DemographicsManager(startWorkers);
            Economy = new EconomyManager(startWood, startFood);
            Planner = new CityPlanner();

            // КРИТИЧНЕ ВИПРАВЛЕННЯ: Ініціалізуємо Менеджера Працівників!
            Workforce = new WorkManager(startWorkers, startX, startY);
        }

        public void AddReservation(int x, int y)
        {
            Reservations[x, y]++;
        }

        public void RemoveReservation(int x, int y)
        {
            // Естетичні дужки
            if (Reservations[x, y] > 0)
            {
                Reservations[x, y]--;
            }
        }

        public int GetReservationCount(int x, int y)
        {
            return Reservations[x, y];
        }

        public void ReportPathingFailure(int x, int y)
        {
            TileFailures[x, y]++;
        }

        public bool IsBlacklisted(int x, int y)
        {
            // ВИПРАВЛЕНО: Замінили магічне 3 на константу
            return TileFailures[x, y] >= GameConfig.MaxTileFailures;
        }

        public void Update(World world, int currentTurn)
        {
            if (Demographics.TotalPopulation <= 0) return;

            if (currentTurn % GameConfig.DemographicsUpdateInterval == 0)
            {
                Demographics.UpdateAgingAndBirths(world.Rand);
                Demographics.ConsumeFood(Economy);
            }

            if (Demographics.TotalPopulation <= 0)
            {
                Collapse(world);
                return;
            }

            // ==========================================
            // НОВЕ: АМНЕЗІЯ ДЛЯ ЧОРНОГО СПИСКУ
            // ==========================================
            if (currentTurn % 50 == 0)
            {
                // Очищаємо всі помилки шляху, щоб Ратуша ніколи не блокувалася назавжди!
                Array.Clear(TileFailures, 0, TileFailures.Length);
            }

            int invisibleWorkers = Math.Max(0, Demographics.Workers - GameConfig.MaxVisibleWorkers);

            Economy.UpdateMacroEconomy(world, invisibleWorkers, CenterX, CenterY, Reservations, Territory.Outposts);

            if (currentTurn % GameConfig.BorderExpansionInterval == 0)
            {
                Territory.ExpandBorders(world, CenterX, CenterY, Demographics.TotalPopulation);
            }

            Planner.PlanBuildings(world, this);
            Workforce.UpdateWorkforce(this, world);

            foreach (Unit unit in Workforce.Units)
            {
                unit.UpdateAction(world, this);
            }
        }

        // Викликається, коли населення падає до 0
        public void Collapse(World world)
        {
            var pos = Territory.Territories[0];
            world.Map[pos.x, pos.y].Type = TileType.Ruins;

            foreach (var tile in Territory.Territories)
            {
                world.Map[tile.x, tile.y].Zone = ZoneType.Wilderness;
            }
        }
    }
}





