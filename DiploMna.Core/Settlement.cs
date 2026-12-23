using System;

namespace DiploMna
{
    public class Settlement
    {
        public int CenterX { get; private set; }
        public int CenterY { get; private set; }

        // ПРОФІЛЬ КЕРІВНИКА ТА ЖУРНАЛ РІШЕНЬ
        public LeaderTraits Traits { get; private set; }
        public AgentLogBuffer Log { get; private set; }

        // МЕНЕДЖЕРИ
        public DemographicsManager Demographics { get; private set; }
        public EconomyManager Economy { get; private set; }
        public TerritoryManager Territory { get; private set; }
        public CityPlanner Planner { get; private set; }

        public Settlement(
            int startX,
            int startY,
            int startWorkers,
            int startWood,
            int startFood,
            int startStone = GameConfig.InitialStone,
            LeaderTraits? traits = null)
        {
            Territory = new TerritoryManager(GameConfig.InitialCityRadius);
            Territory.Territories.Add((startX, startY));

            CenterX = startX;
            CenterY = startY;

            Traits = traits ?? new LeaderTraits(0.5f, 0.5f, 0.5f, 0.8f, 0.3f);
            Log = new AgentLogBuffer(GameConfig.AgentLogCapacity);

            Demographics = new DemographicsManager(startWorkers);
            Economy = new EconomyManager(startWood, startFood, startStone);
            Planner = new CityPlanner();
        }

        public void Update(World world, int currentTurn)
        {
            if (Demographics.TotalPopulation <= 0)
            {
                return;
            }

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

            if (currentTurn % GameConfig.BuildingUpdateInterval == 0)
            {
                Economy.ProduceFromBuildings(world, Planner.Buildings);
            }

            if (currentTurn % GameConfig.BorderExpansionInterval == 0)
            {
                Territory.ExpandBorders(world, CenterX, CenterY, Demographics.TotalPopulation);
            }

            Planner.UpdateConstructions(world, this, currentTurn);

            if (currentTurn % GameConfig.BuildingUpdateInterval == 0)
            {
                Planner.PlanBuildings(world, this, currentTurn);
            }
        }

        // Викликається, коли населення падає до 0
        public void Collapse(World world)
        {
            if (world.IsValidPosition(CenterX, CenterY))
            {
                world.Map[CenterX, CenterY].Type = TileType.Ruins;
            }

            foreach (var tile in Territory.Territories)
            {
                if (world.IsValidPosition(tile.x, tile.y))
                {
                    world.Map[tile.x, tile.y].Zone = ZoneType.Wilderness;
                }
            }
        }
    }
}
