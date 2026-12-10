using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;

namespace Phobos.Radio.Services;

/// <summary>
/// A satellite tried in the planner before it is built (slice 16 of the 6 Dec 2026 round; SPL8 in docs/development/satellite-planner.md): a
/// satellite item, a silo, a heading and a launch time. Since Radio 0.394.0 its orbit is the satellite kit's <see cref="SpaceTrial"/> (SK10 in
/// docs/development/satellite-kit.md), worked out by the same rules as a real one's from the silo's tile at the launch time, so its track and cover
/// are what a launch then would give. This class keeps what is the Radio's: the item, the silo and the radio rules' figures. Never saved: it lives
/// while the planner is open [A]; saved plans are SPL11.
/// </summary>
public sealed class TrialSatellite : SpaceTrial
{
    public ThingDef Kind { get; private set; }
    public Building Silo { get; private set; }

    public TrialSatellite(ThingDef kind, Building silo)
    {
        Kind = kind;
        Silo = silo;
        Plan();
    }

    public PhobosSatellitePayload Payload => PhobosSatellitePayload.Of(Kind);
    public override bool Geostationary => Payload.Kind.geostationary;
    public override double HeightMetres => Payload.Kind.heightMetres > 0f ? Payload.Kind.heightMetres : RadioRulesDef.Current.orbitHeightMetres;
    public PlanetTile SiloTile => Silo.Map?.Tile ?? PlanetTile.Invalid;
    public override PlanetTile FromTile => SiloTile;
    public override int LapTicks => Satellites.LapTicks;
    public override SpaceSky Sky => SatelliteSky.Sky;
    public override float SlotReachDegrees => RadioRulesDef.Current.satelliteGeoSlotReachDegrees;

    public void SetKind(ThingDef kind) => Change(() => Kind = kind);
    public void SetSilo(Building silo) => Change(() => Silo = silo);
}

/// <summary>
/// When to launch (slice 17 of the 6 Dec 2026 round; SPL9 in docs/development/satellite-planner.md). Since Radio 0.394.0 the search is the satellite
/// kit's (<see cref="SpaceWindows"/>, its sums <see cref="LaunchWindowRule"/>'s, SK10), and the Radio gives it its two needs: <b>talk</b>, which the
/// satellites that pass calls on serve, and <b>data</b>, which those that carry mail or a telescope's strips serve.
/// </summary>
[StaticConstructorOnStartup]
public static class LaunchWindows
{
    /// <summary>Talk: the satellites that pass calls on.</summary>
    public static readonly SpaceNeed Talk = SpaceNeeds.Register("PhobosRadio_Talk", static thing => thing is WorldObject_PhobosSatellite { Payload.relaysCalls: true });
    /// <summary>Data: the satellites that carry mail or a telescope's strips.</summary>
    public static readonly SpaceNeed Data = SpaceNeeds.Register("PhobosRadio_Data", static thing => thing is WorldObject_PhobosSatellite { Payload.CarriesData: true });

    static LaunchWindows() { }

    static SpaceNeed NeedOf(bool data) => data ? Data : Talk;

    /// <summary>What already covers a place for talk or data, before any launch (Radio 0.316.0).</summary>
    public static SpaceWindows.Before Already(PlanetTile place, bool data) => SpaceWindows.Already(place, NeedOf(data));

    /// <summary>The best times over the next day to launch the trial satellite for a place, best first, at least an hour apart.</summary>
    public static List<LaunchWindow> For(TrialSatellite trial, PlanetTile place, bool data, int most = 3) =>
        SpaceWindows.For(trial, place, NeedOf(data), RadioRulesDef.Current.satelliteWindowStepMinutes, most);

    /// <summary>The heading that covers the place most, with its best window; the trial is left at that heading.</summary>
    public static float BestHeading(TrialSatellite trial, PlanetTile place, bool data) =>
        SpaceWindows.BestHeading(trial, place, NeedOf(data), RadioRulesDef.Current.satelliteWindowStepMinutes);
}

/// <summary>
/// A launch the player planned (slice 17 of the 6 Dec 2026 round; SPL11): a kind, a silo, a heading or a geostationary slot, and the window,
/// kept with the save. A letter comes before the window; with its order on, the silo launches at the window if it is loaded with that kind and
/// can launch, and otherwise a message says why and the plan waits for the same window the next day.
/// </summary>
public sealed class PlannedLaunch : IExposable
{
    public ThingDef? kind;
    public Building? silo;
    public float headingDegrees;
    public float slotDegrees;
    public long tick;
    public bool order;
    public bool lettered;

    public void ExposeData()
    {
        Scribe_Defs.Look(ref kind, "PhobosSatLaunch_Kind");
        Scribe_References.Look(ref silo, "PhobosSatLaunch_Silo");
        Scribe_Values.Look(ref headingDegrees, "PhobosSatLaunch_Heading");
        Scribe_Values.Look(ref slotDegrees, "PhobosSatLaunch_Slot");
        Scribe_Values.Look(ref tick, "PhobosSatLaunch_Tick");
        Scribe_Values.Look(ref order, "PhobosSatLaunch_Order");
        Scribe_Values.Look(ref lettered, "PhobosSatLaunch_Lettered");
    }
}

/// <summary>A place the colony plans to need a satellite over (SPL6): a tile picked on the globe and what it will need. The player's own data, saved.</summary>
public sealed class PlannedPlace : IExposable
{
    public PlanetTile tile = PlanetTile.Invalid;
    public string label = "";
    public bool voice = true;
    public bool data;

    public void ExposeData()
    {
        Scribe_Values.Look(ref tile, "PhobosSatPlace_Tile", PlanetTile.Invalid);
        Scribe_Values.Look(ref label, "PhobosSatPlace_Label", "");
        Scribe_Values.Look(ref voice, "PhobosSatPlace_Voice", true);
        Scribe_Values.Look(ref data, "PhobosSatPlace_Data", false);
    }
}

/// <summary>
/// The satellite planner's saved plans (slice 16 of the 6 Dec 2026 round; SPL6): the places the player plans to need a satellite over. Safe to
/// add to a running save (the game makes it on load); removing the mod leaves only these entries behind, which the game drops.
/// </summary>
public sealed class WorldComponent_PhobosSatellitePlans : WorldComponent
{
    List<PlannedPlace> places = new();
    List<PlannedLaunch> launches = new();

    /// <summary>How often planned launches are looked at, in ticks.</summary>
    const int LookTicks = 250;

    public WorldComponent_PhobosSatellitePlans(World world) : base(world) { }

    public IReadOnlyList<PlannedLaunch> Launches => launches;

    /// <summary>Plans the trial satellite's launch at a window (SPL11).</summary>
    public PlannedLaunch Plan(TrialSatellite trial, long tick)
    {
        var launch = new PlannedLaunch { kind = trial.Kind, silo = trial.Silo, headingDegrees = trial.HeadingDegrees, slotDegrees = trial.SlotDegrees, tick = tick };
        launches.Add(launch);
        launches.SortBy(static l => l.tick);
        if (Seen.Wants("radio.satellite-plan-added")) Seen.Note("radio.satellite-plan-added", trial.Silo, trial.Kind.label);
        return launch;
    }

    public void Remove(PlannedLaunch launch) => launches.Remove(launch);

    /// <summary>
    /// Looks at the planned launches every <see cref="LookTicks"/>: a letter before each window, and at the window a launch by order, or the
    /// plan carried to the same window the next day. Cost: nothing with none planned; a short walk of the list otherwise.
    /// </summary>
    public override void WorldComponentTick()
    {
        if (launches.Count == 0 || Find.TickManager.TicksGame % LookTicks != 0) return;
        long now = Find.TickManager.TicksAbs;
        RadioRulesDef rules = RadioRulesDef.Current;
        for (int i = launches.Count - 1; i >= 0; i--)
        {
            PlannedLaunch launch = launches[i];
            if (launch.silo is not { Spawned: true } silo || launch.kind == null)
            {
                Messages.Message("PhobosSatPlan_LaunchGone".Translate(), MessageTypeDefOf.NeutralEvent, false);
                launches.RemoveAt(i);
                continue;
            }
            if (!launch.lettered && now >= launch.tick - (long)(rules.satelliteWindowLetterHours * GenDate.TicksPerHour))
            {
                launch.lettered = true;
                Find.LetterStack.ReceiveLetter("PhobosSatPlan_WindowLabel".Translate(launch.kind.LabelCap.Named("KIND")),
                    (launch.order ? "PhobosSatPlan_WindowOrdered" : "PhobosSatPlan_Window").Translate(launch.kind.LabelCap.Named("KIND"), silo.Map.Parent.LabelCap.Named("PLACE"),
                        ((launch.tick - now) / (float)GenDate.TicksPerHour).ToString("0.#").Named("HOURS")), LetterDefOf.NeutralEvent, silo);
                if (Seen.Wants("radio.satellite-plan-letter")) Seen.Note("radio.satellite-plan-letter", silo, launch.kind.label);
            }
            if (now < launch.tick) continue;
            if (launch.order)
            {
                string? why = Satellites.LaunchRefusal(silo)
                    ?? (silo.GetComp<CompSatelliteSilo>()?.LoadedKind != launch.kind ? "PhobosSatPlan_WrongKind".Translate(launch.kind.LabelCap.Named("KIND")).Resolve() : null);
                if (why == null)
                {
                    Satellites.Launch(silo, launch.headingDegrees * Mathf.Deg2Rad, launch.slotDegrees);
                    launches.RemoveAt(i);
                    if (Seen.Wants("radio.satellite-plan-launch")) Seen.Note("radio.satellite-plan-launch", silo, launch.kind.label);
                    continue;
                }
                Messages.Message("PhobosSatPlan_LaunchHeld".Translate(launch.kind.LabelCap.Named("KIND"), why.Named("WHY")), silo, MessageTypeDefOf.RejectInput, false);
            }
            // The same window comes back the next day.
            launch.tick += GenDate.TicksPerDay;
            launch.lettered = false;
        }
    }

    public static WorldComponent_PhobosSatellitePlans? Current => Find.World?.GetComponent<WorldComponent_PhobosSatellitePlans>();

    public IReadOnlyList<PlannedPlace> Places => places;

    public void Add(PlanetTile tile)
    {
        places.Add(new PlannedPlace { tile = tile, label = "PhobosSatPlan_PlannedLabel".Translate((places.Count + 1).Named("NUMBER")).Resolve() });
        if (Seen.Wants("radio.satellite-planned-place")) Seen.Note("radio.satellite-planned-place", null, "tile " + tile);
    }

    public void Remove(PlannedPlace place) => places.Remove(place);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref places, "PhobosSatPlan_Places", LookMode.Deep);
        Scribe_Collections.Look(ref launches, "PhobosSatPlan_Launches", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            places ??= new List<PlannedPlace>();
            launches ??= new List<PlannedLaunch>();
            launches.RemoveAll(static l => l.kind == null);
        }
    }
}

/// <summary>What the planner offers to try (SPL8): every kind of satellite there is, and the colony's silos.</summary>
public static class SatelliteChoices
{
    public static List<ThingDef> Kinds()
    {
        var kinds = new List<ThingDef> { RadioSatelliteDefOf.PhobosRadio_Satellite };
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            if (def.HasModExtension<PhobosSatellitePayload>() && !kinds.Contains(def)) kinds.Add(def);
        return kinds;
    }

    public static IEnumerable<Building> Silos() =>
        Find.Maps.Where(static map => map.IsPlayerHome).SelectMany(static map => map.listerBuildings.allBuildingsColonist)
            .Where(static building => building.TryGetComp<CompSatelliteSilo>() != null);
}
