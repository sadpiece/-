using System;

namespace DiploMna
{
    public class DemographicsManager
    {
        public int Children { get; private set; }
        public int Workers { get; private set; }
        public int Elderly { get; private set; }

        public int TotalPopulation => Children + Workers + Elderly;

        public DemographicsManager(int startWorkers)
        {
            Children = 0;
            Workers = startWorkers;
            Elderly = 0;
        }

        public void UpdateAgingAndBirths(Random rand)
        {
            // ВИПРАВЛЕНО: Жодних примусових смертей! Використовуємо ймовірність для малих поселень
            int deadElderly = Elderly / GameConfig.AgingDivisor;
            if (Elderly > 0 && deadElderly == 0 && rand.Next(GameConfig.AgingDivisor) == 0) deadElderly = 1;
            Elderly -= deadElderly;

            int agingWorkers = Workers / GameConfig.WorkerAgingDivisor;
            if (Workers > 0 && agingWorkers == 0 && rand.Next(GameConfig.WorkerAgingDivisor) == 0) agingWorkers = 1;
            Workers -= agingWorkers;
            Elderly += agingWorkers;

            if (Children > 0)
            {
                int growingChildren = Math.Max(1, Children / 3);
                Workers += growingChildren;
                Children -= growingChildren;
            }
        }

        public void ConsumeFood(EconomyManager economy)
        {
            int totalPop = TotalPopulation;
            if (totalPop <= 0) return;

            int currentFood = economy.GetResourceAmount(ResourceType.Food);

            if (currentFood < totalPop)
            {
                economy.AddResource(ResourceType.Food, -currentFood);

                int deadPeople = Math.Max(1, totalPop / GameConfig.StarvationDeathDivisor);

                int deadElderly = Math.Min(deadPeople, Elderly);
                Elderly -= deadElderly;
                deadPeople -= deadElderly;

                int deadChildren = Math.Min(deadPeople, Children);
                Children -= deadChildren;
                deadPeople -= deadChildren;

                Workers -= Math.Min(deadPeople, Workers);
            }
            else
            {
                economy.AddResource(ResourceType.Food, -totalPop);

                // ДЕМОГРАФІЧНИЙ БУМ
                if (currentFood >= totalPop * GameConfig.BoomThresholdMultiplier)
                {
                    // ВИПРАВЛЕННЯ: Народження можливе ТІЛЬКИ якщо є хоча б 1 робітник і вистачає їжі!
                    if (Workers > 0)
                    {
                        int remainingFood = currentFood - totalPop;
                        int desiredBabies = 1 + (Workers / GameConfig.BirthRateDivisor);
                        int maxAffordableBabies = GameConfig.BabyFoodCost > 0
                            ? remainingFood / GameConfig.BabyFoodCost
                            : desiredBabies;
                        int newBabies = Math.Min(desiredBabies, Math.Max(0, maxAffordableBabies));

                        if (newBabies > 0)
                        {
                            Children += newBabies;
                            economy.AddResource(ResourceType.Food, -(newBabies * GameConfig.BabyFoodCost));
                        }
                    }
                }
            }
        }
    }
}