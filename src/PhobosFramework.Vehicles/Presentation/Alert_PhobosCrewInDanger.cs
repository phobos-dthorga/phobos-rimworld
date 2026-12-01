using Phobos.Framework.Defs;
using Phobos.Framework.Interface;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The player's vehicles whose crew is in danger: burning, or a dead hull that can neither move nor fire (Framework 0.115.0, C2; owner,
/// 16 Nov 2026: the player's crews are never ordered out, the player is told). Rebuilt at most every few seconds; presentation only.
/// </summary>
public class Alert_PhobosCrewInDanger : Alert_PhobosNamed
{
    public Alert_PhobosCrewInDanger() : base("PhobosVehicleSystems_AlertCrewInDanger".Translate(), AlertPriority.High) { }

    protected override int RecheckTicks => 250;

    /// <summary>Unused: the lines go inside its description (<see cref="Explain"/>).</summary>
    protected override TaggedString Intro => "";

    /// <summary>The lines go inside its description, each as a dash.</summary>
    protected override TaggedString Explain(string joinedLines) => "PhobosVehicleSystems_AlertCrewInDangerDesc".Translate(joinedLines.Named("VEHICLES"));

    protected override void Collect()
    {
        if (!PhobosRulesDef.Current<PhobosKnockOutRulesDef>().crewsBailOut) return;
        foreach (Map map in Find.Maps)
        {
            foreach (Pawn pawn in map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
            {
                if (pawn is not VehiclePawn vehicle) continue;
                CompPhobosVehicleSystems? comp = vehicle.GetComp<CompPhobosVehicleSystems>();
                if (comp == null || !comp.Usable) continue;
                CrewDanger danger = CrewBailOut.Danger(comp);
                if (danger == CrewDanger.None) continue;
                Name(vehicle, "  - " + (danger == CrewDanger.Burning
                    ? "PhobosVehicleSystems_AlertCrewBurning".Translate(vehicle.LabelShortCap.Named("VEHICLE"))
                    : "PhobosVehicleSystems_AlertCrewKnockedOut".Translate(vehicle.LabelShortCap.Named("VEHICLE"))).Resolve());
                if (Seen.Wants("vehicles.crew-in-danger-alert", vehicle)) Seen.Note("vehicles.crew-in-danger-alert", vehicle, danger.ToString());
            }
        }
    }
}
