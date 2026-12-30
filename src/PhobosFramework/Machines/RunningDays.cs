using System.Collections.Generic;
using HarmonyLib;
using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using RimWorld;
using Verse;

namespace Phobos.Framework.Machines;

// Framework 0.902.0 (docs/development/machine-systems.md, MS17 to MS20; slice ms-s10): our own buildings break down by how long they have run, not by the
// game's dice, while the player has "Machines break down by use, not by chance" on (off by default, the owner's card ms-breakdowns-start, 23 Dec 2026).

/// <summary>Which buildings follow their running days: asked here and nowhere else, so letting the game's or another mod's in is one changed answer.</summary>
[StaticConstructorOnStartup]
public static class RunningDays
{
    /// <summary>The package IDs that are ours begin so.</summary>
    const string Ours = "phobosdthorga.";
    public const string TimingLabel = "running days";

    /// <summary>Whether the player has it on.</summary>
    public static bool On => FrameworkMod.Settings.breakdownsByUse;

    static RunningDays()
    {
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (Follows(def)) def.comps.Add(new CompProperties { compClass = typeof(CompPhobosRunningDays) });
        }
        PhobosTiming.AddCounter(static counted =>
        {
            foreach (Map map in Find.Maps)
            {
                int here = MapRegistry<CompPhobosRunningDays>.On(map).Count;
                if (here > 0) counted[TimingLabel] = (counted.TryGetValue(TimingLabel, out int had) ? had : 0) + here;
            }
        });
    }

    /// <summary>Ours, and one the game would roll for (the owner's card ms-breakdowns-by-use, 23 Dec 2026: "Ours first").</summary>
    static bool Follows(ThingDef def)
    {
        if (def.modContentPack?.PackageId?.StartsWith(Ours, System.StringComparison.OrdinalIgnoreCase) != true || def.comps == null) return false;
        foreach (CompProperties props in def.comps)
        {
            if (props?.compClass != null && typeof(CompBreakdownable).IsAssignableFrom(props.compClass)) return true;
        }
        return false;
    }
}

/// <summary>
/// How long a building of ours has run, and what follows (slice ms-s10). It has no tick: the game's own pass over what can break down, every 1,041 ticks, looks
/// at it in place of its dice (<see cref="RunningDaysPatch"/>). The days are counted whether or not the setting is on, so switching it either way needs no
/// guess and does no harm: with it off the game's dice decide, and a repair begins a new life as it does with it on.
/// </summary>
public class CompPhobosRunningDays : ThingComp
{
    /// <summary>Ticks it has run in this life, hard use counted for more.</summary>
    double run;
    /// <summary>How often it has been put right, by a repair or a service.</summary>
    int lives;
    /// <summary>Whether its life was begun: at its making, or part-way through for a building from before.</summary>
    bool begun;
    /// <summary>Seen broken down since its last life began: once it runs again, that was a repair.</summary>
    bool failed;
    RunningDaysService? service;
    bool registered;   // whether the service stands on the map's list; worked out, not saved

    public double Life => RunningLifeRule.Life(parent.thingIDNumber, lives);
    public double Run => failed ? 0 : run;
    public int Lives => lives;

    /// <summary>One whose own machine wears is worn by that, not twice (MS18); with wear switched off its days count instead.</summary>
    bool WearsByItsMachine
    {
        get
        {
            if (MachineWear.Factor <= 0 || parent.GetComp<CompPhobosMachine>() is not { } machine) return false;
            foreach (PhobosBuildingSystemDef system in machine.Props.systems)
            {
                foreach (Phobos.VehicleSystems.QuantitySpec quantity in system.quantities)
                {
                    if (quantity.wears != Phobos.VehicleSystems.QuantityWear.None) return true;
                }
            }
            return false;
        }
    }

    public override void PostPostMake()
    {
        base.PostPostMake();
        begun = true;
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        MapRegistry<CompPhobosRunningDays>.Add(parent.Map, this);
        // Framework 0.959.0: a service already begun is listed whether it is wanted or not, so the next look (Settle) takes an unwanted
        // one off and puts its steel down. Before, a save loaded with the setting off, or after it stopped wearing this way, left the
        // steel inside unseen: "listed" is not saved, so not wanted and not listed looked settled. Never put down from here: nothing is
        // spawned from PostSpawnSetup. A listed service that is not wanted asks for nothing.
        if (service is { Started: true })
        {
            registered = true;
            MapRegistry<IBuildingWork>.Add(parent.Map, service);
        }
        else Settle();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapRegistry<CompPhobosRunningDays>.Remove(map, this);
        if (service == null) return;
        if (registered) MapRegistry<IBuildingWork>.Remove(map, service);
        registered = false;
        // Lifted to be set down again, a service begun goes along (Framework 0.959.0); PostSpawnSetup lists it again.
        if (!BuildingWorks.GoesAlong(parent)) service.StopWork(map);
    }

    /// <summary>The game's pass reached it. True when the dice are to be left alone: the setting is on.</summary>
    public bool Look(CompBreakdownable breakdown)
    {
        using (PhobosTiming.Measure(RunningDays.TimingLabel))
        {
            if (!begun)
            {
                begun = true;
                run = RunningLifeRule.StartsAt(parent.thingIDNumber, Life);
            }
            if (breakdown.BrokenDown)
            {
                failed = true;
                Settle();
                return RunningDays.On;
            }
            if (failed) NewLife();
            if (WearsByItsMachine)
            {
                Settle();
                return RunningDays.On;
            }
            if (parent.GetComp<CompPowerTrader>() is not { PowerOn: false })
                run += RunningLifeRule.Aged(BreakdownManager.CheckIntervalTicks, parent.AmbientTemperature);
            if (RunningLifeRule.Fails(run, Life))
            {
                // With the setting off the dice stand in for the end of a life: a new one begins, so switching it on later breaks nothing at once.
                if (!RunningDays.On) NewLife();
                else
                {
                    failed = true;
                    if (Seen.Wants("machines.breakdown-by-use", parent))
                        Seen.Note("machines.breakdown-by-use", parent, "after " + Days(run) + " days", parent.def.defName, new List<KeyValuePair<string, double>> { new("share", run / Life) });
                    Settle();
                    breakdown.DoBreakdown();
                    return true;
                }
            }
            Settle();
            return RunningDays.On;
        }
    }

    static string Days(double ticks) => (ticks / GenDate.TicksPerDay).ToString("0");

    void NewLife()
    {
        lives++;
        run = 0;
        failed = false;
    }

    /// <summary>Whether a builder may service it now: the setting is on, and it is in the last tenth of its life.</summary>
    public bool WantsService => RunningDays.On && begun && !failed && !WearsByItsMachine && RunningLifeRule.WantsService(run, Life);

    /// <summary>Puts its service on the map's list of builders' work only while it is wanted.</summary>
    void Settle()
    {
        if (!parent.Spawned) return;
        bool wanted = WantsService;
        if (wanted == registered) return;
        registered = wanted;
        if (wanted) MapRegistry<IBuildingWork>.Add(parent.Map, service ??= new RunningDaysService(this));
        else if (service != null)
        {
            MapRegistry<IBuildingWork>.Remove(parent.Map, service);
            service.StopWork(parent.Map);
        }
    }

    /// <summary>A builder serviced it, or its whole plant had its turnaround (Framework 0.1027.0): a new life begins.</summary>
    public void Serviced()
    {
        if (Seen.Wants("machines.serviced-before-failing", parent))
            Seen.Note("machines.serviced-before-failing", parent, "at " + ((float)(run / Life)).ToStringPercent(), parent.def.defName, new List<KeyValuePair<string, double>> { new("share", run / Life) });
        NewLife();
    }

    /// <summary>Dev mode: stands it this far through its life.</summary>
    internal void SetShare(float share)
    {
        begun = true;
        failed = false;
        run = Life * share;
        Settle();
    }

    public override string? CompInspectStringExtra() =>
        WantsService ? "PhobosFramework_RunningDaysNear".Translate(RunningDaysService.Steel.Named("COUNT")).Resolve() : null;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref run, "PhobosRunningDays_Run");
        Scribe_Values.Look(ref lives, "PhobosRunningDays_Lives");
        Scribe_Values.Look(ref begun, "PhobosRunningDays_Begun");
        Scribe_Values.Look(ref failed, "PhobosRunningDays_Failed");
        if (Scribe.mode == LoadSaveMode.Saving && service is not { Started: true }) return;
        Scribe_Deep.Look(ref service, "PhobosRunningDays_Service", this);
    }

    [DebugAction(DebugCategory.Name, "Machines: set the running days of the selected building...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void SetDays() => DebugChoices.Open(Choices(), "Select one building of ours that can break down first.");

    static IEnumerable<FloatMenuOption> Choices()
    {
        if (Find.Selector.SingleSelectedThing is not ThingWithComps thing || thing.GetComp<CompPhobosRunningDays>() is not { } days) yield break;
        foreach (float share in new[] { 0f, 0.5f, 0.92f, 1f })
        {
            float now = share;
            yield return DebugChoices.Choice(now.ToStringPercent() + " of its life", () => days.SetShare(now));
        }
    }
}

/// <summary>A builder's service near the end of a building's life (MS20; the owner's card ms-breakdown-service, 23 Dec 2026: "Builders service it for a little steel").</summary>
public sealed class RunningDaysService : MendWork, IExposable
{
    /// <summary>What it takes [A]: less than the component and the lost time of a breakdown.</summary>
    public const int Steel = 10, WorkAmount = 700, Skill = 3;

    readonly CompPhobosRunningDays comp;   // the comp that holds it, given again at a load: not saved

    public RunningDaysService(CompPhobosRunningDays comp) => this.comp = comp;

    /// <summary>Something was brought or done, so it is worth saving.</summary>
    public bool Started => workDone > 0f || delivered.Count > 0;

    public override ThingWithComps Building => comp.parent;
    public override int SkillNeeded => Skill;
    public override float Progress => BuildingUpgradeRule.Progress(workDone, WorkAmount);
    public override bool ReadyForWork => comp.WantsService && Delivered(ThingDefOf.Steel) >= Steel;

    public override List<(ThingDef what, int count)> Missing() =>
        comp.WantsService ? MissingOf(new List<(ThingDef, int)> { (ThingDefOf.Steel, Steel) }) : new List<(ThingDef, int)>();

    public override bool Work(Pawn pawn, float amount)
    {
        if (!ReadyForWork) return false;
        workDone += amount;
        if (workDone < WorkAmount) return false;
        Finished();
        comp.Serviced();
        return true;
    }

    protected override void Cleared()
    {
    }

    public void ExposeData() => ExposeWork("workDone", "delivered");
}

/// <summary>
/// The game's check of one building that can break down, every 1,041 ticks: ours count their running days there, and with the setting on that decides in place of the
/// dice. Everything else goes to the game's own check, and to whatever another mod made of it, untouched. Cost: a byte read for a building that is not ours.
/// </summary>
[HarmonyPatch(typeof(CompBreakdownable), nameof(CompBreakdownable.CheckForBreakdown))]
public static class RunningDaysPatch
{
    public static bool Prefix(CompBreakdownable __instance) =>
        __instance.parent is not { Spawned: true } building || building.DefComp<CompPhobosRunningDays>() is not { } days || !days.Look(__instance);
}
