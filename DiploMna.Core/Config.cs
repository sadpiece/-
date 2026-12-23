using System;

namespace DiploMna
{
    public static class GameConfig
    {
        // ==========================================
        // 1. НАЛАШТУВАННЯ СВІТУ, РУШІЯ ТА UI
        // ==========================================
        public const int MapWidth = 80;
        public const int MapHeight = 25;
        public const int SeasonDuration = 50;
        public const int TickRateMs = 300;
        public const int UIOffset = 9; // Кількість рядків тексту перед самою картою (з AgentLog)

        // ==========================================
        // 2. БАЗОВІ НАЛАШТУВАННЯ МІСТА (TODO: баланс)
        // ==========================================
        public const int InitialWorkers = 20; // Стартове населення столиці
        public const int InitialWood = 250;   // Стартове дерево (TODO: баланс)
        public const int InitialFood = 400;   // Стартова їжа (TODO: баланс)
        public const int InitialStone = 60;   // Стартовий камінь (TODO: баланс)
        public const int BaseStorageCap = 800;
        public const int WarehouseStorageBonus = 600;
        public const int InitialCityRadius = 5;
        public const int MaxVisibleWorkers = 15;
        public const int DemographicsUpdateInterval = 20;
        public const int AgentLogCapacity = 50;
        public const int BuildingUpdateInterval = 10;
        public const int BaseBuildTicks = 25;
        public const int MaxActiveConstructions = 2;

        // Будівництво
        public const int OutpostBuildInterval = 100;
        public const int WallBuildInterval = 20;
        public const int WallStoneCost = 5;
        public const int WallStartCost = 50;

        // ==========================================
        // 3. ДЕМОГРАФІЯ ТА ГОЛОД (DemographicsManager)
        // ==========================================
        public const int AgingDivisor = 10;          // 1/10 старих помирає
        public const int WorkerAgingDivisor = 20;    // 1/20 робітників старіє
        public const int StarvationDeathDivisor = 20;// 1/20 населення вмирає від голоду за тік
        public const int BoomThresholdMultiplier = 2;// У скільки разів їжі має бути більше за населення для буму
        public const int BirthRateDivisor = 5;      // 1/5 робітників народжує дитину при бумі
        public const int BabyFoodCost = 5;           // Скільки їжі витрачається на народження 1 дитини

        // ==========================================
        // 4. ЕКОНОМІКА ТА ЗБІР (EconomyManager)
        // ==========================================
        public const int MacroGatherRadius = 15;
        public const int MacroChopRadius = 15;
        public const int WoodLimitStopChopping = 2000; // Ліміт, після якого звільняють лісорубів

        // Здобуток ресурсів (Yields)
        public const int YieldFarm = 45;
        public const int YieldBerry = 5;
        public const int YieldTreeBig = 45;
        public const int YieldTreeMedium = 5;
        public const int YieldSapling = 1;
        public const int YieldMountainStone = 2;

        // ==========================================
        // 5. ОЦІНКА ТЕРИТОРІЙ (TerritoryManager)
        // ==========================================
        public const int TerritoryScanRadius = 3;
        public const int ScoreTreeBig = 5;
        public const int ScoreTreeMedium = 2;
        public const int ScoreSapling = 3;
        public const int ScoreFriendlyNeighbor = 5;
        public const int CoreCityBonus = 100;
        public const int CoreCityPenaltyMultiplier = 5;
        public const int DistPenaltyMultiplier = 2;

        // ==========================================
        // 6. НАЛАШТУВАННЯ ЮНІТІВ (Unit)
        // ==========================================
        public const int UnitSearchRadius = 15;
        public const int BaseMaxCapacity = 10;
        public const int HarvestFoodPayload = 1000; // ПОРАДА: Зменшити до BaseMaxCapacity для реалізму
        public const int MaxPathingAttempts = 100;
        public const int MaxTileFailures = 3; // Скільки разів юніт має застрягти, щоб клітинка потрапила в чорний список

        // Час на роботу (Work Durations)
        public const int WorkTimeTreeBig = 15;
        public const int WorkTimeBuilding = 10;
        public const int WorkTimeFarmEmpty = 6;
        public const int WorkTimeFarmReady = 3;
        public const int WorkTimeBerryBush = 3;
        public const int WorkTimeCityHall = 2;
        public const int WorkTimeDefault = 5;

        // ==========================================
        // 7. ГЕНЕРАЦІЯ СВІТУ (World)
        // ==========================================
        public const float TerrainNoiseScale = 0.15f;
        public const float WaterThreshold = 0.35f;
        public const float GrassThreshold = 0.58f;
        public const float TreeThreshold = 0.73f;
        public const int BerryBushSpawnChance = 10; // 1 із 10 клітинок трави стане кущем

        // ==========================================
        // 8. ПОГОДА ТА КЛІМАТ
        // ==========================================
        public const float BaseTempSpringAutumn = 10f; // Середня температура навесні та восени
        public const float TempAmplitude = 20f;        // На скільки градусів літо тепліше (а зима холодніша)
        public const float WeatherNoiseScale = 0.05f;  // Плавність зміни погоди
        public const float MaxWeatherAnomaly = 5f;     // Максимальне випадкове відхилення температури
        public const float RainThreshold = 0.6f;       // Поріг вологості для дощу

        // ==========================================
        // 9. БУДІВНИЦТВО ТА КРЕСЛЕННЯ (CityPlanner)
        // ==========================================
        public const int MaxActiveBlueprints = 2;              // Скільки будівель місто може планувати одночасно
        public const int FarmFoodThresholdMultiplier = 1000;   // Будуємо ферму, якщо їжі менше ніж: Населення * ЦейМножник
        public const int FarmWoodCostPerCell = 5;              // Скільки дерева коштує 1 клітинка ферми
        public const int FarmWidth = 3;                        // Ширина ферми
        public const int FarmHeight = 3;                       // Висота ферми

        // ==========================================
        // 10. МАКРОЕКОНОМІКА (Множники та подільники)
        // ==========================================
        public const float AutumnFoodMultiplier = 2.0f;     // Восени збирають удвічі більше їжі
        public const float WinterFoodMultiplier = 0.1f;     // Взимку їжі майже немає
        public const float WinterWoodMultiplier = 1.5f;     // Взимку рубають більше дров (щоб грітися)
        public const float MacroFoodAttemptDivisor = 2.0f;  // Подільник спроб збору їжі (чим більше, тим менше спроб)
        public const float MacroBaseFoodDivisor = 15.0f;    // Подільник гарантованого доходу їжі
        public const float MacroWoodAttemptDivisor = 5.0f;  // Подільник спроб рубки лісу
        public const int WoodcutterLimitDivisor = 5;        // У скільки разів меншає лісорубів, коли склад забитий
        public const int OutpostGatherChance = 50;          // Шанс (у %), що невидимі робітники підуть збирати ресурси біля аванпосту

        // ==========================================
        // 11. РОЗШИРЕННЯ ТЕРИТОРІЙ (TerritoryManager)
        // ==========================================
        public const int TilesPerCitizen = 2;              // Скільки клітинок території може утримувати 1 житель
        public const int TerritoryRandomBonusMax = 3;      // Максимальний рандомний бонус
        public const int BorderExpansionInterval = 10;     // Як часто місто намагається розширити кордони

        // ==========================================
        // 12. ЕКОСИСТЕМА ТА ПРИРОДА (Ecosystem)
        // ==========================================
        public const int AgeSaplingToMedium = 50;      // Скільки тіків саджанець росте до середнього дерева
        public const int AgeMediumToBig = 100;         // Скільки тіків середнє дерево росте до великого
        public const int AgeFarmToReady = 30;          // Скільки тіків дозріває врожай на фермі
        public const int ForestExpansionChance = 500;  // Шанс розмноження великого дерева (1 із X)

        // ==========================================
        // 13. МАКРО-БУДІВЛІ (BuildingCatalog — TODO: баланс)
        // ==========================================
        public const int SawmillWidth = 2;
        public const int SawmillHeight = 2;
        public const int SawmillWoodCost = 20;
        public const int SawmillYieldPerTick = 10;

        public const int MineWidth = 2;
        public const int MineHeight = 2;
        public const int MineWoodCost = 25;
        public const int MineStoneCost = 10;
        public const int MineYieldPerTick = YieldMountainStone;

        public const int WarehouseWidth = 2;
        public const int WarehouseHeight = 2;
        public const int WarehouseWoodCost = 30;
        public const int WarehouseStoneCost = 15;

        public const int WallWidth = 1;
        public const int WallHeight = 1;

        public const int FortWidth = 2;
        public const int FortHeight = 2;
        public const int FortWoodCost = 20;
        public const int FortStoneCost = 30;

        // ==========================================
        // 14. UTILITY AI ПЛАНУВАННЯ (CityPlanner — TODO: баланс)
        // ==========================================
        public const float UtilityMinBuildScore = 0.25f;
        public const int UtilitySkipLogCooldownTicks = 50;
        public const float UtilityDiminishingFactor = 0.45f;
        public const float UtilityWarehouseDiminishingFactor = 0.65f;

        public const float UtilityTargetFoodRunwayIntervals = 24f;
        public const float UtilityWinterRunwayMultiplier = 1.5f;
        public const int UtilityWoodBufferMin = 300;
        public const int UtilityWoodTargetPerPop = 16;
        public const int UtilityStoneBufferMin = 180;
        public const int UtilityStoneTargetPerPop = 10;
        public const float WarehouseFillThreshold = 0.70f;

        // Вплив рис LeaderTraits на Utility-оцінку
        public const float FarmBaseWeight = 0.65f;
        public const float FarmCautionWeight = 0.95f;
        public const float SawmillBaseWeight = 0.60f;
        public const float SawmillAmbitionWeight = 0.75f;
        public const float SawmillGreedWeight = 0.25f;
        public const float MineBaseWeight = 0.50f;
        public const float MineGreedWeight = 0.85f;
        public const float MineAmbitionWeight = 0.45f;
        public const float WarehouseBaseWeight = 0.65f;
        public const float WarehouseCautionWeight = 0.90f;

        // ==========================================
        // 15. АПГРЕЙДИ ТА ЕКСПАНСІЯ ПІД ФЕРМУ (TODO: баланс)
        // ==========================================
        public const int MaxBuildingLevel = 3;
        public const float UpgradeYieldBonusPerLevel = 0.75f; // Lv.1=1.0x, Lv.2=1.75x, Lv.3=2.5x
        public const float UpgradeCostMultiplier = 1.5f;
        public const int UpgradeBuildTicks = 30;
        public const int FarmExpansionWoodCost = 40;
        public const int FarmExpansionCooldownTicks = 35;
        public const int MaxAnnexSearchDistance = 8;
    }
}