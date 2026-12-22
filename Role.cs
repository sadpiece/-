
namespace DiploMna
{
    public static class Roles
    {
        public static readonly IUnitRole Idle = new IdleRole();
        public static readonly IUnitRole Woodcutter = new WoodcutterRole();
        public static readonly IUnitRole Farmer = new FarmerRole();
        public static readonly IUnitRole Builder = new BuilderRole();
        public static readonly IUnitRole Settler = new SettlerRole();
    }
}
