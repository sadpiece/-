using System;
using System.Collections.Generic;

namespace DiploMna
{
    public class EconomyManager
    {
        public Dictionary<ResourceType, int> Inventory { get; private set; }

        public EconomyManager(int startWood, int startFood = 0, int startStone = GameConfig.InitialStone)
        {
            Inventory = new Dictionary<ResourceType, int>();
            foreach (ResourceType res in Enum.GetValues<ResourceType>())
            {
                Inventory[res] = 0;
            }

            Inventory[ResourceType.Wood] = Math.Max(0, startWood);
            Inventory[ResourceType.Food] = Math.Max(0, startFood);
            Inventory[ResourceType.Stone] = Math.Max(0, startStone);
        }

        public int GetStorageCap(ResourceType resourceType, List<BuildingInstance> buildings)
        {
            int warehouseCount = 0;
            foreach (var b in buildings)
            {
                if (b.IsConstructed && b.Type == BuildingType.Warehouse)
                {
                    warehouseCount++;
                }
            }

            return GameConfig.BaseStorageCap + warehouseCount * GameConfig.WarehouseStorageBonus;
        }

        public void AddResource(ResourceType resourceType, int amount, int maxCap = int.MaxValue)
        {
            int current = Inventory.TryGetValue(resourceType, out int existing) ? existing : 0;
            long updated = (long)current + amount;
            if (updated < 0)
            {
                updated = 0;
            }
            if (updated > maxCap)
            {
                updated = maxCap;
            }

            Inventory[resourceType] = (int)updated;
        }

        public int GetResourceAmount(ResourceType resourceType)
        {
            return Inventory.TryGetValue(resourceType, out int value) ? value : 0;
        }

        public bool HasResources(Dictionary<ResourceType, int> costs)
        {
            foreach (var cost in costs)
            {
                if (GetResourceAmount(cost.Key) < cost.Value)
                {
                    return false;
                }
            }
            return true;
        }

        public bool TrySpend(Dictionary<ResourceType, int> costs)
        {
            if (!HasResources(costs))
            {
                return false;
            }

            foreach (var cost in costs)
            {
                AddResource(cost.Key, -cost.Value);
            }
            return true;
        }

        public float CalculateFoodRunwayTicks(int totalPopulation)
        {
            int food = GetResourceAmount(ResourceType.Food);
            if (totalPopulation <= 0)
            {
                return float.MaxValue;
            }

            float intervals = (float)food / totalPopulation;
            return intervals * GameConfig.DemographicsUpdateInterval;
        }

        public void ProduceFromBuildings(World world, List<BuildingInstance> buildings)
        {
            foreach (var building in buildings)
            {
                if (!building.IsConstructed)
                {
                    continue;
                }

                if (!BuildingCatalog.Definitions.TryGetValue(building.Type, out var def))
                {
                    continue;
                }

                if (!def.ProducedResource.HasValue || def.BaseYieldPerTick <= 0)
                {
                    continue;
                }

                float multiplier = 1.0f;
                if (building.Type == BuildingType.Farm)
                {
                    if (world.CurrentSeason == Season.Winter)
                    {
                        multiplier = GameConfig.WinterFoodMultiplier;
                    }
                    else if (world.CurrentSeason == Season.Autumn)
                    {
                        multiplier = GameConfig.AutumnFoodMultiplier;
                    }
                }

                float levelMultiplier = 1f + (Math.Max(1, building.Level) - 1) * GameConfig.UpgradeYieldBonusPerLevel;
                int produced = (int)(def.BaseYieldPerTick * levelMultiplier * multiplier);
                if (produced > 0)
                {
                    int cap = GetStorageCap(def.ProducedResource.Value, buildings);
                    AddResource(def.ProducedResource.Value, produced, cap);
                }
            }
        }
    }
}
