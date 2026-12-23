using System;
using System;

namespace DiploMna
{
    public class SettlerRole : IUnitRole
    {
        public void Execute(Unit unit, World world, Settlement settlement)
        {
            if (unit.TargetX != -1 && unit.TargetY != -1)
            {
                // Якщо дійшли до цілі (відстань 0 або 1 по діагоналі/прямій)
                if (Math.Abs(unit.X - unit.TargetX) <= 1 && Math.Abs(unit.Y - unit.TargetY) <= 1)
                {
                    unit.OnSettle?.Invoke(unit.TargetX, unit.TargetY);

                    unit.SetRole(Roles.Idle);
                    unit.TargetX = -1;
                    unit.TargetY = -1;

                    return;
                }

                // Використовуємо загальний, розумний метод руху замість власного милиці!
                unit.MoveTowards(world, settlement, unit.TargetX, unit.TargetY);
            }
        }
    }
}

