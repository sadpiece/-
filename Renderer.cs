using System;
using System.Collections.Generic;

namespace DiploMna
{
    // Структури в C# прийнято робити з властивостями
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
        private Pixel[,] _currentFrame;
        private Pixel[,] _previousFrame;
        private bool _isInitialized = false;

        public void DrawFrame(World world, List<Settlement> settlements, int currentTurn)
        {
            Console.SetCursorPosition(0, 0);
            Console.WriteLine($"Світ живе. Тік: {currentTurn} | Сезон: {world.CurrentSeason} | Темп: {world.Temperature:F1}°C   ");
            Console.WriteLine("----------------------------------------");

            // Виводимо статистику ТІЛЬКИ для першого міста
            if (settlements.Count > 0)
            {
                var s1 = settlements[0];
                Console.WriteLine($"City 1 Pop: {s1.Demographics.TotalPopulation} (Д:{s1.Demographics.Children} Р:{s1.Demographics.Workers} С:{s1.Demographics.Elderly})   ");
                Console.WriteLine($"City 1 Wood: {s1.Economy.GetResourceAmount('W')} | Food: {s1.Economy.GetResourceAmount('F')}      ");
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
            // 2. МАЛЮЄМО ЮНІТІВ (Шар поверх карти)
            // ==========================================
            // "Алгоритм Художника": Юніт просто перезапише піксель землі в буфері
            foreach (var city in settlements)
            {
                foreach (Unit u in city.Workforce.Units)
                {
                    if (world.IsValidPosition(u.X, u.Y)) // Захист від виходу за межі екрану
                    {
                        DrawUnit(u, u.X, u.Y);
                    }
                }
            }

            // ==========================================
            // 3. ВИВОДИМО ТІЛЬКИ ЗМІНИ!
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
                case TileType.BerryBush:
                    fg = ConsoleColor.Magenta;
                    symbol = '%';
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
                case TileType.CityHall:
                    fg = ConsoleColor.Yellow;
                    symbol = '#';
                    break;
                case TileType.Building:
                    fg = ConsoleColor.Yellow;
                    symbol = '+';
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

            // ЗАПИСУЄМО В БУФЕР ЗАМІСТЬ КОНСОЛІ!
            _currentFrame[x, y] = new Pixel { Symbol = symbol, FgColor = fg, BgColor = bg };
        }

        private void DrawUnit(Unit u, int x, int y)
        {
            ConsoleColor fg = ConsoleColor.White;
            char symbol = 'i';

            // ВИПРАВЛЕНО: Додано _ (discard) для безпечного Pattern Matching у C#
            switch (u.CurrentRole)
            {
                case WoodcutterRole _:
                    fg = ConsoleColor.Cyan;
                    symbol = 'W';
                    break;
                case FarmerRole _:
                    fg = ConsoleColor.Yellow;
                    symbol = 'F';
                    break;
                case BuilderRole _:
                    fg = ConsoleColor.Red;
                    symbol = 'B';
                    break;
                case SettlerRole _:
                    fg = ConsoleColor.Magenta;
                    symbol = 'S';
                    break;
                case IdleRole _:
                default:
                    fg = ConsoleColor.White;
                    symbol = 'i';
                    break;
            }

            // Зберігаємо фон з карти (щоб юніт не стирав зону), але змінюємо символ і колір тексту
            ConsoleColor bg = _currentFrame[x, y].BgColor;
            _currentFrame[x, y] = new Pixel { Symbol = symbol, FgColor = fg, BgColor = bg };
        }
    }
}