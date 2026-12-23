using System;
using System.Collections.Generic;

namespace DiploMna
{
    public struct Pixel
    {
        public char Symbol { get; set; }
        public ConsoleColor FgColor { get; set; }
        public ConsoleColor BgColor { get; set; }

        public bool IsEqual(Pixel other)
        {
            return Symbol == other.Symbol && FgColor == other.FgColor && BgColor == other.BgColor;
        }
    }

    public class Renderer
    {
        private Pixel[,] _currentFrame = null!;
        private Pixel[,] _previousFrame = null!;
        private bool _isInitialized = false;

        public void DrawFrame(World world, List<Settlement> settlements, int currentTurn)
        {
            Console.SetCursorPosition(0, 0);
            string rainLabel = world.IsRaining ? "Так" : "Ні";
            WritePaddedLine($"Світ живе. Тік: {currentTurn} | Сезон: {world.CurrentSeason} | Темп: {world.Temperature:F1}°C | Дощ: {rainLabel}");
            WritePaddedLine("----------------------------------------");

            // Виводимо статистику ТІЛЬКИ для першого міста
            if (settlements.Count > 0)
            {
                var s1 = settlements[0];
                WritePaddedLine($"City 1 Pop: {s1.Demographics.TotalPopulation} (Д:{s1.Demographics.Children} Р:{s1.Demographics.Workers} С:{s1.Demographics.Elderly})");
                WritePaddedLine(
                    $"City 1 W:{s1.Economy.GetResourceAmount(ResourceType.Wood)} | " +
                    $"F:{s1.Economy.GetResourceAmount(ResourceType.Food)} | " +
                    $"S:{s1.Economy.GetResourceAmount(ResourceType.Stone)} | " +
                    $"Будівлі: {s1.Planner.ConstructedCount} (буд.: {s1.Planner.ActiveConstructionCount})"
                );

                WritePaddedLine("AgentLog:");
                var recent = s1.Log.GetRecent(4);
                for (int i = 0; i < 4; i++)
                {
                    if (i < recent.Count)
                    {
                        var entry = recent[i];
                        WritePaddedLine($"  [{entry.Turn}] {entry.AgentName}: {entry.Action} — {entry.Reason}");
                    }
                    else
                    {
                        WritePaddedLine("");
                    }
                }
            }
            else
            {
                WritePaddedLine("Немає активних міст.");
                for (int i = 0; i < 6; i++)
                {
                    WritePaddedLine("");
                }
            }

            // Ініціалізація буферів при першому запуску
            if (!_isInitialized)
            {
                _currentFrame = new Pixel[GameConfig.MapWidth, GameConfig.MapHeight];
                _previousFrame = new Pixel[GameConfig.MapWidth, GameConfig.MapHeight];
                Console.CursorVisible = false;
                Console.Clear();
                _isInitialized = true;
            }

            // ==========================================
            // 1. МАЛЮЄМО КАРТУ (Базовий шар)
            // ==========================================
            for (int y = 0; y < GameConfig.MapHeight; y++)
            {
                for (int x = 0; x < GameConfig.MapWidth; x++)
                {
                    DrawTile(world.Map[x, y].Type, world.CurrentSeason, world.Map[x, y].Zone, x, y);
                }
            }

            // ==========================================
            // 2. ВИВОДИМО ТІЛЬКИ ЗМІНИ!
            // ==========================================
            for (int y = 0; y < GameConfig.MapHeight; y++)
            {
                for (int x = 0; x < GameConfig.MapWidth; x++)
                {
                    Pixel currentPixel = _currentFrame[x, y];
                    Pixel previousPixel = _previousFrame[x, y];

                    if (!currentPixel.IsEqual(previousPixel))
                    {
                        Console.SetCursorPosition(x, GameConfig.UIOffset + y);
                        Console.ForegroundColor = currentPixel.FgColor;
                        Console.BackgroundColor = currentPixel.BgColor;
                        Console.Write(currentPixel.Symbol);

                        _previousFrame[x, y] = currentPixel;
                    }
                }
            }
            Console.ResetColor();
        }

        private static void WritePaddedLine(string text)
        {
            int maxWidth = GameConfig.MapWidth;
            if (text.Length > maxWidth)
            {
                Console.WriteLine(text.Substring(0, maxWidth));
            }
            else
            {
                Console.WriteLine(text.PadRight(maxWidth));
            }
        }

        private void DrawTile(TileType type, Season currentSeason, ZoneType zone, int x, int y)
        {
            ConsoleColor bg = (zone == ZoneType.City || zone == ZoneType.Country) ? ConsoleColor.DarkBlue : ConsoleColor.Black;
            ConsoleColor fg = ConsoleColor.White;
            char symbol = ' ';

            switch (type)
            {
                case TileType.Water:
                    fg = ConsoleColor.Blue;
                    symbol = '~';
                    break;
                case TileType.Mountain:
                    fg = ConsoleColor.DarkGray;
                    symbol = '^';
                    break;
                case TileType.TreeBig:
                    fg = currentSeason == Season.Winter ? ConsoleColor.DarkGray : ConsoleColor.Green;
                    symbol = 'T';
                    break;
                case TileType.TreeMedium:
                    fg = currentSeason == Season.Winter ? ConsoleColor.DarkGray : ConsoleColor.DarkGreen;
                    symbol = 't';
                    break;
                case TileType.Sapling:
                    fg = ConsoleColor.Green;
                    symbol = ',';
                    break;
                case TileType.TreeBare:
                    fg = ConsoleColor.DarkGray;
                    symbol = 'Y';
                    break;
                case TileType.PineBig:
                    fg = ConsoleColor.DarkGreen;
                    symbol = 'P';
                    break;
                case TileType.PineMedium:
                    fg = ConsoleColor.DarkGreen;
                    symbol = 'p';
                    break;
                case TileType.PineSapling:
                    fg = ConsoleColor.DarkGreen;
                    symbol = ';';
                    break;
                case TileType.BerryBush:
                    fg = ConsoleColor.Magenta;
                    symbol = '%';
                    break;
                case TileType.BerryBushEmpty:
                    fg = ConsoleColor.DarkGray;
                    symbol = 'o';
                    break;
                case TileType.FarmEmpty:
                    fg = ConsoleColor.DarkMagenta;
                    symbol = '=';
                    break;
                case TileType.FarmSeeded:
                    fg = ConsoleColor.DarkGreen;
                    symbol = 's';
                    break;
                case TileType.FarmReady:
                    fg = ConsoleColor.DarkYellow;
                    symbol = '"';
                    break;
                case TileType.FarmDead:
                    fg = ConsoleColor.DarkGray;
                    symbol = 'x';
                    break;
                case TileType.Fire:
                    fg = ConsoleColor.Red;
                    symbol = '!';
                    break;
                case TileType.BurntGround:
                    fg = ConsoleColor.DarkGray;
                    symbol = ':';
                    break;
                case TileType.CityHall:
                    fg = ConsoleColor.Yellow;
                    symbol = '#';
                    break;
                case TileType.Building:
                    fg = ConsoleColor.Yellow;
                    symbol = '+';
                    break;
                case TileType.Sawmill:
                    fg = ConsoleColor.DarkYellow;
                    symbol = 'S';
                    break;
                case TileType.Mine:
                    fg = ConsoleColor.Gray;
                    symbol = 'M';
                    break;
                case TileType.Warehouse:
                    fg = ConsoleColor.Cyan;
                    symbol = 'H';
                    break;
                case TileType.Wall:
                    fg = ConsoleColor.White;
                    symbol = 'I';
                    break;
                case TileType.Fort:
                    fg = ConsoleColor.Red;
                    symbol = 'F';
                    break;
                case TileType.Outpost:
                    fg = ConsoleColor.Cyan;
                    symbol = 'O';
                    break;
                case TileType.Ruins:
                    fg = ConsoleColor.DarkGray;
                    symbol = 'n';
                    break;
                case TileType.Grass:
                    if (currentSeason == Season.Winter)
                    {
                        fg = ConsoleColor.White;
                        symbol = '*';
                    }
                    else
                    {
                        fg = ConsoleColor.DarkGreen;
                        symbol = '.';
                    }
                    break;
            }

            _currentFrame[x, y] = new Pixel { Symbol = symbol, FgColor = fg, BgColor = bg };
        }
    }
}
