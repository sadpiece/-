using System;

namespace DiploMna
{
    public class Ecosystem
    {
        // ВИПРАВЛЕНО: Винесли масиви напрямків на рівень класу (Оптимізація пам'яті)
        private readonly int[] _dx = { 0, 0, -1, 1, -1, 1, -1, 1 };
        private readonly int[] _dy = { -1, 1, 0, 0, -1, -1, 1, 1 };

        public void Update(World world)
        {
            // Працюємо ПРЯМО з оригінальною картою
            for (int x = 0; x < GameConfig.MapWidth; x++)
            {
                for (int y = 0; y < GameConfig.MapHeight; y++)
                {
                    UpdateTile(world, x, y);
                }
            }
        }

        private void UpdateTile(World world, int x, int y)
        {
            TileType type = world.Map[x, y].Type;

            // 1. ЛОГІКА РОСТУ (Дерева ростуть завжди, Ферми - тільки не взимку)
            if (type == TileType.Sapling || type == TileType.TreeMedium || type == TileType.FarmSeeded)
            {
                // Якщо це ферма і зараз зима - вона не росте (пропускаємо)
                if (type == TileType.FarmSeeded && world.CurrentSeason == Season.Winter)
                {
                    // Ферма мерзне і чекає весни
                }
                else
                {
                    world.Map[x, y].Age++; // Все інше старіє і росте
                }

                if (type == TileType.Sapling && world.Map[x, y].Age >= GameConfig.AgeSaplingToMedium)
                {
                    world.Map[x, y].Type = TileType.TreeMedium;
                    world.Map[x, y].Age = 0;
                    world.Map[x, y].ResourceAmount = GameConfig.YieldTreeMedium;
                }
                else if (type == TileType.TreeMedium && world.Map[x, y].Age >= GameConfig.AgeMediumToBig)
                {
                    world.Map[x, y].Type = TileType.TreeBig;
                    world.Map[x, y].Age = 0;
                    world.Map[x, y].ResourceAmount = GameConfig.YieldTreeBig;
                }
                else if (type == TileType.FarmSeeded && world.Map[x, y].Age >= GameConfig.AgeFarmToReady)
                {
                    world.Map[x, y].Type = TileType.FarmReady;
                    world.Map[x, y].Age = 0;
                    world.Map[x, y].ResourceAmount = GameConfig.YieldFarm;
                }
            }


            // 2. ЛОГІКА РОЗМНОЖЕННЯ (Експансія лісу — не взимку)
            if (world.CurrentSeason != Season.Winter &&
                type == TileType.TreeBig &&
                world.Rand.Next(GameConfig.ForestExpansionChance) == 0)
            {
                ExpandForest(world, x, y);
            }
        }

        private void ExpandForest(World world, int x, int y)
        {
            // Перевіряємо сусідні клітинки
            for (int i = 0; i < 8; i++)
            {
                int nx = x + _dx[i];
                int ny = y + _dy[i];

                if (world.IsValidPosition(nx, ny))
                {
                    // Дерева ростуть тільки на траві (Wilderness)
                    if (world.Map[nx, ny].Type == TileType.Grass && world.Map[nx, ny].Zone == ZoneType.Wilderness)
                    {
                        world.Map[nx, ny].Type = TileType.Sapling;
                        world.Map[nx, ny].Age = 0;
                        world.Map[nx, ny].ResourceAmount = GameConfig.YieldSapling;
                        break; // Саджаємо лише ОДИН саджанець за раз і виходимо
                    }
                }
            }
        }
    }
}