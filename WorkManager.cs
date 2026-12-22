using System;
using System.Collections.Generic;
using System.Linq;

namespace DiploMna
{
    public class WorkManager
    {
        public List<Unit> Units { get; private set; }

        public WorkManager(int initialWorkers, int startX, int startY)
        {
            Units = new List<Unit>();
            int initialVisible = Math.Min(initialWorkers, GameConfig.MaxVisibleWorkers);
            for (int i = 0; i < initialVisible; i++)
            {
                Units.Add(new Unit(startX, startY));
            }
        }

        public void UpdateWorkforce(Settlement settlement, World world)
        {
            SyncUnits(settlement);
            ManageRoles(settlement);
        }

        private void SyncUnits(Settlement settlement)
        {
            int allowedVisualUnits = Math.Min(settlement.Demographics.Workers, GameConfig.MaxVisibleWorkers);

            int normalUnitsCount = 0;
            foreach (var u in Units) if (u.CurrentRole != Roles.Settler) normalUnitsCount++;

            while (normalUnitsCount < allowedVisualUnits)
            {
                var newUnit = new Unit(settlement.CenterX, settlement.CenterY);
                newUnit.SetRole(Roles.Idle);
                Units.Add(newUnit);
                normalUnitsCount++;
            }

            while (normalUnitsCount > allowedVisualUnits)
            {
                Unit dyingUnit = null;
                for (int i = Units.Count - 1; i >= 0; i--)
                {
                    if (Units[i].CurrentRole != Roles.Settler)
                    {
                        dyingUnit = Units[i];
                        break;
                    }
                }

                if (dyingUnit != null)
                {
                    dyingUnit.ClearTarget(settlement);
                    Units.Remove(dyingUnit);
                    normalUnitsCount--;
                }
                else break;
            }
        }

        private void ManageRoles(Settlement settlement)
        {
            var demands = GetJobDemands(settlement);

            Dictionary<IUnitRole, int> currentRoles = new Dictionary<IUnitRole, int>
            {
                { Roles.Farmer, 0 },
                { Roles.Builder, 0 },
                { Roles.Woodcutter, 0 },
                { Roles.Idle, 0 },
                { Roles.Settler, 0 }
            };

            foreach (Unit u in Units)
            {
                if (u.CurrentRole == Roles.Settler) continue;
                currentRoles[u.CurrentRole]++;
            }

            foreach (var unit in Units)
            {
                if (unit.CurrentRole != Roles.Idle && unit.CurrentRole != Roles.Settler && unit.Payload == 0)
                {
                    if (currentRoles[unit.CurrentRole] > demands[unit.CurrentRole])
                    {
                        currentRoles[unit.CurrentRole]--;
                        unit.ClearTarget(settlement);
                        unit.SetRole(Roles.Idle);
                        currentRoles[Roles.Idle]++;
                    }
                }
            }

            foreach (var unit in Units)
            {
                if (unit.CurrentRole == Roles.Idle)
                {
                    foreach (var role in demands.Keys)
                    {
                        if (currentRoles[role] < demands[role])
                        {
                            unit.SetRole(role);
                            currentRoles[role]++;
                            currentRoles[Roles.Idle]--;
                            break;
                        }
                    }
                }
            }
        }

        private Dictionary<IUnitRole, int> GetJobDemands(Settlement settlement)
        {
            // ВИПРАВЛЕНО: Порядок має значення! Фермери найважливіші, тому вони перші.
            var demands = new Dictionary<IUnitRole, int>
            {
                { Roles.Farmer, 0 },
                { Roles.Builder, 0 },
                { Roles.Woodcutter, 0 },
                { Roles.Idle, 0 },
                { Roles.Settler, 0 }
            };

            if (settlement.Planner.Blueprints.Count > 0)
            {
                // ВИПРАВЛЕНО: Гарантуємо хоча б 1 будівельника, якщо є креслення
                demands[Roles.Builder] = Math.Max(1, settlement.Planner.Blueprints.Count + 1);
            }

            if (settlement.Economy.GetResourceAmount('F') < settlement.Demographics.TotalPopulation * 10)
            {
                // ВИПРАВЛЕНО: Math.Max(1, ...) гарантує, що фермерів ніколи не буде 0!
                demands[Roles.Farmer] = Math.Max(1, settlement.Demographics.TotalPopulation / 2);
            }
            else
            {
                demands[Roles.Farmer] = Math.Max(1, settlement.Demographics.TotalPopulation / 5);
            }

            int totalWoodNeeded = settlement.Planner.Blueprints.Values.Sum(b => b.ContainsKey('W') ? b['W'] : 0);
            if (settlement.Economy.GetResourceAmount('W') < totalWoodNeeded + 20)
            {
                demands[Roles.Woodcutter] = Math.Max(1, settlement.Demographics.TotalPopulation / 2);
            }
            else
            {
                demands[Roles.Woodcutter] = Math.Max(1, settlement.Demographics.TotalPopulation / 5);
            }

            return demands;
        }
    }
}