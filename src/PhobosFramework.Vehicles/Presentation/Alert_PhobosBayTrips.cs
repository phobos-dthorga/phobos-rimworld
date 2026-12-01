using System.Collections.Generic;
using Phobos.Framework.Interface;
using RimWorld;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Names the player's vehicles that should go to a dyno bay and cannot, each with its reason (Framework 0.201.0;
/// docs/development/vehicle-bay-trips.md): no bay, a bay without power or room, nobody free to drive, a part nobody has made, a vehicle
/// that will not drive. Presentation only: it reads each vehicle's last answer (<see cref="CompPhobosBayTrip.Blocked"/>) and works
/// nothing out. Home maps only; it shows at most <see cref="MostLines"/> vehicles and counts the rest, and notes itself once per look.
/// </summary>
public class Alert_PhobosBayTrips : Alert_PhobosNamed
{
    public Alert_PhobosBayTrips() : base("PhobosBayTrip_Alert".Translate()) { }

    /// <summary>How many vehicles the alert names before it says how many more there are (authored).</summary>
    protected override int MostLines => 12;

    protected override TaggedString Intro => "PhobosBayTrip_AlertIntro".Translate();

    protected override string More(int count) => "PhobosBayTrip_AlertMore".Translate(count.Named("COUNT")).Resolve();

    protected override void Collect()
    {
        if (!BayTrips.On) return;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            IReadOnlyList<CompPhobosBayTrip> trips = BayTrips.Of(map);
            for (int i = 0; i < trips.Count; i++)
            {
                if (trips[i].Blocked is not { } why || trips[i].Vehicle.Faction != Faction.OfPlayer) continue;
                Name(trips[i].Vehicle, "PhobosBayTrip_AlertLine".Translate(trips[i].Vehicle.LabelShort.Named("VEHICLE"), why.Named("REASON")).Resolve());
            }
        }
        if (FirstNamed is { } first) Seen.Note("vehicles.bay-trip.alert", first);
    }
}
