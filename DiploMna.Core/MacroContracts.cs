using System;
using System.Collections.Generic;

namespace DiploMna
{
    public enum ResourceType
    {
        Wood,
        Food,
        Stone
    }

    public enum BuildingType
    {
        CityHall,
        Farm,
        Sawmill,
        Mine,
        Warehouse,
        Wall,
        Fort
    }

    public readonly record struct BuildingDef(
        BuildingType Type,
        int Width,
        int Height,
        Dictionary<ResourceType, int> Costs,
        ResourceType? ProducedResource,
        int BaseYieldPerTick,
        TileType? RequiredAdjacentTile
    );

    public static class BuildingCatalog
    {
        public static readonly IReadOnlyDictionary<BuildingType, BuildingDef> Definitions =
            new Dictionary<BuildingType, BuildingDef>
            {
                {
                    BuildingType.Farm,
                    new BuildingDef(
                        BuildingType.Farm,
                        GameConfig.FarmWidth,
                        GameConfig.FarmHeight,
                        new Dictionary<ResourceType, int>
                        {
                            { ResourceType.Wood, GameConfig.FarmWidth * GameConfig.FarmHeight * GameConfig.FarmWoodCostPerCell }
                        },
                        ResourceType.Food,
                        GameConfig.YieldFarm,
                        null
                    )
                },
                {
                    BuildingType.Sawmill,
                    new BuildingDef(
                        BuildingType.Sawmill,
                        GameConfig.SawmillWidth,
                        GameConfig.SawmillHeight,
                        new Dictionary<ResourceType, int>
                        {
                            { ResourceType.Wood, GameConfig.SawmillWoodCost }
                        },
                        ResourceType.Wood,
                        GameConfig.SawmillYieldPerTick,
                        TileType.TreeBig
                    )
                },
                {
                    BuildingType.Mine,
                    new BuildingDef(
                        BuildingType.Mine,
                        GameConfig.MineWidth,
                        GameConfig.MineHeight,
                        new Dictionary<ResourceType, int>
                        {
                            { ResourceType.Wood, GameConfig.MineWoodCost },
                            { ResourceType.Stone, GameConfig.MineStoneCost }
                        },
                        ResourceType.Stone,
                        GameConfig.MineYieldPerTick,
                        TileType.Mountain
                    )
                },
                {
                    BuildingType.Warehouse,
                    new BuildingDef(
                        BuildingType.Warehouse,
                        GameConfig.WarehouseWidth,
                        GameConfig.WarehouseHeight,
                        new Dictionary<ResourceType, int>
                        {
                            { ResourceType.Wood, GameConfig.WarehouseWoodCost },
                            { ResourceType.Stone, GameConfig.WarehouseStoneCost }
                        },
                        null,
                        0,
                        null
                    )
                },
                {
                    BuildingType.Wall,
                    new BuildingDef(
                        BuildingType.Wall,
                        GameConfig.WallWidth,
                        GameConfig.WallHeight,
                        new Dictionary<ResourceType, int>
                        {
                            { ResourceType.Stone, GameConfig.WallStoneCost }
                        },
                        null,
                        0,
                        null
                    )
                },
                {
                    BuildingType.Fort,
                    new BuildingDef(
                        BuildingType.Fort,
                        GameConfig.FortWidth,
                        GameConfig.FortHeight,
                        new Dictionary<ResourceType, int>
                        {
                            { ResourceType.Wood, GameConfig.FortWoodCost },
                            { ResourceType.Stone, GameConfig.FortStoneCost }
                        },
                        null,
                        0,
                        null
                    )
                }
            };

        public static Dictionary<ResourceType, int> GetUpgradeCost(BuildingType type, int currentLevel)
        {
            var result = new Dictionary<ResourceType, int>();
            if (!Definitions.TryGetValue(type, out var def))
            {
                return result;
            }

            float multiplier = GameConfig.UpgradeCostMultiplier * Math.Max(1, currentLevel);
            foreach (var cost in def.Costs)
            {
                result[cost.Key] = Math.Max(1, (int)Math.Round(cost.Value * multiplier));
            }
            return result;
        }
    }

    public readonly struct LeaderTraits
    {
        public float Greed { get; }
        public float Ambition { get; }
        public float Caution { get; }
        public float Loyalty { get; }
        public float Aggressiveness { get; }

        public LeaderTraits(float greed, float ambition, float caution, float loyalty, float aggressiveness)
        {
            Greed = Math.Clamp(greed, 0f, 1f);
            Ambition = Math.Clamp(ambition, 0f, 1f);
            Caution = Math.Clamp(caution, 0f, 1f);
            Loyalty = Math.Clamp(loyalty, 0f, 1f);
            Aggressiveness = Math.Clamp(aggressiveness, 0f, 1f);
        }
    }

    public readonly record struct AgentLogEntry(
        int Turn,
        string AgentName,
        string Action,
        string Reason
    );

    public readonly record struct CityUtilityOption(
        BuildingType Type,
        float Score,
        string Breakdown
    );

    public class BuildingInstance
    {
        public int Id { get; }
        public BuildingType Type { get; }
        public int X { get; }
        public int Y { get; }
        public int Width { get; }
        public int Height { get; }
        public bool IsConstructed { get; set; }
        public int BuildProgressTicks { get; set; }
        public int RequiredBuildTicks { get; }
        public int Level { get; set; } = 1;
        public bool IsUpgrading { get; set; }
        public int UpgradeProgressTicks { get; set; }
        public int RequiredUpgradeTicks { get; set; }

        public BuildingInstance(
            int id,
            BuildingType type,
            int x,
            int y,
            int width,
            int height,
            int requiredBuildTicks,
            bool isConstructed = false)
        {
            Id = id;
            Type = type;
            X = x;
            Y = y;
            Width = width;
            Height = height;
            RequiredBuildTicks = requiredBuildTicks;
            IsConstructed = isConstructed;
            BuildProgressTicks = isConstructed ? requiredBuildTicks : 0;
        }
    }

    public class AgentLogBuffer
    {
        private readonly AgentLogEntry[] _buffer;
        private int _writeIndex = 0;
        private int _count = 0;

        public int Capacity => _buffer.Length;
        public int Count => _count;

        public AgentLogBuffer(int capacity = GameConfig.AgentLogCapacity)
        {
            _buffer = new AgentLogEntry[Math.Max(1, capacity)];
        }

        public void Add(AgentLogEntry entry)
        {
            _buffer[_writeIndex] = entry;
            _writeIndex = (_writeIndex + 1) % _buffer.Length;
            if (_count < _buffer.Length)
            {
                _count++;
            }
        }

        public List<AgentLogEntry> GetRecent(int count)
        {
            int take = Math.Min(Math.Max(0, count), _count);
            var result = new List<AgentLogEntry>(take);

            int startIndex = (_writeIndex - take + _buffer.Length) % _buffer.Length;
            for (int i = 0; i < take; i++)
            {
                int idx = (startIndex + i) % _buffer.Length;
                result.Add(_buffer[idx]);
            }

            return result;
        }
    }
}
