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

    /// <summary>Tries another kind, from a silo that holds one where there is one (LC3 in docs/development/launch-control.md); with none, the silo
    /// stays the player's.</summary>
    public void SetKind(ThingDef kind) => Change(() =>
    {
        Kind = kind;
        if (SatelliteChoices.HeldBy(Silo) != kind && SatelliteChoices.SiloFor(kind, Silo.Map) is { } holding) Silo = holding;
    });

    /// <summary>Tries from another silo, with the kind it holds (LC3); from an empty one the kind stays the player's.</summary>
    public void SetSilo(Building silo) => Change(() =>
    {
        Silo = silo;
        if (SatelliteChoices.HeldBy(silo) is { } held) Kind = held;
    });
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
    /// <summary>Recon pictures down (Radio 0.398.0; docs/development/recon-satellites.md, RS7): served by a recon satellite, with its own column on the needs page.</summary>
    public static readonly SpaceNeed Pictures = SpaceNeeds.Register("PhobosRadio_ReconPictures",
        static thing => thing.GetComponent<Recon.WorldObjectComp_ReconCamera>() != null, static () => "PhobosRadioRecon_NeedLabel".Translate().Resolve());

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
/// A launch the player planned (slice 17 of the 6 Dec 2026 round; SPL11): a satellite item, a silo, a heading or a geostationary slot, and the
/// window, kept with the save. A letter comes before the window; with its order on, the silo launches at the window if it is loaded with that kind and
/// can launch, and otherwise a message says why and the plan waits for the same window the next day.
/// <para>Since Radio 0.395.0 it is built on the satellite kit's <see cref="SpacePlannedLaunch"/> (SK10), and keeps its name and the names its saves
/// hold.</para>
/// </summary>
public sealed class PlannedLaunch : SpacePlannedLaunch
{
    static readonly SpaceLaunchKeys SavedKeys = new("PhobosSatLaunch_Kind", "PhobosSatLaunch_Silo", "PhobosSatLaunch_Heading", "PhobosSatLaunch_Slot",
        "PhobosSatLaunch_Tick", "PhobosSatLaunch_Order", "PhobosSatLaunch_Lettered");
    protected override SpaceLaunchKeys Keys => SavedKeys;
}

/// <summary>A place the colony plans to need a satellite over (SPL6): a tile picked on the globe and what it will need, talk or data. The player's own
/// data, saved. Built on the satellite kit's <see cref="SpacePlannedPlace"/> since Radio 0.395.0 (SK10), keeping its name and saved names.</summary>
public sealed class PlannedPlace : SpacePlannedPlace
{
    static readonly SpacePlaceKeys SavedKeys = new("PhobosSatPlace_Tile", "PhobosSatPlace_Label");
    protected override SpacePlaceKeys Keys => SavedKeys;

    public bool voice = true;
    public bool data;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref voice, "PhobosSatPlace_Voice", true);
        Scribe_Values.Look(ref data, "PhobosSatPlace_Data", false);
    }
}

/// <summary>
/// The satellite planner's saved plans (slice 16 of the 6 Dec 2026 round; SPL6 and SPL11): the places the player plans to need a satellite over, and
/// the launches planned. Safe to add to a running save (the game makes it on load); removing the mod leaves only these entries behind, which the game
/// drops. Since Radio 0.395.0 the lists and the look at planned launches are the satellite kit's (<see cref="WorldComponent_PhobosSpacePlans{TLaunch,TPlace}"/>,
/// SK10); this class keeps its name, its saved names, its letters and messages, and the silo's launch.
/// </summary>
public sealed class WorldComponent_PhobosSatellitePlans : WorldComponent_PhobosSpacePlans<PlannedLaunch, PlannedPlace>
{
    public WorldComponent_PhobosSatellitePlans(World world) : base(world) { }

    protected override string PlacesKey => "PhobosSatPlan_Places";
    protected override string LaunchesKey => "PhobosSatPlan_Launches";
    protected override long WarningTicks => (long)(RadioRulesDef.Current.satelliteWindowLetterHours * GenDate.TicksPerHour);

    public static WorldComponent_PhobosSatellitePlans? Current => Find.World?.GetComponent<WorldComponent_PhobosSatellitePlans>();

    /// <summary>Plans the trial satellite's launch at a window (SPL11), with the parts its silo's satellite has now (LC4 in
    /// docs/development/launch-control.md); they stay unknown when the silo does not hold that kind.</summary>
    public PlannedLaunch Plan(TrialSatellite trial, long tick)
    {
        var launch = AddLaunch(new PlannedLaunch { item = trial.Kind, launcher = trial.Silo, headingDegrees = trial.HeadingDegrees, slotDegrees = trial.SlotDegrees, tick = tick,
            fitted = SpacePlans.PartsToPlan(trial.Silo.GetComp<CompSatelliteSilo>(), trial.Kind) });
        if (Seen.Wants("radio.satellite-plan-added")) Seen.Note("radio.satellite-plan-added", trial.Silo, trial.Kind.label);
        return launch;
    }

    /// <summary>Moves a plan to another silo of the same home that holds what it wants (LC5). Its orbit does not change: every silo there stands on one tile.</summary>
    public void MoveTo(PlannedLaunch launch, Building silo)
    {
        launch.launcher = silo;
        Messages.Message("PhobosSatSilo_Moved".Translate(launch.item!.label.Named("KIND"), SiloLines.Name(silo).Named("SILO")), silo, MessageTypeDefOf.TaskCompletion, false);
        if (Seen.Wants("radio.silo-plan-moved", silo)) Seen.Note("radio.silo-plan-moved", silo, launch.item.label + " to " + SiloLines.Name(silo));
    }

    protected override string PlaceLabel(int number) => "PhobosSatPlan_PlannedLabel".Translate(number.Named("NUMBER")).Resolve();

    protected override void Added(PlannedPlace place)
    {
        if (Seen.Wants("radio.satellite-planned-place")) Seen.Note("radio.satellite-planned-place", null, "tile " + place.tile);
    }

    protected override void Gone(PlannedLaunch launch) => Messages.Message(launch.launcher?.GetComp<CompSatelliteSilo>() is { } silo && launch.item != null
        ? "PhobosSatPlan_LaunchGoneFrom".Translate(launch.item.label.Named("KIND"), silo.PadLabel.Named("PAD")) : "PhobosSatPlan_LaunchGone".Translate(),
        MessageTypeDefOf.NeutralEvent, false);

    protected override void Warn(PlannedLaunch launch, Building silo, long ticksLeft)
    {
        Find.LetterStack.ReceiveLetter("PhobosSatPlan_WindowLabel".Translate(launch.item!.LabelCap.Named("KIND")),
            (launch.order ? "PhobosSatPlan_WindowOrdered" : "PhobosSatPlan_Window").Translate(launch.item.LabelCap.Named("KIND"), SiloLines.NameAndPlace(silo).Named("PLACE"),
                (ticksLeft / (float)GenDate.TicksPerHour).ToString("0.#").Named("HOURS")), LetterDefOf.NeutralEvent, silo);
        if (Seen.Wants("radio.satellite-plan-letter")) Seen.Note("radio.satellite-plan-letter", silo, launch.item.label);
    }

    protected override string? Refusal(PlannedLaunch launch, Building silo) => Satellites.LaunchRefusal(silo)
        ?? SiloLines.Mismatch(launch);

    protected override void LaunchNow(PlannedLaunch launch, Building silo)
    {
        Satellites.Launch(silo, launch.headingDegrees * Mathf.Deg2Rad, launch.slotDegrees, LaunchedBy.Plan);
        if (Seen.Wants("radio.satellite-plan-launch")) Seen.Note("radio.satellite-plan-launch", silo, launch.item!.label);
    }

    protected override void Held(PlannedLaunch launch, Building silo, string why) =>
        Messages.Message("PhobosSatPlan_LaunchHeld".Translate(launch.item!.LabelCap.Named("KIND"), SiloLines.NameAndPlace(silo).Named("PLACE"), why.Named("WHY")), silo, MessageTypeDefOf.RejectInput, false);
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

    /// <summary>The colony's silos home by home, each home's by their numbers (LC1 and LC2 in docs/development/launch-control.md).</summary>
    public static List<Building> SilosInOrder() =>
        Silos().OrderBy(static silo => silo.Map.Index).ThenBy(static silo => silo.GetComp<CompSatelliteSilo>().PadNumber).ToList();

    /// <summary>The kind of satellite a silo holds now, or null.</summary>
    public static ThingDef? HeldBy(Building silo) => silo.GetComp<CompSatelliteSilo>()?.LoadedKind;

    /// <summary>The lowest-numbered silo that holds a kind (LC3), one of the preferred home before any other; null when none does.</summary>
    public static Building? SiloFor(ThingDef kind, Map? preferred = null) =>
        SilosInOrder().Where(silo => HeldBy(silo) == kind).OrderBy(silo => silo.Map == preferred ? 0 : 1).FirstOrDefault();

    /// <summary>A new trial (LC3): from the first silo that holds a satellite, with the kind it holds; with none loaded, the first kind from the first
    /// silo. Null with no silo.</summary>
    public static TrialSatellite? NewTrial()
    {
        List<Building> silos = SilosInOrder();
        if (silos.Count == 0) return null;
        Building silo = silos.FirstOrDefault(static one => HeldBy(one) != null) ?? silos[0];
        return new TrialSatellite(HeldBy(silo) ?? Kinds()[0], silo);
    }
}
