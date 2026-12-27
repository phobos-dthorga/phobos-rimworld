using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Radio;

/// <summary>
/// The launch silo's comp (Radio 0.101.0; docs/development/radio-orbit-and-satellites.md, step 2). Since Radio 0.389.0 it is the satellite kit's
/// launcher part (SK8 in docs/development/satellite-kit.md), keeping the name its loaded satellite is saved under.
/// </summary>
public class CompProperties_SatelliteSilo : CompProperties_PhobosLauncher
{
    public CompProperties_SatelliteSilo()
    {
        compClass = typeof(CompSatelliteSilo);
        saveKey = "PhobosSiloLoaded";
    }
}

/// <summary>
/// The silo's Launch satellite button: presentation only, it asks <see cref="Satellites"/> why not, and delegates the launch there.
/// The satellite is loaded as the silo's fuel (its refuelable comp), so colonists haul it in like any fuel; the kit's launcher part notes it,
/// keeps it and launches it. Each silo has a number and may have a name, and the player may choose the one kind of satellite haulers bring to it (LC1
/// and LC6a in docs/development/launch-control.md).
/// </summary>
public class CompSatelliteSilo : CompPhobosLauncher
{
    /// <summary>The one kind of satellite haulers bring to it; null: any, as every silo built before the choice takes.</summary>
    ThingDef? takes;

    /// <summary>The kind loaded now, the plain satellite where none was noted (Radio 0.240.0, for a planned launch).</summary>
    public ThingDef? LoadedKind => LoadedPayload;

    /// <summary>The one kind of satellite haulers bring to it, or null for any (LC6a).</summary>
    public ThingDef? Takes => takes;

    /// <summary>The satellites it could be told to take: those its fuel filter allows.</summary>
    public IEnumerable<ThingDef> CouldTake =>
        parent.TryGetComp<CompRefuelable>()?.Props.fuelFilter.AllowedThingDefs.OrderBy(static def => def.label) ?? Enumerable.Empty<ThingDef>();

    /// <summary>Chooses which satellite haulers bring to it, null for any. One already loaded stays until it is launched; a hauler on the way with
    /// another kind is called off.</summary>
    public void Choose(ThingDef? kind)
    {
        takes = kind;
        if (kind == null || parent.Map is not { } map) return;
        foreach (Pawn pawn in map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer).ToList())
            if (pawn.jobs?.curDriver is JobDriver_Refuel && pawn.CurJob.targetA.Thing == parent && pawn.CurJob.targetB.Thing is { } bringing && bringing.def != kind)
                pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
    }

    // ===== For a planned launch (Radio 0.537.0; LC7a and LC11a in docs/development/launch-control.md) =====

    public override string PadName => SiloLines.Name(parent as Building);

    public override ThingDef? ChosenLoad => takes;

    /// <summary>Whether a mission may choose its load: empty, taking any satellite, the player's, and kept filled by haulers.</summary>
    public override bool FreeToAsk => takes == null && parent.Faction == Faction.OfPlayer && parent.TryGetComp<CompRefuelable>() is { Fuel: < 1f, allowAutoRefuel: true };

    public override void AskFor(ThingDef item) => Choose(item);

    /// <summary>Launches for a planned mission, with the satellite's own letter and its line in the log.</summary>
    public override bool LaunchFor(PhobosMission mission)
    {
        if (mission is not PhobosOrbitMission orbit || parent is not Building silo) return false;
        if (!Satellites.TryLaunch(silo, orbit.headingDegrees * Mathf.Deg2Rad, orbit.slotDegrees, LaunchedBy.Plan)) return false;
        if (Seen.Wants("radio.satellite-plan-launch", silo)) Seen.Note("radio.satellite-plan-launch", silo, orbit.item!.label);
        return true;
    }

    public override string? CompInspectStringExtra()
    {
        if (!parent.Spawned) return null;
        string text = SiloLines.Name(parent as Building).CapitalizeFirst();
        if (LoadedKind is { } loaded) text += "\n" + "PhobosRadioSat_LoadedKind".Translate(SiloLines.Package(loaded, LoadedFitted).CapitalizeFirst().Named("KIND")).Resolve();
        if (takes != null) text += "\n" + "PhobosSatSilo_TakesOnly".Translate(takes.label.Named("KIND")).Resolve();
        // Radio 0.553.0: the one it takes is here, but not ready (UQ10).
        if (LoadedKind == null && LauncherLoading.HeldBack(parent.Map, takes) is { } held) text += "\n" + held.CapitalizeFirst() + ".";
        return text;
    }

    static int plannerFrame = -1;
    static bool plannerOpen;

    /// <summary>Its number is drawn on the map while a silo is selected or launch control is open (LC1, LC22). Worked out once a frame.</summary>
    protected override bool ShowsPadLabel
    {
        get
        {
            if (base.ShowsPadLabel) return true;
            if (plannerFrame != Time.frameCount) (plannerFrame, plannerOpen) = (Time.frameCount, UI.Window_LaunchControl.Showing);
            return plannerOpen;
        }
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Defs.Look(ref takes, "PhobosSiloTakes");
    }

    /// <summary>Why it cannot launch, in the silo's own words.</summary>
    protected override string Says(LaunchBlock block) => block switch
    {
        LaunchBlock.NoMap => "PhobosRadioSat_NoMap".Translate().Resolve(),
        LaunchBlock.NotOnGround => "PhobosRadioSat_NotOnGround".Translate().Resolve(),
        LaunchBlock.NotLoaded => "PhobosRadioSat_NotLoaded".Translate().Resolve(),
        LaunchBlock.NoPower => "PhobosRadioSat_NoPower".Translate().Resolve(),
        LaunchBlock.Roofed => "PhobosRadioSat_Roofed".Translate().Resolve(),
        LaunchBlock.Weather => HeldForWeather(),
        _ => base.Says(block),
    };

    /// <summary>The kit's words for a weather hold (Radio 0.454.0), with the seen-in-play note kept here, where the radio's notes are.</summary>
    string HeldForWeather()
    {
        if (parent.Map is { } map && WeatherNow(map) is var now)
        {
            if (Seen.Wants("radio.launch-hold", parent, now.Hold.ToString()))
                Seen.Note("radio.launch-hold", parent, now.Knots.ToString("0") + " kt, " + now.Celsius.ToString("0") + " °C", now.Hold.ToString());
            // Radio 0.564.1: a flashstorm's own hold, while it lasts and after it, told from a thunderstorm's.
            if (now.Hold == LaunchHold.Lightning && LaunchWeather.FlashstormHolds(map) is { } when && Seen.Wants("radio.launch-flashstorm", parent, when))
                Seen.Note("radio.launch-flashstorm", parent, now.SinceLightning.ToString("0") + " min", when);
        }
        return WeatherSays();
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent is not Building silo || parent.Faction != Faction.OfPlayer) yield break;
        var launch = new Phobos.Framework.Guide.Command_PhobosGuided(parent.def)
        {
            defaultLabel = "PhobosRadioSat_LaunchLabel".Translate(),
            defaultDesc = "PhobosRadioSat_LaunchDesc".Translate(),
            icon = UI.SatelliteTextures.Launch,
            action = () => Satellites.Launch(silo, by: LaunchedBy.SiloButton),
        };
        if (Satellites.LaunchRefusal(silo) is { } why) launch.Disable(why);
        yield return launch;
        yield return new Command_Action
        {
            defaultLabel = "PhobosSatSilo_LoadLabel".Translate((takes?.label ?? "PhobosSatSilo_Any".Translate().Resolve()).Named("KIND")),
            defaultDesc = "PhobosSatSilo_LoadDesc".Translate(),
            icon = LaunchIcons.ChooseLoad,
            action = OfferLoads,
        };
        yield return TakeOutButton("PhobosSatSilo_UnloadLabel".Translate(), "PhobosSatSilo_UnloadDesc".Translate());
        yield return RenamePadButton();
        // Radio 0.103.0: when each satellite next passes over each home.
        yield return UI.Window_SatellitePasses.Button();
        // Radio 0.238.0 (SPL5): the planner.
        yield return UI.Window_LaunchControl.Button();
    }

    void OfferLoads()
    {
        var options = new List<FloatMenuOption> { new("PhobosSatSilo_Any".Translate().CapitalizeFirst(), () => Order(null)) };
        foreach (ThingDef kind in CouldTake) options.Add(new FloatMenuOption(kind.LabelCap, () => Order(kind), kind));
        Find.WindowStack.Add(new FloatMenu(options));
    }

    /// <summary>The player's choice of load: colonists may bring it from now on, so a silo unloaded before (which stops them) is filled again.</summary>
    void Order(ThingDef? kind)
    {
        Choose(kind);
        if (parent.TryGetComp<CompRefuelable>() is { } store) store.allowAutoRefuel = true;
    }
}
