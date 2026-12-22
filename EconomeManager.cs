using System;
using System.Collections.Generic;

namespace DiploMna
{
    public class EconomyManager
    {
        public Dictionary<char, int> Inventory { get; private set; }

        public EconomyManager(int startWood, int startFood = 0)
        {
            Inventory = new Dictionary<char, int>
            {
                { 'W', startWood },
                { 'F', startFood }
            };
        }

        public void AddResource(char resourceType, int amount)
        {
            if (Inventory.ContainsKey(resourceType))
            {
                Inventory[resourceType] += amount;
            }
        }

        public int GetResourceAmount(char resourceType)
        {
            return Inventory.ContainsKey(resourceType) ? Inventory[resourceType] : 0;
        }

        // Головний метод тепер просто керує потоками, а не містить усю логіку
        public void UpdateMacroEconomy(World world, int invisibleWorkers, int centerX, int centerY, int[,] reservations, List<(int x, int y)> outposts)
        {
            if (invisibleWorkers <= 0)
            {
                return;
            }

            int foodGatherers = invisibleWorkers / 2;
            int woodcutters = invisibleWorkers - foodGatherers;

            // 1. ФЕРМЕРИ (ЇЖА)
            MacroGatherFood(world, foodGatherers, centerX, centerY, reservations);

            // 2. ЛІСОРУБИ (ДЕРЕВО)
            MacroGatherWood(world, woodcutters, centerX, centerY, reservations, outposts);
        }

        // =========================================================
        // ПРИВАТНІ МЕТОДИ ЛОГІКИ
        // =========================================================

        private void MacroGatherFood(World world, int foodGatherers, int centerX, int centerY, int[,] reservations)
        {
            float foodMultiplier = 1.0f;
            if (world.CurrentSeason == Season.Autumn)
            {
                foodMultiplier = GameConfig.AutumnFoodMultiplier;
            }
            else if (world.CurrentSeason == Season.Winter)
            {
                foodMultiplier = GameConfig.WinterFoodMultiplier;
            }

            int farmAttempts = (int)((foodGatherers / GameConfig.MacroFoodAttemptDivisor) * foodMultiplier);
            int gatheredFood = 0;

            for (int i = 0; i < farmAttempts; i++)
            {
                int rx = centerX + world.Rand.Next(-GameConfig.MacroGatherRadius, GameConfig.MacroGatherRadius + 1);
                int ry = centerY + world.Rand.Next(-GameConfig.MacroGatherRadius, GameConfig.MacroGatherRadius + 1);

                if (world.IsValidPosition(rx, ry))
                {
                    if (reservations[rx, ry] == 0)
                    {
                        TileType symbol = world.Map[rx, ry].Type;

                        // ВИПРАВЛЕНО: Збираємо FarmReady замість FarmSeeded
                        if (symbol == TileType.FarmReady)
                        {
                            world.Map[rx, ry].Type = TileType.FarmEmpty;
                            world.Map[rx, ry].Age = 0;
                            gatheredFood += GameConfig.YieldFarm;
                        }
                        else if (symbol == TileType.BerryBush)
                        {
                            // ВИПРАВЛЕНО: Після ягід залишається трава, а не голе поле для ферми
                            world.Map[rx, ry].Type = TileType.Grass;
                            world.Map[rx, ry].Age = 0;
                            gatheredFood += GameConfig.YieldBerry;
                        }
                        else if (symbol == TileType.FarmEmpty)
                        {
                            if (world.CurrentSeason != Season.Winter)
                            {
                                world.Map[rx, ry].Type = TileType.FarmSeeded;
                                world.Map[rx, ry].Age = 0;
                            }
                        }
                    }
                }
            }

            // Базовий абстрактний дохід
            int baseFood = (int)((foodGatherers / GameConfig.MacroBaseFoodDivisor) * foodMultiplier);
            AddResource('F', gatheredFood + baseFood);
        }

        private void MacroGatherWood(World world, int woodcutters, int centerX, int centerY, int[,] reservations, List<(int x, int y)> outposts)
        {
            if (Inventory['W'] > GameConfig.WoodLimitStopChopping)
            {
                woodcutters = woodcutters / GameConfig.WoodcutterLimitDivisor;
            }

            float woodMultiplier = 1.0f;
            if (world.CurrentSeason == Season.Winter)
            {
                woodMultiplier = GameConfig.WinterWoodMultiplier;
            }

            int chopAttempts = (int)((woodcutters / GameConfig.MacroWoodAttemptDivisor) * woodMultiplier);
            int gatheredWood = 0;

            for (int i = 0; i < chopAttempts; i++)
            {
                int targetCenterX = centerX;
                int targetCenterY = centerY;

                if (outposts.Count > 0 && world.Rand.Next(100) < GameConfig.OutpostGatherChance)
                {
                    var randomOutpost = outposts[world.Rand.Next(outposts.Count)];
                    targetCenterX = randomOutpost.x;
                    targetCenterY = randomOutpost.y;
                }

                int rx = targetCenterX + world.Rand.Next(-GameConfig.MacroChopRadius, GameConfig.MacroChopRadius + 1);
                int ry = targetCenterY + world.Rand.Next(-GameConfig.MacroChopRadius, GameConfig.MacroChopRadius + 1);

                if (world.IsValidPosition(rx, ry))
                {
                    if (reservations[rx, ry] == 0)
                    {
                        TileType symbol = world.Map[rx, ry].Type;

                        if (symbol == TileType.TreeBig || symbol == TileType.TreeMedium || symbol == TileType.Sapling)
                        {
                            if (symbol == TileType.TreeBig)
                            {
                                world.Map[rx, ry].Type = TileType.Sapling;
                                world.Map[rx, ry].Age = 0;
                                gatheredWood += GameConfig.YieldTreeBig;
                            }
                            else if (symbol == TileType.TreeMedium)
                            {
                                // ВИПРАВЛЕНО: Після рубки залишається трава, а не FarmEmpty
                                world.Map[rx, ry].Type = TileType.Grass;
                                gatheredWood += GameConfig.YieldTreeMedium;
                            }
                            else if (symbol == TileType.Sapling)
                            {
                                // ВИПРАВЛЕНО
                                world.Map[rx, ry].Type = TileType.Grass;
                                gatheredWood += GameConfig.YieldSapling;
                            }
                        }
                    }
                }
            }

            AddResource('W', gatheredWood);
        }
    }
}