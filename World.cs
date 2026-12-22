using System;

namespace DiploMna
{
    public enum Season
    {
        Spring,  // Весна
        Summer,  // Літо
        Autumn,  // Осінь (великий врожай)
        Winter   // Зима (немає врожаю)
    }

    public class World
    {
        public Season CurrentSeason { get; private set; } = Season.Spring;
        public float Temperature { get; private set; }
        public Ecosystem Nature { get; private set; }

        // Автоматична властивість (більше не потрібна окрема змінна map)
        public Tile[,] Map { get; private set; }
        public Random Rand { get; private set; }

        public World(Random random)
        {
            Rand = random;
            Map = new Tile[GameConfig.MapWidth, GameConfig.MapHeight];
            Nature = new Ecosystem();
        }

        public void Generate()
        {
            float offsetX = (float)Rand.NextDouble() * 9999f;
            float offsetY = (float)Rand.NextDouble() * 9999f;

            for (int y = 0; y < GameConfig.MapHeight; y++)
            {
                for (int x = 0; x < GameConfig.MapWidth; x++)
                {
                    float heightValue = Perlin.Noise((x + offsetX) * GameConfig.TerrainNoiseScale, (y + offsetY) * GameConfig.TerrainNoiseScale);

                    // ОНОВЛЕННЯ В Generate() (World.cs): 
                    Map[x, y].ResourceAmount = 0; // Базово 0 для води, гір тощо

                    if (heightValue < GameConfig.WaterThreshold)
                    {
                        Map[x, y].Type = TileType.Water;
                    }
                    else if (heightValue < GameConfig.GrassThreshold)
                    {
                        if (Rand.Next(GameConfig.BerryBushSpawnChance) == 0)
                        {
                            Map[x, y].Type = TileType.BerryBush;
                            Map[x, y].ResourceAmount = GameConfig.YieldBerry; // ДАЄМО ЯГОДИ!
                        }
                        else
                        {
                            Map[x, y].Type = TileType.Grass;
                        }
                    }
                    else if (heightValue < GameConfig.TreeThreshold)
                    {
                        Map[x, y].Type = TileType.TreeBig;
                        Map[x, y].ResourceAmount = GameConfig.YieldTreeBig; // ДАЄМО ДЕРЕВО!
                    }

                    Map[x, y].Age = 0;
                }
            }
        }

        public void Update(int currentTurn)
        {
            UpdateSeasons(currentTurn);
            Nature.Update(this);
        }

        // Додай цю властивість у клас World
        public bool IsRaining { get; private set; }

        // Онови метод UpdateSeasons(int currentTurn)
        public void UpdateSeasons(int currentTurn)
        {
            int yearLength = GameConfig.SeasonDuration * 4;
            float timeInYear = (currentTurn % yearLength) / (float)yearLength;

            float baseTemperature = GameConfig.BaseTempSpringAutumn + GameConfig.TempAmplitude * (float)Math.Sin(timeInYear * 2 * Math.PI);

            float noiseValue = Perlin.Noise(currentTurn * GameConfig.WeatherNoiseScale, 0f);
            float weatherAnomaly = (noiseValue * 2f - 1f) * GameConfig.MaxWeatherAnomaly;

            Temperature = baseTemperature + weatherAnomaly;

            // Визначення сезону
            if (timeInYear >= 0.125f && timeInYear < 0.375f) CurrentSeason = Season.Summer;
            else if (timeInYear >= 0.375f && timeInYear < 0.625f) CurrentSeason = Season.Autumn;
            else if (timeInYear >= 0.625f && timeInYear < 0.875f) CurrentSeason = Season.Winter;
            else CurrentSeason = Season.Spring;

            // ЛОГІКА ДОЩУ
            // Генеруємо окремий шум для вологості
            float moistureNoise = Perlin.Noise(0f, currentTurn * GameConfig.WeatherNoiseScale * 2f);

            // Влітку дощі йдуть рідше (штучно знижуємо вологість), восени/навесні - частіше
            if (CurrentSeason == Season.Summer) moistureNoise -= 0.2f;
            if (CurrentSeason == Season.Spring || CurrentSeason == Season.Autumn) moistureNoise += 0.2f;


        }

        public bool IsValidPosition(int x, int y)
        {
            return x >= 0 && x < GameConfig.MapWidth && y >= 0 && y < GameConfig.MapHeight;
        }
    }
}