using SpaceBattle.Core.Ships;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Localized user-facing strings for ships (names and roles).</summary>
    internal static class ShipText
    {
        public static string RoleName(ShipRole role)
        {
            switch (role)
            {
                case ShipRole.Swarm: return Loc.Tr("role.swarm");
                case ShipRole.Interceptor: return Loc.Tr("role.interceptor");
                case ShipRole.Bulwark: return Loc.Tr("role.bulwark");
                case ShipRole.Lance: return Loc.Tr("role.lance");
                case ShipRole.Escort: return Loc.Tr("role.escort");
                case ShipRole.Dreadnought: return Loc.Tr("role.dreadnought");
                default: return role.ToString();
            }
        }

        public static string ShipName(int id) => Loc.Tr("ship." + id + ".name");
    }
}
