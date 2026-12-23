
namespace DiploMna
{
    public static class Roles
    {
        public static readonly IUnitRole Idle = new IdleRole();
        public static readonly IUnitRole Settler = new SettlerRole();
    }
}
