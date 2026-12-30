using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>Told on the way home: too heavy to come straight down there, and the ways out of it, each with what it costs (D'thorga Framework;
/// docs/development/vehicle-f35b.md, JT13). It goes once an answer is given, or once the aircraft is down.</summary>
public sealed class ChoiceLetter_PhobosHeavyLanding : ChoiceLetter_PhobosOffer
{
    VehiclePawn? aircraft;
    MapParent? home;

    public bool Asks(VehiclePawn vehicle) => aircraft == vehicle;

    public void Set(VehiclePawn vehicle, MapParent place, HeavyLanding heavy)
    {
        aircraft = vehicle;
        home = place;
        NamedArgument who = vehicle.LabelShort.Named("VEHICLE");
        Label = "PhobosHeavy_LetterLabel".Translate(who);
        Text = "PhobosHeavy_LetterText".Translate(who, place.LabelCap.Named("PLACE"), Kilograms(heavy.OverKg));
        lookTargets = new LookTargets(vehicle);
    }

    CompPhobosFlight? Flight => aircraft is { Destroyed: false } ? aircraft.GetComp<CompPhobosFlight>() : null;

    // Asked each time the letter stack is drawn: only whether an answer was given, and whether it is still in the air. The weight is worked out as
    // the letter is opened.
    protected override bool StillOpen =>
        Flight is { HeavyChoice: HeavyAnswer.None } flight && (flight.Airborne || aircraft!.ParentHolder is AerialVehicleInFlight { Flying: true });

    protected override IEnumerable<DiaOption> Answers
    {
        get
        {
            CompPhobosFlight flight = Flight!;
            NamedArgument who = aircraft!.LabelShort.Named("VEHICLE");
            if (flight.StillHeavy() is not { } heavy)
            {
                yield return Answer("PhobosHeavy_NoLonger".Translate(who).Resolve());
                yield break;
            }
            string? noRoll = !flight.CanRoll ? "PhobosHeavy_WhyNeverRolls".Translate().Resolve()
                : home is { HasMap: true } && !flight.StripClearAt(home.Map) ? "PhobosHeavy_WhyNoStrip".Translate().Resolve() : null;
            yield return Answer("PhobosHeavy_AnswerRoll".Translate(flight.Props.LandingRollCells.Named("CELLS")).Resolve(), () => flight.AnswerHeavy(HeavyAnswer.Roll), noRoll);
            NamedArgument units = Mathf.CeilToInt((float)heavy.UnitsOver).Named("FUEL");
            string? tooLittle = heavy.FuelIsEnough ? null : "PhobosHeavy_WhyNotEnough".Translate(Kilograms(heavy.StillOverKg)).Resolve();
            yield return Answer("PhobosHeavy_AnswerBurn".Translate(units, Period(heavy.BurnSeconds)).Resolve(), () => flight.AnswerHeavy(HeavyAnswer.Burn), tooLittle);
            if (heavy.Dumps)
                yield return Answer("PhobosHeavy_AnswerDump".Translate(units, Period(heavy.DumpSeconds)).Resolve(), () => flight.AnswerHeavy(HeavyAnswer.Dump), tooLittle);
            // Framework 0.929.0 (JW14): one with stations may shed what hangs from them, which is lost.
            if (flight.Stores is not { HasStations: true } stores) yield break;
            double sheds = stores.DropKilograms(carriersToo: true);
            string? notThat = flight.DropStoresRefusal(carriersToo: true) ?? (sheds >= heavy.OverKg ? null : "PhobosHeavy_WhyDropNotEnough".Translate(Kilograms(heavy.OverKg - sheds)).Resolve());
            yield return Answer("PhobosHeavy_AnswerDrop".Translate(Kilograms(Mathf.Max(1f, (float)sheds))).Resolve(), () => flight.AnswerHeavy(HeavyAnswer.DropStores), notThat);
        }
    }

    static NamedArgument Kilograms(double kg) => Mathf.Max(1f, Mathf.Ceil((float)kg)).ToString("N0").Named("KILOGRAMS");

    /// <summary>Seconds at normal speed, in the game's own time.</summary>
    internal static NamedArgument Period(double seconds) =>
        (double.IsNaN(seconds) || seconds > 1e6 ? "?" : Mathf.CeilToInt((float)seconds * 60f).ToStringTicksToPeriod()).Named("TIME");

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref aircraft, "PhobosHeavyAircraft");
        // Framework 0.958.3: a home abandoned since is not written; a reference to it could not be found on the next load.
        if (Scribe.mode == LoadSaveMode.Saving && home is { Destroyed: true }) home = null!;
        Scribe_References.Look(ref home, "PhobosHeavyHome");
    }
}

[DefOf]
public static class HeavyLandingDefOf
{
    public static LetterDef PhobosVehicleSystems_HeavyLanding = null!;

    static HeavyLandingDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(HeavyLandingDefOf));
}

/// <summary>The button that lets fuel go in the air (JT13): how far down, from a short list; or stop. Presentation only.</summary>
public static class DumpGizmos
{
    public static IEnumerable<Gizmo> For(CompPhobosFlight flight)
    {
        if (!flight.CanDumpFuel) yield break;
        NamedArgument who = flight.Vehicle.LabelShort.Named("VEHICLE");
        if (flight.Dumping)
        {
            yield return new Command_Action
            {
                defaultLabel = "PhobosHeavy_StopDump".Translate(),
                defaultDesc = "PhobosHeavy_StopDumpDesc".Translate(who),
                icon = SystemIcons.For("Phobos/VehicleSystems/Flight/DumpFuelStop"),
                action = flight.StopDumping,
            };
            yield break;
        }
        var dump = new Command_Action
        {
            defaultLabel = "PhobosHeavy_Dump".Translate(),
            defaultDesc = "PhobosHeavy_DumpDesc".Translate(who),
            icon = SystemIcons.For("Phobos/VehicleSystems/Flight/DumpFuel"),
            action = () => Find.WindowStack.Add(new FloatMenu(Options(flight))),
        };
        if (flight.DumpRefusal() is { } refused) dump.Disable(refused);
        yield return dump.In(BarFamilyDefOf.PhobosBar_FlightPlanning, "flight.dump");
    }

    static List<FloatMenuOption> Options(CompPhobosFlight flight)
    {
        CompFueledTravel fuel = flight.Vehicle.CompFueledTravel!;
        float floor = flight.DumpFloor(), hover = flight.FuelToHoverAt();
        var options = new List<FloatMenuOption>();
        if (!float.IsNaN(hover)) options.Add(Option(flight, "PhobosHeavy_DumpToHover", hover, fuel.Fuel, floor));
        foreach ((string key, float share) in new[] { ("PhobosHeavy_DumpToThreeQuarters", 0.75f), ("PhobosHeavy_DumpToHalf", 0.5f), ("PhobosHeavy_DumpToQuarter", 0.25f) })
        {
            float left = fuel.FuelCapacity * share;
            if (left < fuel.Fuel) options.Add(Option(flight, key, left, fuel.Fuel, floor));
        }
        options.Add(Option(flight, "PhobosHeavy_DumpToHome", floor, fuel.Fuel, floor));
        return options;
    }

    static FloatMenuOption Option(CompPhobosFlight flight, string key, float left, float aboard, float floor)
    {
        float goes = aboard - left;
        string label = key.Translate(Mathf.CeilToInt(goes).Named("FUEL"), ChoiceLetter_PhobosHeavyLanding.Period(goes / flight.Props.fuelDumpPerSecond)).Resolve();
        if (left < floor - 0.01f)
            return new FloatMenuOption("PhobosFlight_OptionRefused".Translate(label.Named("OPTION"), "PhobosHeavy_WhyNeededHome".Translate().Named("WHY")).Resolve(), null);
        return new FloatMenuOption(label, () => flight.DumpFuel(left));
    }
}
