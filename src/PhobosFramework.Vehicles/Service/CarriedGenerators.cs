using System.Collections.Generic;
using Phobos.Framework.Health;
using Phobos.Framework.Power;
using Phobos.Framework.Rules;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The radioisotope generators a vehicle carries (Framework 0.707.0; docs/development/rtg-carried.md, RC1): packed in its cargo, in its cradle
/// or loose. What they give now is one <see cref="CarriedSupply"/> (<see cref="CarriedRadioisotopeRule.Split"/>), read by the inputs that charge
/// its batteries and warm its engine, batteries, cab and cargo, so a carried generator reaches the vehicle through its one systems model.
/// <para>Cost: the cargo is read again only when cargo comes or goes (Vehicle Framework's own events) or a fitting changes; the supply is worked
/// out once a tick at most, a few sums for each generator carried, and at each blow it takes after a cargo change. A vehicle carrying none keeps an empty list and the supply
/// <see cref="CarriedSupply.None"/>. Derived, never saved: a packed generator keeps its own build tick and whether it cracked.</para>
/// </summary>
public sealed class CarriedGenerators
{
    readonly CompPhobosVehicleSystems comp;
    /// <summary>The generators found in the cargo at the last read. Worked out again on a cargo change, never saved.</summary>
    readonly List<CompPhobosRadioisotope> found = new();
    /// <summary>Their figures for the rule, kept to save an allocation a tick. A cache, never saved.</summary>
    readonly List<CarriedGenerator> figures = new();
    bool stale = true;
    int suppliedTick = -1;
    CarriedSupply supply = CarriedSupply.None;

    public CarriedGenerators(CompPhobosVehicleSystems comp) => this.comp = comp;

    /// <summary>Cargo came or went, or a fitting changed: the cargo is read again at the next ask.</summary>
    public void MarkStale() => stale = true;

    /// <summary>
    /// A blow has struck the vehicle (fault-read of 16 Dec 2026, G9): a cargo changed since the last read is read now, while the vehicle still holds it,
    /// so a generator loaded just before a wreck still has its chance to crack. Vehicle Framework drops the cargo before the wreck, and read lazily the
    /// list was the one from before the load. Nothing is read while the list is fresh.
    /// </summary>
    public void BeforeWreck()
    {
        if (stale) Read();
    }

    /// <summary>The generators carried now (packed in the cargo), for the inspect line and the wreck.</summary>
    public IReadOnlyList<CompPhobosRadioisotope> Found
    {
        get
        {
            if (stale) Read();
            return found;
        }
    }

    /// <summary>What the carried generators give now, split between the cradles and the cargo.</summary>
    public CarriedSupply Supply
    {
        get
        {
            if (stale) Read();
            if (found.Count == 0) return CarriedSupply.None;
            int now = Phobos.Framework.GameNow.Ticks();
            if (now == suppliedTick) return supply;
            suppliedTick = now;
            figures.Clear();
            for (int i = 0; i < found.Count; i++)
            {
                CompPhobosRadioisotope generator = found[i];
                // One that has left the cargo since the last read (taken out between events) gives nothing.
                if (generator.parent.Destroyed) continue;
                figures.Add(new CarriedGenerator(generator.WattsNow, generator.HeatNow, generator.FitsCradle));
            }
            supply = CarriedRadioisotopeRule.Split(figures, comp.Fittings.RadioisotopeCradles);
            return supply;
        }
    }

    /// <summary>
    /// The small dose loose generators give the people aboard over <paramref name="hours"/> (RC7; the owner's card of 15 Dec 2026, "Small, and the
    /// cradle stops it"), through the Framework's one door to a radiation model, so nothing without D'thorga Medical's. Nothing loose: nothing read.
    /// <para>Aboard means the seats and the walk-in cabin alike (the owner's card of 16 Dec 2026, rtg-dose-cabin: "Seats and cabin alike"; fault-read
    /// A13), a closed cabin's held people included, as they count aboard for weight, air and the shared seats (<see cref="VehicleCabins.Occupants"/>).
    /// The two lists never share a person: the cabin's people sit on its own map or in its ledger, never in a seat.</para>
    /// </summary>
    public void DoseAboard(double hours)
    {
        if (hours <= 0 || !RadiationDoses.Active) return;
        double grays = CarriedRadioisotopeRule.LooseDose(Supply.LooseWatts, hours);
        if (grays <= 0) return;
        VehiclePawn vehicle = comp.Vehicle;
        foreach (Pawn pawn in vehicle.AllPawnsAboard) Dose(vehicle, pawn, grays, "seat");
        IReadOnlyList<Pawn> cabin = VehicleCabins.Occupants(vehicle);
        for (int i = 0; i < cabin.Count; i++) Dose(vehicle, cabin[i], grays, "cabin");
    }

    static void Dose(VehiclePawn vehicle, Pawn pawn, double grays, string where)
    {
        if (pawn.Dead || pawn.RaceProps is not { IsFlesh: true }) return;
        if (RadiationDoses.Give(pawn, (float)grays, "radioisotope generator") && Seen.Wants("vehicles.carried-dose", vehicle, where))
            Seen.Note("vehicles.carried-dose", vehicle, (grays * 1000).ToString("0.000") + " mGy to " + pawn.LabelShort, where);
    }

    /// <summary>How far from the wreck a dropped generator may lie and still count as thrown from it, in cells: Vehicle Framework drops the cargo round it.</summary>
    const float ThrownCells = 8f;

    /// <summary>
    /// The vehicle was wrecked (RC8; docs/development/rtg-carried.md): each generator it carried has its one chance to crack, by the capsule setting,
    /// a blast if the blow that wrecked it was one. Vehicle Framework drops the cargo before the vehicle is destroyed, so this reads the generators found
    /// at the last read rather than the cargo, and counts only those lying by the wreck now (one taken out earlier lies elsewhere). Their dust lies
    /// where each landed.
    /// </summary>
    public void Wrecked(Map? map, IntVec3 at, bool blast)
    {
        if (map == null || found.Count == 0) return;
        Faction? owner = comp.Vehicle?.Faction;
        for (int i = 0; i < found.Count; i++)
        {
            CompPhobosRadioisotope generator = found[i];
            Thing held = generator.parent.SpawnedParentOrMe;
            if (held == null || held.Destroyed || held.MapHeld != map) continue;
            IntVec3 where = held.PositionHeld;
            if (!where.InBounds(map) || where.DistanceTo(at) > ThrownCells) continue;
            float celsius = where.GetTemperature(map);
            if (generator.CrackInWreck(map, where, owner, blast, celsius) && Seen.Wants("vehicles.carried-cracked", held, blast ? "blast" : "wreck"))
                Seen.Note("vehicles.carried-cracked", held, held.LabelShort, blast ? "blast" : "wreck");
        }
        found.Clear();
        stale = true;
    }

    void Read()
    {
        stale = false;
        suppliedTick = -1;
        found.Clear();
        ThingOwner? cargo = comp.Vehicle?.inventory?.innerContainer;
        if (cargo == null) return;
        for (int i = 0; i < cargo.Count; i++)
        {
            if (CompPhobosRadioisotope.In(cargo[i]) is { } generator) found.Add(generator);
        }
    }
}
