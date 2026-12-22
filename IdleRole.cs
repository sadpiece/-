using System;

namespace DiploMna
{
    public class IdleRole : IUnitRole
    {
        public void Execute(Unit unit, World world, Settlement settlement)
        {
            unit.MoveRandom(world);
        }
    }
}
