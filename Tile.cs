using System;

namespace DiploMna
{
    public enum TileType
    {
        Grass, Water, Mountain,

        // Листяні дерева (Опадають взимку)
        TreeBig, TreeMedium, Sapling,
        TreeBare, // НОВЕ: Голе дерево без листя

        // Хвойні дерева (Зелені цілий рік)
        PineBig, PineMedium, PineSapling,

        // Кущі та ферми
        BerryBush, BerryBushEmpty,
        FarmEmpty, FarmSeeded, FarmReady, FarmDead,

        // Катаклізми
        Fire, BurntGround,

        // Будівлі
        CityHall, Building, Outpost, Ruins
    }

    public enum ZoneType
    {
        Wilderness,
        Country,
        City
    }

    public struct Tile
    {
        public TileType Type { get; set; }
        public ZoneType Zone { get; set; }
        public int Age { get; set; }
        public int ResourceAmount { get; set; }

        public Tile(TileType type)
        {
            Type = type;
            Zone = ZoneType.Wilderness;
            Age = 0;
        }
    }
}