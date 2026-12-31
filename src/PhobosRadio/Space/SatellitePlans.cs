using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;
using Phobos.Framework.WorldMap;

namespace Phobos.Radio.Services;

/// <summary>
/// A satellite tried in the planner before it is built (slice 16 of the 6 Dec 2026 round; SPL8 in docs/development/satellite-planner.md): a
/// satellite item, where it goes from, a heading and a launch time. Since Radio 0.394.0 its orbit is the satellite kit's <see cref="SpaceTrial"/> (SK10 in
/// docs/development/satellite-kit.md), worked out by the same rules as a real one's from the launch tile at the launch time, so its track and cover
/// are what a launch then would give. This class keeps what is the Radio's: the item, the place and the radio rules' figures. Never saved: it lives
/// while the planner is open [A]; saved plans are missions (LC8 in docs/development/launch-control.md).
/// <para>Since Radio 0.537.0 it goes from a <see cref="Home"/>, whose silos share a tile, so its orbit is the same whichever launches it; the player may
/// keep it to one <see cref="Silo"/>. Or it goes from a <see cref="Hull"/>, a boat with a satellite in a launch tube, from her patrol box or where she is.</para>
/// </summary>
public sealed class TrialSatellite : SpaceTrial
{
    public ThingDef Kind { get; private set; }
    /// <summary>The home it goes from; null for one from a hull.</summary>
    public Map? Home { get; private set; }
    /// <summary>The one silo it is kept to, or null: any of its home.</summary>
    public Building? Silo { get; private set; }
    /// <summary>The boat it goes from, or null.</summary>
    public Thing? Hull { get; private set; }

    public TrialSatellite(ThingDef kind, Map? home, Thing? hull = null)
    {
        Kind = kind;
        Home = home;
        Hull = hull;
        Plan();
    }

    public PhobosSatellitePayload Payload => PhobosSatellitePayload.Of(Kind);
    public override bool Geostationary => Payload.Kind.geostationary;
    public override double HeightMetres => Payload.Kind.heightMetres > 0f ? Payload.Kind.heightMetres : RadioRulesDef.Current.orbitHeightMetres;
    /// <summary>Where it goes up: its home, or for a boat the middle of her patrol box where she has one, else where she is now (LC25a, Radio 0.541.0).</summary>
    public override PlanetTile FromTile => Hull != null ? PatrolBoxes.PlaceOf(Hull) : Home?.Tile ?? PlanetTile.Invalid;
    public override int LapTicks => Satellites.LapTicks;
    public override SpaceSky Sky => SatelliteSky.Sky;
    public override float SlotReachDegrees => RadioRulesDef.Current.satelliteGeoSlotReachDegrees;

    /// <summary>Whether where it goes from is no longer there: its boat, its home, or the silo it is kept to.</summary>
    public bool Gone => Hull != null ? !FromTile.Valid : Home == null || !Find.Maps.Contains(Home) || Silo is { Spawned: false };

    /// <summary>The slot nearest its own, in steps of so many degrees, that would stand in view of a place (Radio 0.542.1); null for a satellite that
    /// circles, or where no slot within reach would. A few angles each: ask once, when it is wanted, not every frame.</summary>
    public float? SlotInViewOf(PlanetTile place, float stepDegrees)
    {
        if (!Geostationary || !FromTile.Valid || !place.Valid || !SpaceTracks.InSpace(place) && !WorldPlaces.OnSurface(place)) return null;
        Vector3 over = Find.WorldGrid.GetTileCenter(FromTile).normalized;
        return SlotSearchRule.Nearest(SlotDegrees, stepDegrees, SlotReachDegrees, slot =>
        {
            var orbit = new SpaceOrbit(true, WorldObject_PhobosSpaceThing.GeoSlot(over, slot), default, default, HeightMetres, 0.0);
            return (SpaceTracks.InSpace(place) ? SpaceTracks.FromOrbit(place, orbit, LapTicks, Sky) : SpaceTracks.Over(place, orbit, LapTicks, Sky)) != null;
        });
    }

    PlanetTile workedFrom = PlanetTile.Invalid;

    /// <summary>Works its orbit out again where its boat has sailed on since, or has been given a patrol box (LC25).</summary>
    public void Follow()
    {
        if (Hull == null || FromTile is not { Valid: true } at || at == workedFrom) return;
        workedFrom = at;
        Change(static () => { });
    }

    /// <summary>Tries another kind (LC3 in docs/development/launch-control.md). A silo that does not hold it is let go; and where no silo of its home does
    /// and another home's does, it goes from there. With none anywhere, the place stays the player's.</summary>
    public void SetKind(ThingDef kind) => Change(() =>
    {
        Kind = kind;
        if (Hull != null) return;
        if (Silo != null && SatelliteChoices.HeldBy(Silo) != kind) Silo = null;
        if (Silo == null && SatelliteChoices.SiloFor(kind, Home) is { } holding) Home = holding.Map;
    });

    /// <summary>Goes from any silo of a home, with the kind it tries where one there holds it, else the kind the first loaded one there holds.</summary>
    public void SetHome(Map home) => Change(() =>
    {
        (Home, Silo, Hull) = (home, null, null);
        List<Building> there = SatelliteChoices.SilosInOrder().Where(silo => silo.Map == home).ToList();
        if (there.Any(silo => SatelliteChoices.HeldBy(silo) == Kind)) return;
        if (there.Select(SatelliteChoices.HeldBy).FirstOrDefault(static held => held != null) is { } held) Kind = held;
    });

    /// <summary>Keeps it to one silo, with the kind it holds (LC3); from an empty one the kind stays the player's.</summary>
    public void SetSilo(Building silo) => Change(() =>
    {
        (Home, Silo, Hull) = (silo.Map, silo, null);
        if (SatelliteChoices.HeldBy(silo) is { } held) Kind = held;
    });

    /// <summary>Goes from a boat's tubes, with a satellite she carries (LC13).</summary>
    public void SetHull(Thing hull) => Change(() =>
    {
        (Home, Silo, Hull) = (null, null, hull);
        List<ThingDef> aboard = SatelliteChoices.Aboard(hull);
        if (aboard.Count > 0 && !aboard.Contains(Kind)) Kind = aboard[0];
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

#pragma warning disable CS0618 // Saves from before Radio 0.537.0 hold these; they are read, handed to the missions, and hold nothing after.
/// <summary>
/// A launch planned before Radio 0.537.0 (slice 17 of the 6 Dec 2026 round; SPL11): a satellite item, a silo, a heading or a geostationary slot, and the
/// window. A plan is now a <see cref="PhobosOrbitMission"/> (LC14 in docs/development/launch-control.md); this class keeps its name and the names its
/// saves hold, so an older save loads, and <see cref="WorldComponent_PhobosSatellitePlans"/> hands each over.
/// </summary>
[System.Obsolete("A planned launch is a Phobos.Framework.Launch.PhobosOrbitMission since D'thorga Framework 0.846.0. Kept to read older saves.")]
public sealed class PlannedLaunch : SpacePlannedLaunch
{
    static readonly SpaceLaunchKeys SavedKeys = new("PhobosSatLaunch_Kind", "PhobosSatLaunch_Silo", "PhobosSatLaunch_Heading", "PhobosSatLaunch_Slot",
        "PhobosSatLaunch_Tick", "PhobosSatLaunch_Order", "PhobosSatLaunch_Lettered");
    protected override SpaceLaunchKeys Keys => SavedKeys;
}
#pragma warning restore CS0618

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

#pragma warning disable CS0618 // Its base keeps the list an older save's planned launches load into.
/// <summary>
/// The satellite planner's saved plans (slice 16 of the 6 Dec 2026 round; SPL6 and SPL11): the places the player plans to need a satellite over, and,
/// from saves before Radio 0.537.0, the launches planned, which it hands to D'thorga Framework's missions
/// (<see cref="WorldComponent_PhobosMissions"/>, LC14a in docs/development/launch-control.md) as soon as the game runs or the planner opens. Safe to add to
/// a running save (the game makes it on load); removing the mod leaves only these entries behind, which the game drops. It keeps its name, its base and
/// its saved names.
/// </summary>
public sealed class WorldComponent_PhobosSatellitePlans : WorldComponent_PhobosSpacePlans<PlannedLaunch, PlannedPlace>
{
    public WorldComponent_PhobosSatellitePlans(World world) : base(world) { }

    protected override string PlacesKey => "PhobosSatPlan_Places";
    protected override string LaunchesKey => "PhobosSatPlan_Launches";

    LaunchControlFilter filter = new();

    /// <summary>What launch control shows of what is in orbit, saved with the game (LC56, Radio 0.540.0).</summary>
    public LaunchControlFilter Filter => filter;

    /// <summary>Which satellites the world map shows (Radio 0.632.0), saved with the game.</summary>
    public SatellitesShown mapShows;

    /// <summary>The new launch being planned (LC78, Radio 0.550.0): kept while the game runs, never saved.</summary>
    public LaunchDraft Draft { get; } = new(); // not saved

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Deep.Look(ref filter, "PhobosLaunchCtl_Filter");
        Scribe_Values.Look(ref mapShows, "PhobosSat_MapShows");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) filter ??= new LaunchControlFilter();
    }

    public static WorldComponent_PhobosSatellitePlans? Current => Find.World?.GetComponent<WorldComponent_PhobosSatellitePlans>();

    /// <summary>Plans the trial satellite's launch at a window (SPL11, LC8): from its home or boat, with the parts the silo it would go from has on its
    /// satellite now (LC4); they stay unknown when none there holds that kind, and from a tube, which keeps none.</summary>
    public PhobosOrbitMission? Plan(TrialSatellite trial, long tick)
    {
        if (trial.Gone || WorldComponent_PhobosMissions.Current is not { } missions) return null;
        Building? from = trial.Hull != null ? null : trial.Silo ?? SatelliteChoices.SilosInOrder().FirstOrDefault(silo => silo.Map == trial.Home && SatelliteChoices.HeldBy(silo) == trial.Kind);
        PhobosOrbitMission mission = missions.Add(new PhobosOrbitMission
        {
            kind = PhobosMissionKindDefOf.PhobosMission_Orbit, item = trial.Kind, fitted = SpacePlans.PartsToPlan(from?.GetComp<CompSatelliteSilo>(), trial.Kind),
            home = trial.Home?.Parent, hull = trial.Hull, pinned = trial.Silo, headingDegrees = trial.HeadingDegrees, slotDegrees = trial.SlotDegrees, tick = tick,
            letterHours = RadioRulesDef.Current.satelliteWindowLetterHours,
        });
        if (Seen.Wants("radio.satellite-plan-added")) Seen.Note("radio.satellite-plan-added", from ?? trial.Hull, trial.Kind.label);
        return mission;
    }

    /// <summary>Keeps a plan to another silo of the same home (LC5), or, with none named, to none of them (LC8). Its orbit does not change: every silo
    /// there stands on one tile.</summary>
    public void KeepTo(PhobosMission mission, Building? silo)
    {
        WorldComponent_PhobosMissions.Current?.Pin(mission, silo?.GetComp<CompSatelliteSilo>());
        NamedArgument kind = mission.item!.label.Named("KIND");
        Messages.Message(silo != null ? "PhobosSatSilo_Moved".Translate(kind, SiloLines.Name(silo).Named("SILO"))
            : "PhobosSatSilo_AnyNow".Translate(kind, mission.Place.Named("PLACE")), silo, MessageTypeDefOf.TaskCompletion, false);
        if (silo != null && Seen.Wants("radio.silo-plan-moved", silo)) Seen.Note("radio.silo-plan-moved", silo, mission.item.label + " to " + SiloLines.Name(silo));
    }

    protected override string PlaceLabel(int number) => "PhobosSatPlan_PlannedLabel".Translate(number.Named("NUMBER")).Resolve();

    protected override void Added(PlannedPlace place)
    {
        if (Seen.Wants("radio.satellite-planned-place")) Seen.Note("radio.satellite-planned-place", null, "tile " + place.tile);
    }

    /// <summary>Only an older save's launches need it: a mission is looked at by the Framework.</summary>
    public override void WorldComponentTick()
    {
        if (Launches.Count > 0) CarryOver();
        // A home left behind is not kept in memory for a launch nobody has open.
        if (Draft.Begun && Find.TickManager.TicksGame % GenTicks.TickRareInterval == 0) Draft.DropGone();
    }

    /// <summary>Hands the launches of an older save to the missions, once; the list is empty after. Safe to call at any time a game is loaded.</summary>
    public void CarryOver()
    {
        if (Launches.Count == 0 || WorldComponent_PhobosMissions.Current is not { } missions) return;
        foreach (PlannedLaunch launch in Launches.ToList())
        {
            if (missions.CarryOver(launch, RadioRulesDef.Current.satelliteWindowLetterHours) == null) Gone(launch);
            Remove(launch);
        }
    }

    protected override void Gone(PlannedLaunch launch) => Messages.Message("PhobosSatPlan_LaunchGone".Translate(), MessageTypeDefOf.NeutralEvent, false);

    // The base's own look at launches never runs here (WorldComponentTick above), so what it would ask is never asked.
    protected override long WarningTicks => 0;
    protected override void Warn(PlannedLaunch launch, Building silo, long ticksLeft) { }
    protected override string? Refusal(PlannedLaunch launch, Building silo) => null;
    protected override void LaunchNow(PlannedLaunch launch, Building silo) { }
    protected override void Held(PlannedLaunch launch, Building silo, string why) { }
}
#pragma warning restore CS0618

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

    /// <summary>The satellites a boat's tubes hold, each once.</summary>
    public static List<ThingDef> Aboard(Thing hull) =>
        LaunchPoints.Of(hull).Select(static point => point.Held).Where(static held => held?.HasModExtension<PhobosSatellitePayload>() == true).Distinct().ToList()!;

    /// <summary>The player's boats with a satellite in a launch tube. It walks the player's pawns: for a view read or a menu opened, never each frame.</summary>
    public static List<Thing> Boats() => LaunchPoints.Hulls().Where(static hull => Aboard(hull).Count > 0).ToList();

    /// <summary>A new trial (LC3): from the first home where a silo holds a satellite, with the kind it holds; with none loaded, from a boat that carries
    /// one, else the first kind from the first silo's home. Null with neither.</summary>
    public static TrialSatellite? NewTrial(IReadOnlyList<Thing> boats)
    {
        List<Building> silos = SilosInOrder();
        if (silos.FirstOrDefault(static one => HeldBy(one) != null) is { } silo) return new TrialSatellite(HeldBy(silo)!, silo.Map);
        if (boats.FirstOrDefault(static boat => Aboard(boat).Count > 0) is { } hull) return new TrialSatellite(Aboard(hull)[0], null, hull);
        return silos.Count == 0 ? null : new TrialSatellite(Kinds()[0], silos[0].Map);
    }
}
