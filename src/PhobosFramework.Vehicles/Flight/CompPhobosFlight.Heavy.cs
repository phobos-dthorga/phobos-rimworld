using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Coming home too heavy to land straight down, and letting fuel go (D'thorga Framework; docs/development/vehicle-f35b.md, JT13). It is worked out
/// as an aircraft turns for home, from its weight and fuel on arrival in the air there, and the player is told while it is still on its way, with
/// what each answer costs: land rolling, burn the fuel off, or dump it. Nothing is chosen for them: with no answer it lands rolling where a strip
/// is clear and else circles, as before. Any aircraft whose engines are judged has it; dumping only one whose Def gives a rate.
/// </summary>
public partial class CompPhobosFlight
{
    const int DumpEveryTicks = 30;
    /// <summary>The share of a full tank left aboard, whatever is asked, by one with no home to keep fuel for (authored).</summary>
    const float LeastFuelShare = 0.05f;

    // What the player chose for this way home, and whether it circles at home now to lighten itself.
    HeavyAnswer heavyAnswer;
    bool heavyCircling;
    // Letting fuel go, and the fuel it stops at; none while it stops once it can hover.
    bool dumping;
    float dumpDownTo = float.NaN;

    void ExposeHeavy()
    {
        Scribe_Values.Look(ref heavyAnswer, "PhobosFlight_HeavyAnswer", HeavyAnswer.None);
        Scribe_Values.Look(ref heavyCircling, "PhobosFlight_HeavyCircling");
        Scribe_Values.Look(ref dumping, "PhobosFlight_Dumping");
        Scribe_Values.Look(ref dumpDownTo, "PhobosFlight_DumpDownTo", float.NaN);
    }

    /// <summary>Off the ground afresh: what was chosen for the last way home is forgotten.</summary>
    void ForgetHeavy()
    {
        heavyAnswer = HeavyAnswer.None;
        heavyCircling = false;
        dumping = false;
        dumpDownTo = float.NaN;
    }

    public HeavyAnswer HeavyChoice => heavyAnswer;

    /// <summary>Whether it can let fuel go in the air at all.</summary>
    public bool CanDumpFuel => Props.fuelDumpPerSecond > 0f && Vehicle.CompFueledTravel != null;

    public bool Dumping => dumping;

    // ---- What it will weigh at home ----

    /// <summary>
    /// How it stands for a landing straight down at this place, with so much fuel burnt on the way there: over the hover's limit or not, and what
    /// being rid of fuel would take. Null where its engines are not judged, it never hovers, or the player's setting lets it hover past its limit.
    /// </summary>
    public HeavyLanding? HeavyAt(PlanetTile tile, double burntOnTheWay)
    {
        VehiclePawn v = Vehicle;
        if (!Props.canHover || CompPhobosVehicleSystems.Anywhere(v)?.Powertrain is not { } train) return null;
        VehicleSystemsSettings settings = VehicleSystemsMod.Settings;
        if (settings.showOnly || settings.hoverLimit != VehicleSystemsSettings.HoverLimit.RefusePadUseRunway) return null;
        // No lift system, no hover at any weight: it is an aeroplane until that is mended (JT11).
        if (train.LiftsByThrust && train.LiftSystemShare <= 0.05) return null;
        // Over the place itself its own judgement stands; from further off, that place's air and its weight on arrival.
        double at;
        if (v.Spawned && burntOnTheWay <= 0 && v.Map.Tile == tile) at = FlightRules.Margin(v);
        else if (LandingCheck.MarginAt(v, tile, burntOnTheWay) is { } there) at = there;
        else return null;
        double kgPerUnit = train.FuelKgPerUnit;
        double mass = Math.Max(1, train.MassKg() - burntOnTheWay * kgPerUnit);
        double aboard = Math.Max(0, (v.CompFueledTravel?.Fuel ?? 0) - burntOnTheWay);
        return new HeavyLanding(HeavyLanding.OverKilograms(at, mass, train.LiftsByThrust), kgPerUnit, aboard, FuelToLandWith, ForwardFuelPerSecond(),
            CanDumpFuel ? Props.fuelDumpPerSecond : 0);
    }

    /// <summary>The fuel it keeps to cross half a map, circle once and land.</summary>
    double FuelToLandWith => MissionFuel.Home(MapCells / 2, 0);

    /// <summary>How it stands now for the home it is on its way to, from wherever it is; null when it is on its way to none.</summary>
    HeavyLanding? HeavyOnTheWay()
    {
        VehiclePawn v = Vehicle;
        if (v.Spawned)
        {
            if (homeBound) return HeavyAt(v.Map.Tile, 0);
            return departAction is ArrivalAction_PhobosComeHome { Home: { } leavingFor } ? HeavyAt(leavingFor.Tile, WorldFuelBetween(v, v.Map.Tile, leavingFor.Tile)) : null;
        }
        if (v.ParentHolder is not AerialVehicleInFlight { Flying: true } flight || flight.flightPath?.ArrivalAction is not ArrivalAction_PhobosComeHome { Home: { } home }) return null;
        return HeavyAt(home.Tile, WorldFuelBetween(v, FlightPlace.TileUnder(flight), home.Tile));
    }

    /// <summary>What the flight between two places burns, with nothing in hand: the guess of its weight on arrival must not come out too light.</summary>
    internal static double WorldFuelBetween(VehiclePawn v, PlanetTile from, PlanetTile to) =>
        v.CompVehicleLauncher is { } launcher && WorldPlaces.SameLayer(from, to) ? launcher.FuelNeededToLaunchAtDist(WorldPlaces.TilesApart(from, to)) : 0;

    /// <summary>
    /// It has turned for home: if it will be too heavy to come straight down there, the player is told now, with each answer's figures. Called by
    /// every way home (<see cref="ReturnFlight.Landing"/>) and by a landing at home over the same map.
    /// </summary>
    public void LookAhead(MapParent home, double burntOnTheWay)
    {
        VehiclePawn v = Vehicle;
        if (v.Faction != Faction.OfPlayer || heavyAnswer != HeavyAnswer.None || HeavyAt(home.Tile, burntOnTheWay) is not { TooHeavy: true } heavy) return;
        foreach (Letter standing in Find.LetterStack.LettersListForReading)
        {
            if (standing is ChoiceLetter_PhobosHeavyLanding asked && asked.Asks(v)) return;
        }
        var letter = (ChoiceLetter_PhobosHeavyLanding)LetterMaker.MakeLetter(HeavyLandingDefOf.PhobosVehicleSystems_HeavyLanding);
        letter.Set(v, home, heavy);
        Find.LetterStack.ReceiveLetter(letter);
        if (Seen.Wants("aircraft.heavy-home", v, "told"))
        {
            Seen.Note("aircraft.heavy-home", v, home.LabelCap, "told", new List<KeyValuePair<string, double>>
            {
                new("overKg", heavy.OverKg), new("fuelToGo", heavy.UnitsOver), new("fuelToSpare", heavy.UnitsToSpare),
            });
        }
    }

    /// <summary>How it stands now, for the letter's answers; null once it no longer matters (landed, light enough, or bound elsewhere).</summary>
    public HeavyLanding? StillHeavy() => HeavyOnTheWay() is { TooHeavy: true } heavy ? heavy : null;

    /// <summary>The player's answer. On its way over this map, it is acted on at once.</summary>
    public void AnswerHeavy(HeavyAnswer answer)
    {
        VehiclePawn v = Vehicle;
        heavyAnswer = answer;
        string variant = answer.ToString();
        if (Seen.Wants("aircraft.heavy-home", v, variant)) Seen.Note("aircraft.heavy-home", v, variant: variant);
        if (answer == HeavyAnswer.DropStores) DropStores(carriersToo: true);
        if (!v.Spawned || !homeBound || !FlightStates.Steady(state)) return;
        LandAtHome(AircraftHome.SpotOn(v, v.Map, homeCell, homeRot) ?? new HomeSpot(v.Map.Center, FlightRules.Rot4For(heading), false), tries: 0);
    }

    // ---- At home: circling until it is light enough ----

    /// <summary>
    /// Too heavy to hover, and told to burn or dump its way down to it: it circles its spot at home instead of going to a strip. False when
    /// there is nothing to wait for: no such answer, or too little fuel to spare.
    /// </summary>
    bool CirclesToLighten(HomeSpot spot)
    {
        if (heavyAnswer is not (HeavyAnswer.Burn or HeavyAnswer.Dump)) return false;
        VehiclePawn v = Vehicle;
        if (HeavyAt(v.Map.Tile, 0) is not { TooHeavy: true, FuelIsEnough: true }) return false;
        CancelDeparture();
        EndMission();
        landCell = IntVec3.Invalid;
        landRolling = false;
        ClearTarget();
        Vector3 c = spot.Cell.ToVector3Shifted();
        BeginOrbit(c.x, c.z);
        homeBound = true;
        homeTries = 0;
        homeCell = spot.Cell;
        homeRot = spot.Rot;
        heavyCircling = true;
        dumping = heavyAnswer == HeavyAnswer.Dump && CanDumpFuel;
        dumpDownTo = float.NaN;
        Messages.Message((dumping ? "PhobosHeavy_MsgDumping" : "PhobosHeavy_MsgBurning").Translate(v.LabelShort.Named("VEHICLE")).Resolve(), v,
            MessageTypeDefOf.SilentInput, historical: false);
        return true;
    }

    /// <summary>Once a second on its way home: whether it still circles to lighten itself. Light enough, or out of fuel to spare, it goes on to
    /// land.</summary>
    bool StillCirclesToLighten()
    {
        if (!heavyCircling) return false;
        VehiclePawn v = Vehicle;
        float at = FlightRules.Margin(v);
        if (!float.IsNaN(at) && HeavyLanding.KeepsCircling(at, v.CompFueledTravel?.Fuel ?? 0, FuelToLandWith)) return true;
        heavyCircling = false;
        dumping = false;
        bool light = float.IsNaN(at) || at >= 1f;
        if (!light)
        {
            // Out of fuel to spare first (cargo picked up, the air hotter): on to a strip, and said.
            heavyAnswer = HeavyAnswer.Roll;
            Messages.Message("PhobosHeavy_MsgStillHeavy".Translate(v.LabelShort.Named("VEHICLE")).Resolve(), v, MessageTypeDefOf.CautionInput);
        }
        string variant = light ? "light-enough" : "still-heavy";
        if (Seen.Wants("aircraft.heavy-home", v, variant)) Seen.Note("aircraft.heavy-home", v, variant: variant);
        homeBound = false;
        LandAtHome(AircraftHome.SpotOn(v, v.Map, homeCell, homeRot)!.Value, tries: 0);
        return true;
    }

    // ---- Letting fuel go ----

    /// <summary>The fuel it will not dump below: what the way home burns, with that rule's own fuel in hand; a little when it has no home.</summary>
    public float DumpFloor()
    {
        VehiclePawn v = Vehicle;
        if (v.CompFueledTravel is not { } fuel) return 0f;
        float least = fuel.FuelCapacity * LeastFuelShare;
        if (!v.Spawned || AircraftHome.PlaceFor(this, v.Map, v.Map.Tile) is not { } home) return least;
        double burn = home == v.Map.Parent ? 0 : Missions.WorldBurn(v, WorldPlaces.TilesApart(v.Map.Tile, home.Tile));
        return Mathf.Max(least, (float)MissionFuel.Home(MapCells / 2, burn));
    }

    /// <summary>Why it cannot let fuel go now, or null.</summary>
    public string? DumpRefusal()
    {
        VehiclePawn v = Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        if (!Airborne || !FlightStates.Steady(state)) return "PhobosFlight_RefuseNotFlying".Translate(who).Resolve();
        if (LinesOutRefusal() is { } lines) return lines;
        return v.CompFueledTravel is { } fuel && fuel.Fuel > DumpFloor() ? null : "PhobosHeavy_RefuseDumpLow".Translate(who).Resolve();
    }

    /// <summary>The fuel it would have left once it is light enough to hover; not a number when it is already, is not judged, or never would be
    /// that way.</summary>
    public float FuelToHoverAt()
    {
        if (Vehicle.CompFueledTravel is not { } fuel || !Vehicle.Spawned || HeavyAt(Vehicle.Map.Tile, 0) is not { TooHeavy: true } heavy) return float.NaN;
        double left = fuel.Fuel - heavy.UnitsOver;
        return left >= DumpFloor() ? (float)left : float.NaN;
    }

    /// <summary>Starts letting fuel go, down to so much.</summary>
    public void DumpFuel(float downTo)
    {
        if (DumpRefusal() is { } refused)
        {
            Messages.Message(refused, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        dumpDownTo = Mathf.Max(downTo, DumpFloor());
        dumping = true;
        Messages.Message("PhobosHeavy_MsgDumpingTo".Translate(Vehicle.LabelShort.Named("VEHICLE"), Mathf.RoundToInt(dumpDownTo).Named("FUEL")).Resolve(), Vehicle,
            MessageTypeDefOf.SilentInput, historical: false);
    }

    public void StopDumping()
    {
        dumping = false;
        dumpDownTo = float.NaN;
        // Circling at home to lighten itself, it goes on by burning.
        if (heavyCircling && heavyAnswer == HeavyAnswer.Dump) heavyAnswer = HeavyAnswer.Burn;
    }

    /// <summary>Every half second while it lets fuel go: that much less aboard, and its weight worked out again.</summary>
    void DumpStep()
    {
        VehiclePawn v = Vehicle;
        bool ordered = !float.IsNaN(dumpDownTo);
        // Landing, falling or at its lines it stops; and so does one that let fuel go to land at home, once it was sent elsewhere.
        if (v.CompFueledTravel is not { } fuel || !FlightStates.Steady(state) || (!ordered && !(heavyCircling && homeBound)))
        {
            StopDumping();
            return;
        }
        float floor = ordered ? dumpDownTo : DumpFloor();
        float go = Mathf.Min(Props.fuelDumpPerSecond * DumpEveryTicks / TicksPerSecond, fuel.Fuel - floor);
        if (go > 0f)
        {
            VehicleFuel.Burn(v, go, FuelUse.Spilled, CompPhobosVehicleSystems.Of(v));
            WeightChanged();
            FleckMaker.ThrowAirPuffUp(v.DrawPos, v.Map);
            if (Seen.Wants("aircraft.fuel-dump", v))
                Seen.Note("aircraft.fuel-dump", v, values: new List<KeyValuePair<string, double>> { new("aboard", fuel.Fuel), new("downTo", floor) });
        }
        if (fuel.Fuel > floor + 0.01f) return;
        StopDumping();
        if (ordered)
            Messages.Message("PhobosHeavy_MsgDumped".Translate(v.LabelShort.Named("VEHICLE"), Mathf.RoundToInt(fuel.Fuel).Named("FUEL")).Resolve(), v,
                MessageTypeDefOf.SilentInput, historical: false);
    }

    string? HeavyInspect()
    {
        if (dumping) return "PhobosHeavy_InspectDumping".Translate().Resolve();
        return heavyCircling && homeBound ? "PhobosHeavy_InspectBurning".Translate().Resolve() : null;
    }
}
