using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Vehicles.Rules;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>What the Health tab says of a fuel tank when pointed at (Framework 0.977.0; docs/development/aircraft-protection.md, GP12 to
/// GP15): what bursts it today, what stops that, and what its liner has closed. It reads <see cref="VehicleFuelTanks"/> and decides
/// nothing.</summary>
static class FuelTankText
{
    /// <summary>The lines, or null for a part that is no fuel tank of a vehicle with systems.</summary>
    /// <param name="figures">Whether the player's display mode shows figures.</param>
    public static string? Lines(VehicleComponent part, bool figures)
    {
        if (CompPhobosVehicleSystems.Of(part.vehicle) is not { } comp || !comp.PartPlays(part, VehicleFuelTanks.TankRole)) return null;
        VehicleFuelTanks tanks = comp.FuelTanks;
        var lines = new List<string>();
        bool ours = part.props.reactors?.Any(r => r is Reactor_PhobosTankBurst) == true;
        bool bursts = ours || part.props.reactors?.Any(r => r is Reactor_Explosive) == true;
        if (bursts)
        {
            TankGuard guard = tanks.Guard;
            if (guard == TankGuard.Foam) lines.Add("PhobosFuelTank_TipFoam".Translate());
            else if (guard == TankGuard.Inerting) lines.Add("PhobosFuelTank_TipInerting".Translate());
            else
            {
                if (comp.Fittings.Carries(VehicleFuelTanks.InertingGrant)) lines.Add("PhobosFuelTank_TipInertingStopped".Translate());
                if (!ours) lines.Add("PhobosVehicleSystems_HealthReactorExplosive".Translate());
                else if (figures && tanks.BurstNow is { } now)
                    lines.Add("PhobosFuelTank_TipBurstNow".Translate(now.needed.ToString("0").Named("HEALTH"), now.fullness.ToStringPercent().Named("FULL"),
                        now.outdoors.ToStringTemperature("F0").Named("TEMPERATURE")).Resolve());
                else lines.Add("PhobosFuelTank_TipBurst".Translate());
            }
            if (Seen.Wants("vehicles.tank-tip", part.vehicle, guard.ToString())) Seen.Note("vehicles.tank-tip", part.vehicle, part.props.key, guard.ToString());
        }
        if (tanks.Lined(part))
        {
            float closed = tanks.SealedOn(part);
            lines.Add(closed <= 0f ? "PhobosFuelTank_TipLined".Translate().Resolve()
                : figures ? "PhobosFuelTank_TipSealedFigure".Translate(closed.ToString("0").Named("HEALTH")).Resolve()
                : "PhobosFuelTank_TipSealed".Translate().Resolve());
        }
        return lines.Count > 0 ? string.Join("\n", lines) : null;
    }
}
