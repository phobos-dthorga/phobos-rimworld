using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;

namespace Phobos.Framework.Space;

/// <summary>
/// What an item puts in orbit when it is launched (D'thorga Framework 0.598.0, the satellite kit's SK8): its kind. A mod's own payload
/// extension may derive from it and add its own fields, as the Radio's does.
/// </summary>
public class PhobosSpacePayload : DefModExtension
{
    /// <summary>The kind it becomes in orbit.</summary>
    public PhobosSpaceKindDef? kind;

    /// <summary>The kind it becomes in orbit: its own; a mod's payload may give a default for none.</summary>
    public virtual PhobosSpaceKindDef? Kind => kind;

    /// <summary>The kind an item becomes in orbit, or null when it is no payload or names none.</summary>
    public static PhobosSpaceKindDef? KindOf(ThingDef? item) => item?.GetModExtension<PhobosSpacePayload>()?.Kind;
}

/// <summary>
/// Putting things in orbit (D'thorga Framework 0.598.0, the satellite kit's SK8 in docs/development/satellite-kit.md). Anything may call
/// <see cref="Launch{T}"/>; a building launches with <see cref="CompPhobosLauncher"/>. The Framework ships no pad: mods ship the buildings.
/// <para>Named <c>Orbit</c> since Framework 0.601.0 (the owner's card of 10 Dec 2026; it was <c>SpaceLaunch</c>): not <c>Space</c>, which Unity's own
/// <c>UnityEngine.Space</c> would make ambiguous in nearly every file. Inside a class derived from <see cref="WorldObject_PhobosSpaceThing"/>, whose
/// <see cref="WorldObject_PhobosSpaceThing.Orbit"/> property shares the name, write <c>Phobos.Framework.Space.Orbit.Launch</c>.</para>
/// </summary>
public static class Orbit
{
    /// <summary>
    /// Makes the kind's world object, lets <paramref name="prepare"/> set it up (whatever decides its orbit first), launches it over
    /// <paramref name="from"/> heading <paramref name="headingRadians"/> (or into its geostationary slot, <paramref name="slotDegrees"/> east), and
    /// adds it to the world. <paramref name="faction"/>: whose it is; none, as the Radio's satellites have always been.
    /// </summary>
    public static T Launch<T>(PhobosSpaceKindDef kind, PlanetTile from, float headingRadians, float slotDegrees = 0f, Faction? faction = null,
        Action<T>? prepare = null) where T : WorldObject_PhobosSpaceThing
    {
        if (kind.worldObject == null) throw new ArgumentException($"space kind {kind.defName} has no worldObject");
        var thing = (T)WorldObjectMaker.MakeWorldObject(kind.worldObject);
        if (faction != null) thing.SetFaction(faction);
        prepare?.Invoke(thing);
        thing.Launch(from, headingRadians, slotDegrees);
        Find.WorldObjects.Add(thing);
        return thing;
    }
}

/// <summary>Why a launcher cannot launch now, in the order it is asked.</summary>
/// <para><see cref="NotFuelled"/> (Framework 0.669.0, FD3): something on it that a launch needs is short (<see cref="IPhobosLaunchNeeds"/>).</para>
public enum LaunchBlock { None, NoMap, NotOnGround, NotLoaded, NotFuelled, NoPower, Roofed, Weather }

/// <summary>
/// A comp on a launcher that a launch needs filled first (Framework 0.669.0, FD3; the Framework's plant-held propellant is one,
/// CompPhobosLaunchPropellant). The launcher asks every such comp before it launches and spends them as it does; it knows nothing else of them.
/// </summary>
public interface IPhobosLaunchNeeds
{
    /// <summary>Whether it has what a launch takes.</summary>
    bool Ready { get; }
    /// <summary>What is short, in words; null when it is ready.</summary>
    string? ShortSays();
    /// <summary>How full it is for a launch, from 0 to 1 (Framework 0.847.0, LC14b): launch control's bar on a pad. 1 when it is ready.</summary>
    float Share { get; }
    /// <summary>Takes what a launch uses; called once the launch is sure.</summary>
    void Spend();
}

/// <summary>
/// The weather a launcher holds for (Framework 0.663.0; docs/development/launch-kit.md, "Launch weather"): lightning, wind at the pad, and air colder than
/// its look's propellant takes. A launcher that names none launches in any weather, as a missile does.
/// </summary>
public class LaunchWeatherLimits
{
    /// <summary>The strongest wind at the pad it launches in, in knots; 0: no limit.</summary>
    public float windKnots;
    /// <summary>Whether it holds while lightning is about, and for half an hour after.</summary>
    public bool lightning = true;
}

/// <summary>A launcher's figures (D'thorga Framework 0.598.0, SK8): what rises from it, what it launches when nothing was noted, and the key it saves its load under.</summary>
public class CompProperties_PhobosLauncher : CompProperties
{
    /// <summary>The skyfaller that rises from it as it launches; none: nothing is seen to rise. Not used when it names a <see cref="look"/>.</summary>
    public ThingDef? rocket;
    /// <summary>
    /// How its launch looks, by the launch kit (Framework 0.636.0, LK10 in docs/development/launch-kit.md): the rocket rises from it with the kit's
    /// flame and smoke, in place of <see cref="rocket"/> and the old puffs. None: the old way, so a launcher that names no look is unchanged.
    /// </summary>
    public PhobosLaunchLookDef? look;
    /// <summary>The weather it holds for (Framework 0.663.0); none: it launches in any.</summary>
    public LaunchWeatherLimits? weather;
    /// <summary>The rising rocket's picture for a <see cref="look"/>, pointing up the screen; empty: only its flame and smoke are seen.</summary>
    [NoTranslate] public string bodyTexPath = "";
    /// <summary>The payload launched when a load was not noted (one loaded before the launcher noted loads).</summary>
    public ThingDef? defaultPayload;
    /// <summary>The name its loaded payload is saved under; a mod whose saves already hold another gives that.</summary>
    public string saveKey = "PhobosLauncherLoaded";
    /// <summary>The name the parts fitted to its loaded payload are saved under (Framework 0.617.0).</summary>
    public string fittedSaveKey = "PhobosLauncherLoadedFitted";
    /// <summary>The name its pad number is saved under (launch control, LC1).</summary>
    public string numberSaveKey = "PhobosLauncherNumber";
    /// <summary>The name the player gave its pad is saved under (LC1).</summary>
    public string nameSaveKey = "PhobosLauncherName";

    public CompProperties_PhobosLauncher() => compClass = typeof(CompPhobosLauncher);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (!parentDef.comps.Any(c => c is CompProperties_Refuelable)) yield return "a launcher is loaded as fuel, so it needs a CompProperties_Refuelable";
        if (saveKey.NullOrEmpty()) yield return "a launcher needs a saveKey";
        if (fittedSaveKey.NullOrEmpty() || fittedSaveKey == saveKey) yield return "a launcher needs a fittedSaveKey of its own";
        if (numberSaveKey.NullOrEmpty() || nameSaveKey.NullOrEmpty() || numberSaveKey == nameSaveKey) yield return "a launcher needs a numberSaveKey and a nameSaveKey of their own";
    }
}

/// <summary>
/// A comp on a payload item that names the parts fitted to it before launch (Framework 0.617.0): a launcher with <see cref="CompPhobosLauncher"/>
/// asks the item's comps as it is loaded, and the thing in orbit keeps their Def names (<see cref="WorldObject_PhobosSpaceThing.Has"/>). The
/// Framework's building upgrades comp is one, so upgrades fitted to an item go up with it; the kit names nothing of the upgrades itself.
/// </summary>
public interface IPhobosFittedParts
{
    /// <summary>The parts fitted to it now.</summary>
    IEnumerable<Def> FittedParts { get; }
    /// <summary>Fits again, to an item just taken out of a launcher, the parts it went in with, by their Def names (Framework 0.871.0). A comp puts back only
    /// those that are its own; one that does not answer leaves them off.</summary>
    void PutBack(IReadOnlyCollection<string> parts) { }
    /// <summary>Why it is not to be loaded into a launcher yet, in words, or null (Framework 0.885.0): upgrades still in its queue.</summary>
    string? NotReady => null;
}

/// <summary>
/// A part for any building that launches things into orbit (D'thorga Framework 0.598.0, the satellite kit's SK8). Its payload is loaded as its
/// fuel (its refuelable comp), so colonists haul it in like any fuel; the item loaded is noted as it goes in, since the game's refuel keeps only
/// a count. It says why it cannot launch, and launches. Buttons, letters and what a launch means are the mod's: derive from it.
/// <para>Each has a <b>pad number</b> of its own among the launchers of its map, and a name the player may give it (LC1 in
/// docs/development/launch-control.md): <see cref="PadLabel"/> says both. The number is given once, in the order they were built, and saved.</para>
/// <para>It is a launch point (<see cref="IPhobosLaunchPoint"/>, Framework 0.846.0, LC7a), so a planned mission may launch from it: a mod whose launch
/// does more than the kit's overrides <see cref="LaunchFor"/>.</para>
/// </summary>
public class CompPhobosLauncher : ThingComp, IRenameable, IPhobosLaunchPoint, INumberedPad
{
    /// <summary>Its pad number; 0 until it is given.</summary>
    int number;
    /// <summary>The name the player gave its pad, or null.</summary>
    string? padName;
    ThingDef? loaded;
    /// <summary>The Def names of the parts fitted to the item loaded (Framework 0.617.0), which the game's refuel uses up with it.</summary>
    List<string> loadedFitted = new();

    public CompProperties_PhobosLauncher Props => (CompProperties_PhobosLauncher)props;

    /// <summary>Notes the item a colonist loads, with nothing fitted to it.</summary>
    public void NoteLoaded(ThingDef item)
    {
        loaded = item;
        loadedFitted = new List<string>();
    }

    /// <summary>Notes the item a colonist loads, and the parts its comps say are fitted to it (<see cref="IPhobosFittedParts"/>, Framework
    /// 0.617.0), which go up with it.</summary>
    public void NoteLoaded(Thing item)
    {
        NoteLoaded(item.def);
        loadedFitted = PartsOn(item);
    }

    /// <summary>The Def names of the parts fitted to an item now, as its comps say them (<see cref="IPhobosFittedParts"/>).</summary>
    public static List<string> PartsOn(Thing item)
    {
        var fitted = new List<string>();
        if (item is not ThingWithComps withComps) return fitted;
        foreach (ThingComp comp in withComps.AllComps)
            if (comp is IPhobosFittedParts parts)
                foreach (Def def in parts.FittedParts)
                    if (def != null && !fitted.Contains(def.defName)) fitted.Add(def.defName);
        return fitted;
    }

    /// <summary>The Def names of the parts fitted to the payload loaded now (Framework 0.617.0); none when nothing is loaded or nothing was fitted.</summary>
    public IReadOnlyList<string> LoadedFitted => loadedFitted;

    /// <summary>The item loaded and noted, or null.</summary>
    protected ThingDef? Noted => loaded;

    /// <summary>The payload loaded now, the default where none was noted; null when nothing is loaded.</summary>
    public ThingDef? LoadedPayload => parent.TryGetComp<CompRefuelable>() is { Fuel: >= 1f } ? loaded ?? Props.defaultPayload : null;

    /// <summary>Whether what is loaded now was noted as it went in; false: nothing is loaded, or it reads as the default payload.</summary>
    public bool LoadNoted => loaded != null && LoadedPayload != null;

    /// <summary>
    /// Its pad number among the launch points of its map (LC1), from 1. An older save's launchers are numbered the first time one is asked, in the order
    /// they were built. 0 only for one that stands on no map and never had a number.
    /// </summary>
    public int PadNumber
    {
        get
        {
            if (number <= 0 && parent.Map is { } map) LaunchPoints.GiveNumbers(map);
            return number;
        }
    }

    /// <summary>Its number, with the name the player gave it: "3" or "3 · Gamma".</summary>
    public string PadLabel => padName.NullOrEmpty() ? PadNumber.ToString()
        : "PhobosSpace_PadLabel".Translate(PadNumber.Named("NUMBER"), padName.Named("NAME")).Resolve();

    /// <summary>The name the player gave its pad, empty for none; an empty one takes the name away.</summary>
    public string RenamableLabel { get => padName ?? ""; set => padName = value.NullOrEmpty() ? null : value.Trim(); }
    public string BaseLabel => PadNumber.ToString();
    public string InspectLabel => PadLabel;

    /// <summary>A button that names its pad, for a mod's launcher to show beside its own.</summary>
    protected Command_Action RenamePadButton() => new()
    {
        defaultLabel = "PhobosSpace_RenamePadLabel".Translate(),
        defaultDesc = "PhobosSpace_RenamePadDesc".Translate(PadNumber.Named("NUMBER")),
        icon = TexButton.Rename,
        action = () => Find.WindowStack.Add(new Dialog_RenameLaunchPad(this)),
    };

    // ===== Taking the load out (Framework 0.871.0) =====

    bool IPhobosLaunchPoint.CanTakeOut => true;

    /// <summary>
    /// Sets what it holds down beside it, with the parts fitted to it, and stops colonists loading it again until the player lets them. The game's refuel uses the
    /// item up, so what comes out is one made anew: its wear is not remembered. Its words, or null when nothing came out.
    /// </summary>
    public string? TakeOut()
    {
        if (LoadedPayload is not { } payload || parent.Map is not { } map || parent.TryGetComp<CompRefuelable>() is not { } store) return null;
        Thing item = ThingMaker.MakeThing(payload);
        if (loadedFitted.Count > 0 && item is ThingWithComps withComps)
            foreach (ThingComp comp in withComps.AllComps)
                if (comp is IPhobosFittedParts fitted) fitted.PutBack(loadedFitted);
        if (!GenPlace.TryPlaceThing(item, parent.Position, map, ThingPlaceMode.Near)) return null;
        store.allowAutoRefuel = false;
        store.ConsumeFuel(1f);
        TakeLoaded();
        return "PhobosSpace_TakenOut".Translate(payload.label.Named("LOAD"), PadName.Named("PAD")).Resolve();
    }

    /// <summary>A button that takes its load out, for a mod's launcher to show beside its own, with the mod's word for what it launches.</summary>
    protected Command_Action TakeOutButton(string label, string desc)
    {
        var button = new Command_Action { defaultLabel = label, defaultDesc = desc, icon = LaunchIcons.Unload, action = () => LaunchPoints.TakeOut(this) };
        if (LaunchPoints.TakeOutRefusal(this) is { } why) button.Disable(why);
        return button;
    }

    int INumberedPad.GivenNumber { get => number; set => number = value; }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        // Its number too, unless a save is loading: those are numbered when first asked.
        LaunchPoints.Add(this, parent.Map, respawningAfterLoad);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        LaunchPoints.Remove(this, map);
    }

    // ===== A launch point (LC7a) =====

    Thing IPhobosLaunchPoint.Owner => parent;
    int IPhobosLaunchPoint.Slot => 0;
    PlanetTile IPhobosLaunchPoint.Tile => parent.Map?.Tile ?? PlanetTile.Invalid;
    ThingDef? IPhobosLaunchPoint.Held => LoadedPayload;
    IReadOnlyCollection<string>? IPhobosLaunchPoint.HeldParts => loadedFitted;

    /// <summary>What its pad is called inside a sentence: "pad 3". A mod gives its own word.</summary>
    public virtual string PadName => "PhobosSpace_PadName".Translate(PadLabel.Named("PAD")).Resolve();

    /// <summary>The one item it is to be loaded with, or null for any: the kit's launcher takes any its fuel filter allows.</summary>
    public virtual ThingDef? ChosenLoad => null;

    /// <summary>Whether a mission may choose its load. Not by default: the game loads the nearest item its fuel filter allows, so a mod that can choose one
    /// overrides this, <see cref="ChosenLoad"/> and <see cref="AskFor"/>.</summary>
    public virtual bool FreeToAsk => false;

    /// <summary>Chooses its load for a mission (LC11a); nothing by default.</summary>
    public virtual void AskFor(ThingDef item) { }

    /// <summary>Whether this item could be launched from it: its fuel filter allows it, and it goes into orbit.</summary>
    public virtual bool CanTake(ThingDef item) =>
        PhobosSpacePayload.KindOf(item) != null && parent.TryGetComp<CompRefuelable>()?.Props.fuelFilter.Allows(item) == true;

    /// <summary>What a launch waits on, in the order <see cref="Block"/> asks it, each with its words where it holds the launch.</summary>
    public IEnumerable<LaunchCheck> Checks()
    {
        foreach (LaunchBlock block in Asked)
        {
            bool holds = Holds(block);
            yield return new LaunchCheck(block.ToString(), holds ? Says(block) : null, LabelOf(block));
            if (holds && block == LaunchBlock.NoMap) yield break;
        }
    }

    /// <summary>Launches what it holds for a planned mission (LC9a), on its heading or into its slot; false when it cannot. A mod whose launch sends
    /// letters or sets up its thing overrides it.</summary>
    public virtual bool LaunchFor(PhobosMission mission) =>
        mission is PhobosOrbitMission orbit && Launch<WorldObject_PhobosSpaceThing>(orbit.headingDegrees * Mathf.Deg2Rad, orbit.slotDegrees) != null;

    static int selectedFrame = -1;
    static bool selected;

    /// <summary>Whether its pad's number is drawn on the map now: while a launcher is selected. Worked out once a frame.</summary>
    protected virtual bool ShowsPadLabel
    {
        get
        {
            if (selectedFrame == Time.frameCount) return selected;
            selectedFrame = Time.frameCount;
            selected = Find.Selector.SelectedObjectsListForReading.Any(static one => one is ThingWithComps thing && thing.GetComp<CompPhobosLauncher>() != null);
            return selected;
        }
    }

    /// <summary>Draws its pad's number and name on the colony map. The game asks only things whose Def has <c>drawGUIOverlay</c> on.</summary>
    public override void DrawGUIOverlay()
    {
        base.DrawGUIOverlay();
        if (parent.Faction == Faction.OfPlayer && ShowsPadLabel) GenMapUI.DrawThingLabel(parent, PadLabel);
    }

    /// <summary>The payload noted, taken out as it is launched.</summary>
    public ThingDef? TakeLoaded()
    {
        ThingDef? item = loaded;
        loaded = null;
        loadedFitted = new List<string>();
        return item;
    }

    /// <summary>Why it cannot launch now, as a reason; <see cref="LaunchBlock.None"/>: it can.</summary>
    public LaunchBlock Block()
    {
        foreach (LaunchBlock block in Asked) if (Holds(block)) return block;
        return LaunchBlock.None;
    }

    /// <summary>The reasons, in the order they are asked.</summary>
    static readonly LaunchBlock[] Asked =
        { LaunchBlock.NoMap, LaunchBlock.NotOnGround, LaunchBlock.NotLoaded, LaunchBlock.NotFuelled, LaunchBlock.NoPower, LaunchBlock.Roofed, LaunchBlock.Weather };

    /// <summary>Whether one reason holds a launch now. Those after <see cref="LaunchBlock.NoMap"/> need a map.</summary>
    bool Holds(LaunchBlock block) => parent.Map is not { } map ? block == LaunchBlock.NoMap : block switch
    {
        LaunchBlock.NotOnGround => !WorldPlaces.OnSurface(map.Tile),
        LaunchBlock.NotLoaded => parent.TryGetComp<CompRefuelable>() is not { Fuel: >= 1f },
        LaunchBlock.NotFuelled => FirstShort() != null,
        LaunchBlock.NoPower => parent.TryGetComp<CompPowerTrader>() is { PowerOn: false },
        LaunchBlock.Roofed => parent.OccupiedRect().Cells.Any(c => c.Roofed(map)),
        LaunchBlock.Weather => WeatherNow(map).Hold != LaunchHold.None,
        _ => false,
    };

    /// <summary>The first comp of its that a launch needs and that is not ready (Framework 0.669.0); null when none is short.</summary>
    IPhobosLaunchNeeds? FirstShort()
    {
        if (parent is not ThingWithComps withNeeds) return null;
        foreach (ThingComp comp in withNeeds.AllComps) if (comp is IPhobosLaunchNeeds { Ready: false } need) return need;
        return null;
    }

    /// <summary>The weather at the pad now, as the launch rules read it: what holds it, and the figures that say why.</summary>
    public (LaunchHold Hold, double SinceLightning, double Knots, float Celsius) WeatherNow(Map map)
    {
        if (Props.weather is not { } limits) return (LaunchHold.None, double.PositiveInfinity, 0.0, 0f);
        double since = LaunchWeather.MinutesSinceAnyLightning(map);
        double knots = WindRule.KnotsForGameWind(map.windManager.WindSpeed);
        float celsius = map.mapTemperature.OutdoorTemp;
        LaunchHold hold = LaunchRule.Hold(limits.lightning, since, knots, limits.windKnots, celsius, Props.look?.propellant?.coldestCelsius ?? -273f);
        return (hold, since, knots, celsius);
    }

    /// <summary>The weather's hold in words, for the button and a planned launch's message.</summary>
    protected string WeatherSays()
    {
        if (parent.Map is not { } map) return "";
        var now = WeatherNow(map);
        return now.Hold switch
        {
            LaunchHold.Lightning => "PhobosSpace_HoldLightning".Translate(LaunchRule.LightningMinutesLeft(now.SinceLightning).Named("MINUTES")).Resolve(),
            LaunchHold.Wind => "PhobosSpace_HoldWind".Translate(now.Knots.ToString("0").Named("WIND"), Props.weather!.windKnots.ToString("0").Named("LIMIT")).Resolve(),
            LaunchHold.Cold => "PhobosSpace_HoldCold".Translate(now.Celsius.ToStringTemperature("F0").Named("TEMP"), Props.look!.propellant!.label.Named("PROPELLANT"),
                Props.look.propellant.coldestCelsius.ToStringTemperature("F0").Named("LIMIT")).Resolve(),
            _ => "",
        };
    }

    /// <summary>Why it cannot launch now, in words, or null. A mod gives its own words by overriding <see cref="Says"/>.</summary>
    public string? Refusal() => Block() is var block and not LaunchBlock.None ? Says(block) : null;

    /// <summary>A reason in words: the kit's own plain ones by default.</summary>
    /// <summary>The short word a lamp shows for a check (Framework 0.847.0, LC14b).</summary>
    protected virtual string LabelOf(LaunchBlock block) => block switch
    {
        LaunchBlock.NoMap => "PhobosSpace_Check_NoMap".Translate().Resolve(),
        LaunchBlock.NotOnGround => "PhobosSpace_Check_NotOnGround".Translate().Resolve(),
        LaunchBlock.NotLoaded => "PhobosSpace_Check_NotLoaded".Translate().Resolve(),
        LaunchBlock.NotFuelled => "PhobosSpace_Check_NotFuelled".Translate().Resolve(),
        LaunchBlock.NoPower => "PhobosSpace_Check_NoPower".Translate().Resolve(),
        LaunchBlock.Roofed => "PhobosSpace_Check_Roofed".Translate().Resolve(),
        LaunchBlock.Weather => "PhobosSpace_Check_Weather".Translate().Resolve(),
        _ => block.ToString(),
    };

    protected virtual string Says(LaunchBlock block) => block switch
    {
        LaunchBlock.NoMap => "PhobosSpace_NoMap".Translate().Resolve(),
        LaunchBlock.NotOnGround => "PhobosSpace_NotOnGround".Translate().Resolve(),
        LaunchBlock.NotLoaded => "PhobosSpace_NotLoaded".Translate().Resolve(),
        LaunchBlock.NotFuelled => FirstShort()?.ShortSays() ?? "",
        LaunchBlock.NoPower => "PhobosSpace_NoPower".Translate().Resolve(),
        LaunchBlock.Roofed => "PhobosSpace_Roofed".Translate().Resolve(),
        LaunchBlock.Weather => WeatherSays(),
        _ => "",
    };

    /// <summary>
    /// Launches what is loaded: it is spent from the launcher, goes up as its kind's world object over the launcher's tile, and the rocket rises
    /// with smoke (by its <see cref="CompProperties_PhobosLauncher.look"/> where it names one). Null, and nothing spent, when it cannot (<see cref="Refusal"/> says why) or the payload names no kind. Messages and letters
    /// are the caller's. The parts fitted to the payload go up with it (<see cref="WorldObject_PhobosSpaceThing.Fitted"/>, Framework 0.617.0),
    /// set before <paramref name="prepare"/> runs.
    /// </summary>
    public T? Launch<T>(float headingRadians, float slotDegrees = 0f, Action<T, ThingDef>? prepare = null) where T : WorldObject_PhobosSpaceThing
    {
        if (Block() != LaunchBlock.None) return null;
        ThingDef? payload = loaded ?? Props.defaultPayload;
        if (PhobosSpacePayload.KindOf(payload) is not { } kind) return null;
        Map map = parent.Map;
        List<string> fitted = loadedFitted;
        parent.TryGetComp<CompRefuelable>().ConsumeFuel(1f);
        // Framework 0.669.0 (FD3): its rocket burns what its stores hold.
        if (parent is ThingWithComps withNeeds) foreach (ThingComp comp in withNeeds.AllComps) if (comp is IPhobosLaunchNeeds need) need.Spend();
        TakeLoaded();
        T thing = Orbit.Launch<T>(kind, map.Tile, headingRadians, slotDegrees, prepare: one =>
        {
            one.Fit(fitted);
            prepare?.Invoke(one, payload!);
        });
        if (Props.look is { } look)
        {
            // Framework 0.636.0 (LK10): the launch kit plays it, with the launcher's hatch or backblast where it has one.
            LaunchKit.PlayFrom(parent, look, Props.bodyTexPath.NullOrEmpty() ? null : LaunchKit.BodyMaterial(Props.bodyTexPath));
            return thing;
        }
        if (Props.rocket != null) SkyfallerMaker.SpawnSkyfaller(Props.rocket, parent.Position, map);
        for (int i = 0; i < 12; i++) FleckMaker.ThrowSmoke(parent.TrueCenter() + new Vector3(Rand.Range(-1.5f, 1.5f), 0f, Rand.Range(-1.5f, 1.5f)), map, 2.5f);
        FleckMaker.ThrowLightningGlow(parent.TrueCenter(), map, 3f);
        return thing;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Defs.Look(ref loaded, Props.saveKey);
        Scribe_Collections.Look(ref loadedFitted, Props.fittedSaveKey, LookMode.Value);
        Scribe_Values.Look(ref number, Props.numberSaveKey);
        Scribe_Values.Look(ref padName, Props.nameSaveKey);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) loadedFitted ??= new List<string>();
    }
}

/// <summary>The game's rename window for a launch pad (LC1). An empty name leaves only its number.</summary>
public class Dialog_RenameLaunchPad : Dialog_Rename<CompPhobosLauncher>
{
    public Dialog_RenameLaunchPad(CompPhobosLauncher launcher) : base(launcher) { }

    protected override AcceptanceReport NameIsValid(string name) => true;
}

/// <summary>
/// Notes which item a colonist loads into a launcher (Radio 0.106.0; in the satellite kit since Framework 0.598.0, SK8). A launcher takes its
/// payload as fuel, and the game's refuel keeps only a count, so a prefix (before the items are used up) tells the launcher the item. Nothing
/// else is changed; any other refuelable is left alone at the cost of one comp lookup.
/// </summary>
[HarmonyPatch(typeof(CompRefuelable), nameof(CompRefuelable.Refuel), new[] { typeof(List<Thing>) })]
public static class LauncherLoadPatch
{
    public static void Prefix(CompRefuelable __instance, List<Thing> fuelThings)
    {
        if (fuelThings is not { Count: > 0 } || __instance.parent.TryGetComp<CompPhobosLauncher>() is not { } launcher) return;
        // Framework 0.617.0: the item itself, so what was fitted to it is noted too.
        launcher.NoteLoaded(fuelThings[0]);
    }
}

/// <summary>
/// Lightning over a map, as the launch rules need it (Framework 0.663.0): how long since the weather last had lightning in it. A weather has lightning
/// when it makes the game's lightning flashes or strikes; the weather before the present one counts from when the present one began. A flashstorm is a
/// game condition beside the weather, with strikes of its own, and is asked for apart (Framework 0.914.3).
/// <para>Cost: one look at a weather's event makers the first time it is asked about, then a dictionary read.</para>
/// </summary>
public static class LaunchWeather
{
    static readonly Dictionary<WeatherDef, bool> stormy = new();

    public static bool HasLightning(WeatherDef? weather)
    {
        if (weather == null) return false;
        if (!stormy.TryGetValue(weather, out bool has))
        {
            has = weather.eventMakers?.Any(static m => m.eventClass != null && typeof(WeatherEvent_LightningFlash).IsAssignableFrom(m.eventClass)) == true;
            stormy[weather] = has;
        }
        return has;
    }

    /// <summary>
    /// How many hours a map's thunderstorm is from it (Framework 0.914.0, for its static on HF radios): 0 while it storms or a flashstorm stands over
    /// it, more the longer ago its last weather with lightning ended, or the longer until one held by its weather station begins; infinite with none.
    /// </summary>
    public static double HoursFromLightning(Map map)
    {
        WeatherManager weather = map.weatherManager;
        if (HasLightning(weather.curWeather) || Flashstorm(map)) return 0.0;
        double hours = MinutesSinceLightning(map) / 60.0;
        if (Forecasts.MapComponent_PhobosForecast.For(map)?.LightningBegins is { } begins)
            hours = Math.Min(hours, Math.Max(begins - Find.TickManager.TicksGame, 0) / (double)GenDate.TicksPerHour);
        return hours;
    }

    /// <summary>Whether a flashstorm stands over this map (Framework 0.914.3), from the storyteller, a psycast or another mod.</summary>
    public static bool Flashstorm(Map map)
    {
        List<GameCondition> conditions = map.gameConditionManager.ActiveConditions;
        for (int i = 0; i < conditions.Count; i++) if (conditions[i] is GameCondition_Flashstorm) return true;
        return false;
    }

    /// <summary>Which part of a flashstorm holds a launch, for the test list's notes: "during", "after", or null where the weather itself does.</summary>
    public static string? FlashstormHolds(Map map) => Flashstorm(map) ? "during" : MinutesSinceLightning(map) >= LaunchRule.LightningHoldMinutes ? "after" : null;

    /// <summary>
    /// Game minutes since any lightning over this map, a flashstorm's too (Framework 0.914.3; the owner's card of 28 Dec 2026, "Hold, and 30 min after"):
    /// what a launch waits for. A flashstorm strikes every 8 to 20 game minutes, so it counts as 0 for as long as it stands.
    /// </summary>
    public static double MinutesSinceAnyLightning(Map map) => Flashstorm(map) ? 0.0
        : Math.Min(MinutesSinceLightning(map), LaunchRule.MinutesSinceFlashstorm(Find.TickManager.TicksGame, Forecasts.WeatherPlace.RainFrom(map.weatherDecider), GenDate.TicksPerHour));

    /// <summary>Game minutes since the weather had lightning in it, leaving flashstorms out; 0 while it storms, infinite when neither this weather nor the
    /// one before had any. A launch asks <see cref="MinutesSinceAnyLightning"/>.</summary>
    public static double MinutesSinceLightning(Map map)
    {
        WeatherManager weather = map.weatherManager;
        if (HasLightning(weather.curWeather)) return 0.0;
        if (!HasLightning(weather.lastWeather)) return double.PositiveInfinity;
        return weather.curWeatherAge * 60.0 / GenDate.TicksPerHour;
    }
}

