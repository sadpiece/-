using System;
using System.Collections.Generic;

namespace DiploMna
{
    public class FarmerRole : IUnitRole
    {
        public void Execute(Unit unit, World world, Settlement settlement)
        {
     
            Dictionary<TileType, int> baseTarget = new Dictionary<TileType, int> { { TileType.CityHall, 999 } };

            if (unit.Payload > 0) // Якщо є їжа в руках - несемо на базу
            {
                bool targetFound = unit.FindTarget(world, settlement, baseTarget, (w, x, y, s) => { DropResources(unit, s); }, 999);

                if (!targetFound)
                {
                    unit.MoveRandom(world);
                }
            }
            else // Шукаємо роботу
            {
                // ВИПРАВЛЕНО: Фермер шукає FarmEmpty, щоб посіяти, а не FarmSeeded
                Dictionary<TileType, int> farmWork = new Dictionary<TileType, int> {
                    { TileType.FarmReady, 1 }, // Зібрати врожай
                    { TileType.FarmEmpty, 1 }, // Засіяти порожнє поле
                    { TileType.BerryBush, 1 }  // Зібрати дикий кущ
                };

                bool workFound = unit.FindTarget(world, settlement, farmWork, (w, x, y, s) =>
                {
                    TileType type = world.Map[x, y].Type;

                    // ВИПРАВЛЕНО: Додали BerryBush до збору врожаю
                    if (type == TileType.FarmReady || type == TileType.BerryBush)
                    {
                        Harvest(unit, world, x, y);
                    }
                    else if (type == TileType.FarmEmpty)
                    {
                        Sow(world, x, y);
                    }
                }, GameConfig.UnitSearchRadius);

                // Естетичні дужки!
                if (!workFound)
                {
                    unit.MoveRandom(world);
                }
            }
        }

        private void Harvest(Unit unit, World world, int x, int y)
        {
            if (world.Map[x, y].ResourceAmount <= 0)
            {
                if (world.Map[x, y].Type == TileType.FarmReady) world.Map[x, y].Type = TileType.FarmEmpty;
                else if (world.Map[x, y].Type == TileType.BerryBush) world.Map[x, y].Type = TileType.Grass;
                world.Map[x, y].Age = 0;
                return; 
            }

            unit.PayloadType = 'F';
            int capacityLeft = unit.MaxCapacity - unit.Payload;
            int available = world.Map[x, y].ResourceAmount;
            int toTake = Math.Min(capacityLeft, available);

            if (toTake > 0)
            {
                unit.Payload += toTake;
                world.Map[x, y].ResourceAmount -= toTake;
            }

            if (world.Map[x, y].ResourceAmount <= 0)
            {
                if (world.Map[x, y].Type == TileType.FarmReady) world.Map[x, y].Type = TileType.FarmEmpty;
                else if (world.Map[x, y].Type == TileType.BerryBush) world.Map[x, y].Type = TileType.Grass;
                world.Map[x, y].Age = 0;
            }
        }

        private void Sow(World world, int x, int y)
        {
            world.Map[x, y].Type = TileType.FarmSeeded;
            world.Map[x, y].Age = 0;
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
