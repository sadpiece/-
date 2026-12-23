using System;

namespace DiploMna
{
    public interface IUnitRole
    {
        void Execute(Unit unit, World world, Settlement settlement);
    }
}
