using System;
using System.Collections.Generic;

namespace DiploMna
{
    public class CityPlanner
    {
        public Dictionary<(int x, int y), Dictionary<char, int>> Blueprints { get; private set; }

        public CityPlanner()
        {
            Blueprints = new Dictionary<(int x, int y), Dictionary<char, int>>();
        }

        public void PlanBuildings(World world, Settlement settlement)
        {
            if (Blueprints.Count >= GameConfig.MaxActiveBlueprints)
            {
                return;
            }

            int freeWood = settlement.Economy.GetResourceAmount('W');
            foreach (var bp in Blueprints.Values)
            {
                if (bp.ContainsKey('W'))
                {
                    freeWood -= bp['W'];
                }
            }

            // 1. Велика ферма
            int totalFarmCells = GameConfig.FarmWidth * GameConfig.FarmHeight;
            int totalFarmCost = GameConfig.FarmWoodCostPerCell * totalFarmCells;

            if (settlement.Economy.GetResourceAmount('F') < settlement.Demographics.TotalPopulation * GameConfig.FarmFoodThresholdMultiplier &&
                freeWood >= totalFarmCost)
            {
                var farmRecipe = new Dictionary<char, int> { { 'W', GameConfig.FarmWoodCostPerCell } };
                PlaceBlueprint(settlement, world, farmRecipe, GameConfig.FarmWidth, GameConfig.FarmHeight);
            }

            // 2. На майбутнє: Склад
            // 3. На майбутнє: Одиночна оборонна вежа
        }

        private (int x, int y) FindNearestValidTile(World world, Settlement settlement, int buildWidth, int buildHeight)
        {
            int bestX = -1;
            int bestY = -1;
            int minDistance = int.MaxValue;

            // Шукаємо в межах CityRadius 
            int minX = Math.Max(0, settlement.CenterX - settlement.Territory.CityRadius);
            int maxX = Math.Min(GameConfig.MapWidth - buildWidth, settlement.CenterX + settlement.Territory.CityRadius);
            int minY = Math.Max(0, settlement.CenterY - settlement.Territory.CityRadius);
            int maxY = Math.Min(GameConfig.MapHeight - buildHeight, settlement.CenterY + settlement.Territory.CityRadius);

            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    bool isSpaceValid = true;

                    // Скануємо ділянку майбутньої будівлі
                    for (int dx = 0; dx < buildWidth; dx++)
                    {
                        for (int dy = 0; dy < buildHeight; dy++)
                        {
                            int scanX = x + dx;
                            int scanY = y + dy;

                            // Перевіряємо, чи це зона МІСТА і чи вона вільна!
                            if (Blueprints.ContainsKey((scanX, scanY)) ||
                                world.Map[scanX, scanY].Type != TileType.Grass ||
                                world.Map[scanX, scanY].Zone != ZoneType.City)
                            {
                                isSpaceValid = false;
                                break;
                            }
                        }

                        if (!isSpaceValid)
                        {
                            break;
                        }
                    }

                    // Якщо ВСІ клітинки квадрата підійшли
                    if (isSpaceValid)
                    {
                        int distance = Math.Abs(x - settlement.CenterX) + Math.Abs(y - settlement.CenterY);
                        if (distance < minDistance)
                        {
                            minDistance = distance;
                            bestX = x;
                            bestY = y;
                        }
                    }
                }
            }

            return (bestX, bestY);
        }

        private bool PlaceBlueprint(Settlement settlement, World world, Dictionary<char, int> recipePerTile, int buildWidth, int buildHeight)
        {
            var (targetX, targetY) = FindNearestValidTile(world, settlement, buildWidth, buildHeight);

            if (targetX != -1 && targetY != -1)
            {
                for (int dx = 0; dx < buildWidth; dx++)
                {
                    for (int dy = 0; dy < buildHeight; dy++)
                    {
                        int currentX = targetX + dx;
                        int currentY = targetY + dy;

                        world.Map[currentX, currentY].Type = TileType.Building;
                        world.Map[currentX, currentY].Age = 0;

                        Blueprints.Add((currentX, currentY), new Dictionary<char, int>(recipePerTile));
                    }
                }
                return true;
            }

            return false;
        }
    }
}
