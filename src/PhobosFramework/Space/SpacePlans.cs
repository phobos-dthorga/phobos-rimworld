using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Space;

/// <summary>The names a planned launch is saved under (Framework 0.606.0, SK10): a mod whose saves already hold others gives those.</summary>
public sealed record SpaceLaunchKeys(string Item, string Launcher, string Heading, string Slot, string Tick, string Order, string Lettered);

/// <summary>The names a planned place is saved under (Framework 0.606.0, SK10).</summary>
public sealed record SpacePlaceKeys(string Tile, string Label);

/// <summary>
/// A launch the player planned (SPL11 in docs/development/satellite-planner.md; the satellite kit's since Framework 0.606.0, SK10): the item to
/// launch, the launcher, a heading or a geostationary slot, and the window, kept with the save. A mod derives from it, gives
/// <see cref="Keys"/>, and saves what is its own after calling the base.
/// <para>Obsolete since Framework 0.846.0 (LC14 in docs/development/launch-control.md): a planned launch is a
/// <see cref="Phobos.Framework.Launch.PhobosOrbitMission"/>, which names a home and not a launcher.</para>
/// </summary>
[Obsolete("Plan a launch as a Phobos.Framework.Launch.PhobosOrbitMission, kept by WorldComponent_PhobosMissions; its CarryOver takes one of these. Goes at the next first-number version.")]
public abstract class SpacePlannedLaunch : IExposable
{
    /// <summary>The item to launch: a payload naming its kind.</summary>
    public ThingDef? item;
    /// <summary>
    /// The Def names of the parts fitted to the package planned (LC4 in docs/development/launch-control.md), which must be exactly those. <b>Null and
    /// empty differ</b>: null is unknown (an older save's plan, or one made with no such package loaded) and any package of the item will do; empty is
    /// nothing fitted, and only a package with nothing fitted will do. Saved apart, so never fill a null in on load.
    /// </summary>
    public List<string>? fitted;
    /// <summary>The building to launch it from.</summary>
    public Building? launcher;
    public float headingDegrees;
    public float slotDegrees;
    /// <summary>The window, in absolute ticks.</summary>
    public long tick;
    /// <summary>Whether the launcher launches by itself at the window.</summary>
    public bool order;
    /// <summary>Whether the warning before this window has come.</summary>
    public bool lettered;

    protected abstract SpaceLaunchKeys Keys { get; }

    /// <summary>The name its package's parts are saved under; a mod whose saves already hold another gives that.</summary>
    protected virtual string FittedKey => "PhobosSpaceLaunch_Fitted";

    public virtual void ExposeData()
    {
        SpaceLaunchKeys keys = Keys;
        Scribe_Defs.Look(ref item, keys.Item);
        Scribe_Collections.Look(ref fitted, FittedKey, LookMode.Value);
        Scribe_References.Look(ref launcher, keys.Launcher);
        Scribe_Values.Look(ref headingDegrees, keys.Heading);
        Scribe_Values.Look(ref slotDegrees, keys.Slot);
        Scribe_Values.Look(ref tick, keys.Tick);
        Scribe_Values.Look(ref order, keys.Order);
        Scribe_Values.Look(ref lettered, keys.Lettered);
    }
}

/// <summary>
/// Whether a launcher holds the package a plan wants (LC4 in docs/development/launch-control.md): the one answer for a launch refused, a mismatch
/// shown and a launcher sought. The rule is <see cref="PackageRule"/>'s.
/// </summary>
public static class SpacePlans
{
    /// <summary>What a launcher holds against the item and parts wanted; parts of null are unknown, and any package of the item fits.</summary>
    public static PackageFit Fit(CompPhobosLauncher? launcher, ThingDef? item, IReadOnlyCollection<string>? fitted) =>
        PackageRule.Fit(launcher?.LoadedPayload?.defName, launcher?.LoadedFitted, item?.defName, fitted);

    /// <summary>Whether a launcher holds exactly that package now.</summary>
    public static bool Matches(CompPhobosLauncher? launcher, ThingDef? item, IReadOnlyCollection<string>? fitted) => Fit(launcher, item, fitted) == PackageFit.Fits;

    /// <summary>The parts to plan for, from what a launcher holds now: null, unknown, when it does not hold the item or its load was not noted.</summary>
    public static List<string>? PartsToPlan(CompPhobosLauncher? launcher, ThingDef item) =>
        launcher is { LoadNoted: true } && launcher.LoadedPayload == item ? new List<string>(launcher.LoadedFitted) : null;
}

/// <summary>A place the player plans to need something in orbit over (SPL6; the satellite kit's since Framework 0.606.0): a tile and its name. A mod
/// adds what the place will need.</summary>
public abstract class SpacePlannedPlace : IExposable
{
    public PlanetTile tile = PlanetTile.Invalid;
    public string label = "";

    protected abstract SpacePlaceKeys Keys { get; }

    public virtual void ExposeData()
    {
        SpacePlaceKeys keys = Keys;
        Scribe_Values.Look(ref tile, keys.Tile, PlanetTile.Invalid);
        Scribe_Values.Look(ref label, keys.Label, "");
    }
}

/// <summary>
/// A planner's saved plans (SPL6 and SPL11; the satellite kit's since Framework 0.606.0, SK10 in docs/development/satellite-kit.md): the places the
/// player plans for, and the launches planned at a window. It looks at the launches every <see cref="LookTicks"/>: a warning before each window, and
/// at the window a launch by order, or the plan carried to the same window the next day. A mod's own derives from it with its own launch and place
/// classes, so its lists save exactly as before, and gives the words through the hooks.
/// <para>Cost: nothing with no launch planned; a short walk of the list every 250 ticks otherwise.</para>
/// <para>Obsolete since Framework 0.846.0 (LC14): launches are kept by <see cref="Phobos.Framework.Launch.WorldComponent_PhobosMissions"/>. A mod with
/// places of its own to save keeps them in a WorldComponent of its own.</para>
/// </summary>
[Obsolete("Launches are planned as missions, in Phobos.Framework.Launch.WorldComponent_PhobosMissions. Goes at the next first-number version.")]
public abstract class WorldComponent_PhobosSpacePlans<TLaunch, TPlace> : WorldComponent
    where TLaunch : SpacePlannedLaunch, new() where TPlace : SpacePlannedPlace, new()
{
    /// <summary>How often planned launches are looked at, in ticks.</summary>
    public const int LookTicks = 250;

    List<TPlace> places = new();
    List<TLaunch> launches = new();

    protected WorldComponent_PhobosSpacePlans(World world) : base(world) { }

    public IReadOnlyList<TLaunch> Launches => launches;
    public IReadOnlyList<TPlace> Places => places;

    /// <summary>The names its two lists are saved under.</summary>
    protected abstract string PlacesKey { get; }
    protected abstract string LaunchesKey { get; }

    /// <summary>How long before a window its warning comes, in ticks.</summary>
    protected abstract long WarningTicks { get; }

    /// <summary>The name a new planned place takes: its number among them.</summary>
    protected abstract string PlaceLabel(int number);

    /// <summary>Its launcher is gone, or its item no longer exists: the plan is dropped after this.</summary>
    protected abstract void Gone(TLaunch launch);

    /// <summary>Its window is near: the warning, once a window.</summary>
    protected abstract void Warn(TLaunch launch, Building launcher, long ticksLeft);

    /// <summary>Why it cannot launch now, or null: it can.</summary>
    protected abstract string? Refusal(TLaunch launch, Building launcher);

    /// <summary>Launches it now: it can.</summary>
    protected abstract void LaunchNow(TLaunch launch, Building launcher);

    /// <summary>It could not launch at its window, for this reason; it waits for the same window the next day.</summary>
    protected abstract void Held(TLaunch launch, Building launcher, string why);

    /// <summary>Adds a planned launch, in order of its window.</summary>
    protected TLaunch AddLaunch(TLaunch launch)
    {
        launches.Add(launch);
        launches.SortBy(static l => l.tick);
        return launch;
    }

    public void Remove(TLaunch launch) => launches.Remove(launch);

    /// <summary>Adds a planned place over a tile, named by its number.</summary>
    public TPlace Add(PlanetTile tile)
    {
        var place = new TPlace { tile = tile, label = PlaceLabel(places.Count + 1) };
        places.Add(place);
        Added(place);
        return place;
    }

    /// <summary>A planned place was just added. Nothing by default.</summary>
    protected virtual void Added(TPlace place) { }

    public void Remove(TPlace place) => places.Remove(place);

    public override void WorldComponentTick()
    {
        if (launches.Count == 0 || Find.TickManager.TicksGame % LookTicks != 0) return;
        long now = Find.TickManager.TicksAbs;
        for (int i = launches.Count - 1; i >= 0; i--)
        {
            TLaunch launch = launches[i];
            if (launch.launcher is not { Spawned: true } launcher || launch.item == null)
            {
                Gone(launch);
                launches.RemoveAt(i);
                continue;
            }
            if (!launch.lettered && now >= launch.tick - WarningTicks)
            {
                launch.lettered = true;
                Warn(launch, launcher, launch.tick - now);
            }
            if (now < launch.tick) continue;
            if (launch.order)
            {
                if (Refusal(launch, launcher) is not { } why)
                {
                    LaunchNow(launch, launcher);
                    launches.RemoveAt(i);
                    continue;
                }
                Held(launch, launcher, why);
            }
            // The same window comes back the next day.
            launch.tick += GenDate.TicksPerDay;
            launch.lettered = false;
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref places, PlacesKey, LookMode.Deep);
        Scribe_Collections.Look(ref launches, LaunchesKey, LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            places ??= new List<TPlace>();
            launches ??= new List<TLaunch>();
            launches.RemoveAll(static l => l.item == null);
        }
    }
}
