using SpaceBattle.Core.Ships;
using SpaceBattle.Data;
using SpaceBattle.Meta;

namespace SpaceBattle.Game.UI
{
    /// <summary>Localized user-facing strings for ships (names, descriptions and roles).</summary>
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

        // A ship without its own loc keys shows the text authored in its asset.
        public static string ShipName(ShipDefinition ship)
            => Loc.TryTr("ship." + ship.Id + ".name", out var name) ? name : ship.DisplayName;

        public static string ShipDescription(ShipDefinition ship)
            => Loc.TryTr("ship." + ship.Id + ".desc", out var description) ? description : ship.Description;
    }
}
