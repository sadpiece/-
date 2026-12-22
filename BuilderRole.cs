using System;
using System.Collections.Generic;

namespace DiploMna
{
    public class BuilderRole : IUnitRole
    {
        public void Execute(Unit unit, World world, Settlement settlement)
        {
            Dictionary<TileType, int> baseTarget = new Dictionary<TileType, int> { { TileType.CityHall, 999 } }; // 999 тут - це просто великий ліміт для словника цілей, це нормально
            Dictionary<TileType, int> buildTargets = new Dictionary<TileType, int> { { TileType.Building, 3 } };

            if (unit.Payload == 0) // Якщо порожні - йдемо брати ресурси на склад
            {
                // Замінили 999 на int.MaxValue (шукаємо Ратушу по всій карті)
                // Замінили 5 на GameConfig.BaseMaxCapacity
                bool targetFound = unit.FindTarget(world, settlement, baseTarget, (w, x, y, s) => { TakeResources(unit, s, GameConfig.BaseMaxCapacity); }, int.MaxValue);
                if (!targetFound || unit.Payload == 0) unit.MoveRandom(world);
            }
            else // Якщо є ресурси - йдемо будувати
            {
                bool targetFound = unit.FindTarget(world, settlement, buildTargets, (w, x, y, s) => { Build(world, unit, x, y, s, '='); }, GameConfig.UnitSearchRadius);

                // Якщо креслень більше немає, але в руках ресурси - несемо назад на базу
                if (!targetFound)
                {
                    // Викликаємо ЛОКАЛЬНИЙ метод DropResources
                    unit.FindTarget(world, settlement, baseTarget, (w, x, y, s) => { DropResources(unit, s); }, int.MaxValue);
                }
            }
        }

        public void Build(World world, Unit unit, int x, int y, Settlement settlement, char buildingType)
        {
            if (!settlement.Planner.Blueprints.ContainsKey((x, y)))
            {
                return;
            }

            var recipe = settlement.Planner.Blueprints[(x, y)];

            if (recipe.ContainsKey(unit.PayloadType))
            {
                int amountToGive = Math.Min(unit.Payload, recipe[unit.PayloadType]);
                unit.Payload -= amountToGive;
                recipe[unit.PayloadType] -= amountToGive;

                if (recipe[unit.PayloadType] == 0)
                {
                    recipe.Remove(unit.PayloadType);

                    if (recipe.Count == 0)
                    {
                        settlement.Planner.Blueprints.Remove((x, y));


                        if (buildingType == '=')
                        {
                            world.Map[x, y].Type = TileType.FarmEmpty;
                        }
                        else
                        {
                            world.Map[x, y].Type = TileType.Building;
                        }

                        world.Map[x, y].Age = 0;
                    }
                }
            }
        }

        public void TakeResources(Unit unit, Settlement settlement, int maxAmount)
        {
            Dictionary<char, int> neededResources = new Dictionary<char, int>();

            foreach (var blueprint in settlement.Planner.Blueprints.Values)
            {
                foreach (var resource in blueprint)
                {
                    char resType = resource.Key;
                    int resAmount = resource.Value;

                    if (!neededResources.ContainsKey(resType))
                    {
                        neededResources[resType] = 0;
                    }
                    neededResources[resType] += resAmount;
                }
            }

            foreach (var req in neededResources)
            {
                char reqType = req.Key;
                int totalNeeded = req.Value;

                int availableOnBase = settlement.Economy.GetResourceAmount(reqType);

                if (availableOnBase > 0)
                {
                    int capacityLeft = maxAmount - unit.Payload;
                    int toTake = Math.Min(capacityLeft, totalNeeded);
                    toTake = Math.Min(toTake, availableOnBase);

                    if (toTake > 0)
                    {
                        settlement.Economy.AddResource(reqType, -toTake);

                        unit.Payload += toTake;
                        unit.PayloadType = reqType;

                        return;
                    }
                }
            }
        }

        private void DropResources(Unit unit, Settlement settlement)
        {
            if (unit.Payload > 0)
            {
                settlement.Economy.AddResource(unit.PayloadType, unit.Payload);
                unit.ClearPayload();
            }
        }
    }
}
