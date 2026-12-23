using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace DiploMna
{
    public class CityPlanner
    {
        private static readonly BuildingType[] CandidateTypes =
        {
            BuildingType.Farm,
            BuildingType.Sawmill,
            BuildingType.Mine,
            BuildingType.Warehouse
        };

        public List<BuildingInstance> Buildings { get; private set; }

        private int _nextBuildingId = 1;
        private int _lastFarmExpansionTurn = -GameConfig.FarmExpansionCooldownTicks;
        private readonly Dictionary<BuildingType, (string Reason, int Turn)> _lastSkipLog = new();

        public CityPlanner()
        {
            Buildings = new List<BuildingInstance>();
        }

        public int ActiveConstructionCount => Buildings.Count(b => !b.IsConstructed || b.IsUpgrading);
        public int ConstructedCount => Buildings.Count(b => b.IsConstructed);

        public void PlanBuildings(World world, Settlement settlement, int currentTurn)
        {
            if (ActiveConstructionCount >= GameConfig.MaxActiveConstructions)
            {
                return;
            }

            List<CityUtilityOption> options = EvaluateCandidates(world, settlement);
            if (options.Count == 0)
            {
                return;
            }

            string scoresSummary = FormatScoresSummary(options);

            foreach (var option in options)
            {
                if (option.Score < GameConfig.UtilityMinBuildScore)
                {
                    break;
                }

                if (!BuildingCatalog.Definitions.TryGetValue(option.Type, out var def))
                {
                    continue;
                }

                bool supportsUpgrade = option.Type == BuildingType.Farm
                    || option.Type == BuildingType.Sawmill
                    || option.Type == BuildingType.Mine;

                BuildingInstance? upgradeCandidate = supportsUpgrade ? FindBestUpgradeCandidate(option.Type) : null;
                var (targetX, targetY, hasValidFootprint) = FindBestPlacement(world, settlement, def);
                bool hasFreeSpot = targetX != -1 && targetY != -1;
                int existingCount = CountBuildings(option.Type);

                // Особливий шлях для Farm: якщо немає вільного 3x3 місця -> спершу апгрейд, потім експансія кордону
                if (option.Type == BuildingType.Farm && !hasFreeSpot)
                {
                    if (upgradeCandidate != null)
                    {
                        if (TryStartUpgrade(settlement, upgradeCandidate, currentTurn, scoresSummary, option.Breakdown, out string? failReason))
                        {
                            return;
                        }

                        if (!string.IsNullOrEmpty(failReason))
                        {
                            LogSkipWithCooldown(settlement, currentTurn, option.Type, failReason);
                        }
                        continue;
                    }

                    if (TryAnnexAndBuildFarm(world, settlement, def, currentTurn, scoresSummary, option.Breakdown, out string? annexFailReason))
                    {
                        return;
                    }

                    if (!string.IsNullOrEmpty(annexFailReason))
                    {
                        LogSkipWithCooldown(settlement, currentTurn, option.Type, annexFailReason);
                    }
                    continue;
                }

                // Якщо вже є достатньо будівель цього типу (або немає вільного місця) — пробуємо апгрейд
                bool preferUpgrade = upgradeCandidate != null && (!hasFreeSpot || existingCount >= 2);
                if (preferUpgrade && upgradeCandidate != null)
                {
                    if (TryStartUpgrade(settlement, upgradeCandidate, currentTurn, scoresSummary, option.Breakdown, out string? failReason))
                    {
                        return;
                    }

                    // Якщо немає ресурсів на апгрейд і немає вільного місця — логуємо і йдемо далі
                    if (!hasFreeSpot)
                    {
                        if (!string.IsNullOrEmpty(failReason))
                        {
                            LogSkipWithCooldown(settlement, currentTurn, option.Type, failReason);
                        }
                        continue;
                    }
                }

                if (!hasFreeSpot)
                {
                    string reason;
                    if (!hasValidFootprint)
                    {
                        reason = "немає вільного місця";
                    }
                    else
                    {
                        reason = def.RequiredAdjacentTile switch
                        {
                            TileType.Mountain => "немає потрібного тайлу поруч (гора)",
                            TileType.TreeBig => "немає потрібного тайлу поруч (ліс)",
                            _ => "немає вільного місця"
                        };
                    }
                    LogSkipWithCooldown(settlement, currentTurn, option.Type, reason);
                    continue;
                }

                if (!settlement.Economy.HasResources(def.Costs))
                {
                    string missing = DescribeMissingResources(settlement.Economy, def.Costs);
                    LogSkipWithCooldown(settlement, currentTurn, option.Type, $"бракує ресурсів ({missing})");
                    continue;
                }

                if (!settlement.Economy.TrySpend(def.Costs))
                {
                    continue;
                }

                StartConstruction(world, settlement, option.Type, def, targetX, targetY, currentTurn, scoresSummary, option.Breakdown);
                return;
            }
        }

        public List<CityUtilityOption> EvaluateCandidates(World world, Settlement settlement)
        {
            var options = new List<CityUtilityOption>(CandidateTypes.Length);
            int totalPop = Math.Max(1, settlement.Demographics.TotalPopulation);
            var traits = settlement.Traits;
            var economy = settlement.Economy;

            // 1. Farm
            {
                int count = CountBuildings(BuildingType.Farm);
                float runwayTicks = economy.CalculateFoodRunwayTicks(totalPop);
                float targetRunwayTicks = GameConfig.UtilityTargetFoodRunwayIntervals * GameConfig.DemographicsUpdateInterval;
                if (world.CurrentSeason == Season.Winter)
                {
                    targetRunwayTicks *= GameConfig.UtilityWinterRunwayMultiplier;
                }

                float deficit = targetRunwayTicks > 0f
                    ? Math.Clamp(1f - runwayTicks / targetRunwayTicks, 0f, 1.2f)
                    : 0f;
                float traitMult = GameConfig.FarmBaseWeight + traits.Caution * GameConfig.FarmCautionWeight;
                float diminishing = 1f / (1f + count * GameConfig.UtilityDiminishingFactor);
                float score = deficit * traitMult * diminishing;

                string seasonTag = world.CurrentSeason == Season.Winter ? ", зима" : "";
                string breakdown = string.Create(
                    CultureInfo.InvariantCulture,
                    $"запас їжі ~{(int)runwayTicks} тік.{seasonTag}, Caution={traits.Caution:F2}"
                );
                options.Add(new CityUtilityOption(BuildingType.Farm, score, breakdown));
            }

            // 2. Sawmill
            {
                int count = CountBuildings(BuildingType.Sawmill);
                int wood = economy.GetResourceAmount(ResourceType.Wood);
                float targetWood = Math.Max(GameConfig.UtilityWoodBufferMin, totalPop * GameConfig.UtilityWoodTargetPerPop);
                float deficit = Math.Clamp(1f - wood / targetWood, 0f, 1.2f);
                float traitMult = GameConfig.SawmillBaseWeight
                    + traits.Ambition * GameConfig.SawmillAmbitionWeight
                    + traits.Greed * GameConfig.SawmillGreedWeight;
                float diminishing = 1f / (1f + count * GameConfig.UtilityDiminishingFactor);
                float score = deficit * traitMult * diminishing;

                string breakdown = string.Create(
                    CultureInfo.InvariantCulture,
                    $"дерево {wood}/{(int)targetWood}, Ambition={traits.Ambition:F2}"
                );
                options.Add(new CityUtilityOption(BuildingType.Sawmill, score, breakdown));
            }

            // 3. Mine
            {
                int count = CountBuildings(BuildingType.Mine);
                int stone = economy.GetResourceAmount(ResourceType.Stone);
                float targetStone = Math.Max(GameConfig.UtilityStoneBufferMin, totalPop * GameConfig.UtilityStoneTargetPerPop);
                float deficit = Math.Clamp(1f - stone / targetStone, 0f, 1.2f);
                float traitMult = GameConfig.MineBaseWeight
                    + traits.Greed * GameConfig.MineGreedWeight
                    + traits.Ambition * GameConfig.MineAmbitionWeight;
                float diminishing = 1f / (1f + count * GameConfig.UtilityDiminishingFactor);
                float score = deficit * traitMult * diminishing;

                string breakdown = string.Create(
                    CultureInfo.InvariantCulture,
                    $"камінь {stone}/{(int)targetStone}, Greed={traits.Greed:F2}"
                );
                options.Add(new CityUtilityOption(BuildingType.Mine, score, breakdown));
            }

            // 4. Warehouse
            {
                int count = CountBuildings(BuildingType.Warehouse);
                float maxFill = 0f;
                ResourceType fullestRes = ResourceType.Food;
                foreach (ResourceType res in Enum.GetValues<ResourceType>())
                {
                    int cap = economy.GetStorageCap(res, Buildings);
                    float fill = cap > 0 ? (float)economy.GetResourceAmount(res) / cap : 0f;
                    if (fill > maxFill)
                    {
                        maxFill = fill;
                        fullestRes = res;
                    }
                }

                float need = 0f;
                if (maxFill >= GameConfig.WarehouseFillThreshold)
                {
                    float denom = Math.Max(0.01f, 1f - GameConfig.WarehouseFillThreshold);
                    need = 0.45f + Math.Clamp((maxFill - GameConfig.WarehouseFillThreshold) / denom, 0f, 1f) * 0.75f;
                }

                float traitMult = GameConfig.WarehouseBaseWeight + traits.Caution * GameConfig.WarehouseCautionWeight;
                float diminishing = 1f / (1f + count * GameConfig.UtilityWarehouseDiminishingFactor);
                float score = need * traitMult * diminishing;

                string breakdown = string.Create(
                    CultureInfo.InvariantCulture,
                    $"{fullestRes} заповн. {maxFill * 100f:F0}%, Caution={traits.Caution:F2}"
                );
                options.Add(new CityUtilityOption(BuildingType.Warehouse, score, breakdown));
            }

            options.Sort((a, b) => b.Score.CompareTo(a.Score));
            return options;
        }

        public void UpdateConstructions(World world, Settlement settlement, int currentTurn)
        {
            foreach (var building in Buildings)
            {
                if (!building.IsConstructed)
                {
                    building.BuildProgressTicks++;
                    if (building.BuildProgressTicks >= building.RequiredBuildTicks)
                    {
                        building.IsConstructed = true;
                        TileType completedTile = MapBuildingToTileType(building.Type);

                        for (int dx = 0; dx < building.Width; dx++)
                        {
                            for (int dy = 0; dy < building.Height; dy++)
                            {
                                int tx = building.X + dx;
                                int ty = building.Y + dy;
                                if (world.IsValidPosition(tx, ty))
                                {
                                    world.Map[tx, ty].Type = completedTile;
                                    world.Map[tx, ty].Age = 0;
                                }
                            }
                        }

                        settlement.Log.Add(new AgentLogEntry(
                            currentTurn,
                            "CityPlanner",
                            $"Збудовано {building.Type}",
                            $"Будівництво #{building.Id} завершено ({building.X},{building.Y})"
                        ));
                    }
                }
                else if (building.IsUpgrading)
                {
                    building.UpgradeProgressTicks++;
                    if (building.UpgradeProgressTicks >= building.RequiredUpgradeTicks)
                    {
                        building.Level++;
                        building.IsUpgrading = false;
                        building.UpgradeProgressTicks = 0;
                        building.RequiredUpgradeTicks = 0;

                        settlement.Log.Add(new AgentLogEntry(
                            currentTurn,
                            "CityPlanner",
                            "Апгрейд завершено",
                            $"{building.Type} #{building.Id} -> Lv.{building.Level} ({building.X},{building.Y})"
                        ));
                    }
                }
            }
        }

        private BuildingInstance? FindBestUpgradeCandidate(BuildingType type)
        {
            BuildingInstance? best = null;
            foreach (var b in Buildings)
            {
                if (b.Type != type || !b.IsConstructed || b.IsUpgrading || b.Level >= GameConfig.MaxBuildingLevel)
                {
                    continue;
                }

                if (best == null || b.Level < best.Level)
                {
                    best = b;
                }
            }
            return best;
        }

        private bool TryStartUpgrade(
            Settlement settlement,
            BuildingInstance building,
            int currentTurn,
            string scoresSummary,
            string breakdown,
            out string? failReason)
        {
            failReason = null;
            var cost = BuildingCatalog.GetUpgradeCost(building.Type, building.Level);

            if (!settlement.Economy.HasResources(cost))
            {
                string missing = DescribeMissingResources(settlement.Economy, cost);
                failReason = $"бракує ресурсів на апгрейд Lv.{building.Level + 1} ({missing})";
                return false;
            }

            if (!settlement.Economy.TrySpend(cost))
            {
                return false;
            }

            building.IsUpgrading = true;
            building.UpgradeProgressTicks = 0;
            building.RequiredUpgradeTicks = GameConfig.UpgradeBuildTicks;
            _lastSkipLog.Remove(building.Type);

            settlement.Log.Add(new AgentLogEntry(
                currentTurn,
                "CityPlanner",
                $"Апгрейд {building.Type}",
                $"Utility: {scoresSummary} -> #{building.Id} Lv.{building.Level}->{building.Level + 1} ({breakdown})"
            ));
            return true;
        }

        private bool TryAnnexAndBuildFarm(
            World world,
            Settlement settlement,
            BuildingDef farmDef,
            int currentTurn,
            string scoresSummary,
            string breakdown,
            out string? failReason)
        {
            failReason = null;

            if (currentTurn - _lastFarmExpansionTurn < GameConfig.FarmExpansionCooldownTicks)
            {
                return false;
            }

            var totalCost = new Dictionary<ResourceType, int>(farmDef.Costs);
            totalCost[ResourceType.Wood] = (totalCost.TryGetValue(ResourceType.Wood, out int woodCost) ? woodCost : 0)
                + GameConfig.FarmExpansionWoodCost;

            if (!settlement.Economy.HasResources(totalCost))
            {
                string missing = DescribeMissingResources(settlement.Economy, totalCost);
                failReason = $"немає 3x3 під Farm, бракує на експансію ({missing})";
                return false;
            }

            if (!settlement.Territory.TryExpandForFarm(
                world,
                farmDef.Width,
                farmDef.Height,
                GameConfig.MaxAnnexSearchDistance,
                out int annexX,
                out int annexY))
            {
                failReason = $"немає придатного 3x3 навіть у радіусі {GameConfig.MaxAnnexSearchDistance}";
                return false;
            }

            if (!settlement.Economy.TrySpend(totalCost))
            {
                return false;
            }

            _lastFarmExpansionTurn = currentTurn;
            settlement.Log.Add(new AgentLogEntry(
                currentTurn,
                "CityPlanner",
                "Експансія під Farm",
                $"Приєднано ділянку 3x3 ({annexX},{annexY}) за {GameConfig.FarmExpansionWoodCost} Wood"
            ));

            StartConstruction(world, settlement, BuildingType.Farm, farmDef, annexX, annexY, currentTurn, scoresSummary, breakdown);
            return true;
        }

        private int CountBuildings(BuildingType type)
        {
            int count = 0;
            foreach (var b in Buildings)
            {
                if (b.Type == type)
                {
                    count++;
                }
            }
            return count;
        }

        private void StartConstruction(
            World world,
            Settlement settlement,
            BuildingType type,
            BuildingDef def,
            int targetX,
            int targetY,
            int currentTurn,
            string scoresSummary,
            string breakdown)
        {
            for (int dx = 0; dx < def.Width; dx++)
            {
                for (int dy = 0; dy < def.Height; dy++)
                {
                    int tx = targetX + dx;
                    int ty = targetY + dy;
                    world.Map[tx, ty].Type = TileType.Building;
                    world.Map[tx, ty].Age = 0;
                }
            }

            var instance = new BuildingInstance(
                _nextBuildingId++,
                type,
                targetX,
                targetY,
                def.Width,
                def.Height,
                GameConfig.BaseBuildTicks
            );

            Buildings.Add(instance);
            _lastSkipLog.Remove(type);

            settlement.Log.Add(new AgentLogEntry(
                currentTurn,
                "CityPlanner",
                $"Старт {type}",
                $"Utility: {scoresSummary} -> {type} ({breakdown})"
            ));
        }

        private (int x, int y, bool hasValidFootprint) FindBestPlacement(World world, Settlement settlement, BuildingDef def)
        {
            int bestX = -1;
            int bestY = -1;
            int bestRank = int.MaxValue;
            int minDistance = int.MaxValue;
            bool hasValidFootprint = false;

            foreach (var (x, y) in settlement.Territory.Territories)
            {
                if (x + def.Width > GameConfig.MapWidth || y + def.Height > GameConfig.MapHeight)
                {
                    continue;
                }

                if (!IsFootprintValid(world, x, y, def.Width, def.Height))
                {
                    continue;
                }

                hasValidFootprint = true;

                if (def.RequiredAdjacentTile.HasValue &&
                    !HasRequiredAdjacentTile(world, x, y, def.Width, def.Height, def.RequiredAdjacentTile.Value))
                {
                    continue;
                }

                int zoneRank = (def.Type == BuildingType.Farm && world.Map[x, y].Zone != ZoneType.City) ? 1 : 0;
                int dist = Math.Abs(x - settlement.CenterX) + Math.Abs(y - settlement.CenterY);

                if (zoneRank < bestRank || (zoneRank == bestRank && dist < minDistance))
                {
                    bestRank = zoneRank;
                    minDistance = dist;
                    bestX = x;
                    bestY = y;
                }
            }

            return (bestX, bestY, hasValidFootprint);
        }

        private bool IsFootprintValid(World world, int startX, int startY, int width, int height)
        {
            for (int dx = 0; dx < width; dx++)
            {
                for (int dy = 0; dy < height; dy++)
                {
                    int sx = startX + dx;
                    int sy = startY + dy;

                    if (!world.IsValidPosition(sx, sy))
                    {
                        return false;
                    }

                    Tile tile = world.Map[sx, sy];
                    if (!TerritoryManager.IsNaturalBuildableTerrain(tile.Type) ||
                        (tile.Zone != ZoneType.City && tile.Zone != ZoneType.Country))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private bool HasRequiredAdjacentTile(World world, int startX, int startY, int width, int height, TileType required)
        {
            for (int y = startY - 1; y <= startY + height; y++)
            {
                for (int x = startX - 1; x <= startX + width; x++)
                {
                    if (x >= startX && x < startX + width && y >= startY && y < startY + height)
                    {
                        continue;
                    }

                    if (!world.IsValidPosition(x, y))
                    {
                        continue;
                    }

                    TileType neighbor = world.Map[x, y].Type;
                    if (required == TileType.TreeBig)
                    {
                        if (neighbor == TileType.TreeBig || neighbor == TileType.TreeMedium)
                        {
                            return true;
                        }
                    }
                    else if (neighbor == required)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void LogSkipWithCooldown(Settlement settlement, int currentTurn, BuildingType type, string reason)
        {
            if (_lastSkipLog.TryGetValue(type, out var prev))
            {
                if (prev.Reason == reason && currentTurn - prev.Turn < GameConfig.UtilitySkipLogCooldownTicks)
                {
                    return;
                }
            }

            _lastSkipLog[type] = (reason, currentTurn);
            settlement.Log.Add(new AgentLogEntry(
                currentTurn,
                "CityPlanner",
                $"Пропуск {type}",
                reason
            ));
        }

        private static string FormatScoresSummary(List<CityUtilityOption> options)
        {
            float f = 0f, w = 0f, m = 0f, h = 0f;
            foreach (var o in options)
            {
                switch (o.Type)
                {
                    case BuildingType.Farm: f = o.Score; break;
                    case BuildingType.Sawmill: w = o.Score; break;
                    case BuildingType.Mine: m = o.Score; break;
                    case BuildingType.Warehouse: h = o.Score; break;
                }
            }

            return string.Create(CultureInfo.InvariantCulture, $"F={f:F2} W={w:F2} M={m:F2} H={h:F2}");
        }

        private static string DescribeMissingResources(EconomyManager economy, Dictionary<ResourceType, int> costs)
        {
            var parts = new List<string>();
            foreach (var cost in costs)
            {
                int have = economy.GetResourceAmount(cost.Key);
                if (have < cost.Value)
                {
                    parts.Add($"{cost.Key} {have}/{cost.Value}");
                }
            }
            return string.Join(", ", parts);
        }

        private static TileType MapBuildingToTileType(BuildingType type)
        {
            return type switch
            {
                BuildingType.Farm => TileType.FarmEmpty,
                BuildingType.Sawmill => TileType.Sawmill,
                BuildingType.Mine => TileType.Mine,
                BuildingType.Warehouse => TileType.Warehouse,
                BuildingType.Wall => TileType.Wall,
                BuildingType.Fort => TileType.Fort,
                BuildingType.CityHall => TileType.CityHall,
                _ => TileType.Building
            };
        }
    }
}
