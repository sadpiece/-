using System;
using System.Collections.Generic;

namespace DiploMna
{
    public class WoodcutterRole : IUnitRole
    {
        public void Execute(Unit unit, World world, Settlement settlement)
        {
            Dictionary<TileType, int> woodTargets = new Dictionary<TileType, int> { { TileType.TreeBig, 1 } };
            Dictionary<TileType, int> baseTarget = new Dictionary<TileType, int> { { TileType.CityHall, 999 } };

            if (unit.Payload == 0) // Порожній — шукаємо дерево
            {
                bool targetFound = unit.FindTarget(world, settlement, woodTargets, (w, x, y, s) => { CutTree(unit, world, x, y); }, GameConfig.UnitSearchRadius);

                // Естетичні дужки
                if (!targetFound)
                {
                    unit.MoveRandom(world);
                }
            }
            else // Повний — несемо на базу
            {
                bool targetFound = unit.FindTarget(world, settlement, baseTarget, (w, x, y, s) => { DropResources(unit, s); }, 999);
                if (!targetFound)
                {
                    unit.MoveRandom(world);
                }
            }
        }

        private void CutTree(Unit unit, World world, int x, int y)
        {
            if (world.Map[x, y].Type == TileType.TreeBig)
            {
                // ЗАПОБІЖНИК: Якщо в дереві чомусь 0 ресурсів - просто знищуємо його!
                if (world.Map[x, y].ResourceAmount <= 0)
                {
                    world.Map[x, y].Type = TileType.Sapling;
                    world.Map[x, y].Age = 0;
                    world.Map[x, y].ResourceAmount = GameConfig.YieldSapling;
                    return; // ОБОВ'ЯЗКОВО ВИХОДИМО З МЕТОДУ
                }

                int capacityLeft = unit.MaxCapacity - unit.Payload;
                int available = world.Map[x, y].ResourceAmount;
                int toTake = Math.Min(capacityLeft, available);

                if (toTake > 0)
                {
                    unit.Payload += toTake;
                    unit.PayloadType = 'W';
                    world.Map[x, y].ResourceAmount -= toTake;
                }

                // Якщо зрубали повністю
                if (world.Map[x, y].ResourceAmount <= 0)
                {
                    world.Map[x, y].Type = TileType.Sapling;
                    world.Map[x, y].Age = 0;
                    world.Map[x, y].ResourceAmount = GameConfig.YieldSapling;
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
