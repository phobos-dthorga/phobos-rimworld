using Phobos.Framework.Interface;
using Phobos.Framework.Machines;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The loose-vehicles alert (Framework 0.993.0; docs/development/secured-aboard.md, SA8): while a ship may be jolted at any moment, it names the player's vehicles aboard
/// that nothing holds, before the first burn slides one into somebody. Presentation only: whether one is loose is its comp's answer.
/// </summary>
public class Alert_PhobosLooseAboard : Alert_PhobosNamed
{
    public Alert_PhobosLooseAboard() : base("PhobosDeckChains_Alert".Translate(), AlertPriority.High) { }

    protected override TaggedString Intro => "PhobosDeckChains_AlertIntro".Translate();

    protected override int RecheckTicks => 60;

    protected override void Collect()
    {
        if (!VehicleSystemsMod.Settings.looseVehiclesSlide) return;
        foreach (Map map in Find.Maps)
        {
            if (!ShipJolts.Expected(map)) continue;
            foreach (VehiclePawn vehicle in MapVehicles.Players(map))
            {
                if (vehicle.GetComp<CompPhobosDeckChains>() is not { Loose: true } chains) continue;
                Seen.Note("vehicles.deck.loose-alert", vehicle);
                Name(vehicle, (chains.Order == DeckChainOrder.Chain ? "PhobosDeckChains_AlertLineWaiting" : "PhobosDeckChains_AlertLine").Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve());
            }
        }
    }
}
