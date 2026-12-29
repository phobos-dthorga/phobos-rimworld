using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Machines;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The loose-vehicles alert (Framework 0.993.0; docs/development/secured-aboard.md, SA8): while a ship may be jolted at any moment, it names the player's vehicles aboard
/// that nothing holds, before the first burn slides one into somebody. A click has all of them chained down (<see cref="DeckChainAll"/>, Framework 0.1005.0); once
/// that is ordered, or with the right button, it goes to each in turn as the game's alerts do. Presentation only: whether one is loose is its comp's answer.
/// </summary>
public class Alert_PhobosLooseAboard : Alert_PhobosNamed
{
    public Alert_PhobosLooseAboard() : base("PhobosDeckChains_Alert".Translate(), AlertPriority.High) { }

    protected override TaggedString Intro => "PhobosDeckChains_AlertIntro".Translate();

    protected override int RecheckTicks => 60;

    protected override void OnClick()
    {
        if (Event.current.button != 1)
        {
            List<CompPhobosDeckChains> loose = Find.Maps.Where(ShipJolts.Expected).SelectMany(DeckChainAll.Loose).ToList();
            if (DeckChainAll.Give(loose)) return;
        }
        base.OnClick();
    }

    protected override void Collect()
    {
        if (!VehicleSystemsMod.Settings.looseVehiclesSlide) return;
        foreach (Map map in Find.Maps)
        {
            if (!ShipJolts.Expected(map)) continue;
            foreach (CompPhobosDeckChains chains in DeckChainAll.Loose(map))
            {
                VehiclePawn vehicle = chains.Vehicle;
                Seen.Note("vehicles.deck.loose-alert", vehicle);
                Name(vehicle, (chains.Order == DeckChainOrder.Chain ? "PhobosDeckChains_AlertLineWaiting" : "PhobosDeckChains_AlertLine").Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve());
            }
        }
    }
}
