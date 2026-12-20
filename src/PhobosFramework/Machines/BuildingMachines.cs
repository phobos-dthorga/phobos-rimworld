using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using Phobos.VehicleSystems;
using RimWorld;
using Verse;

namespace Phobos.Framework.Machines;

// Framework 0.812.0 (docs/development/machine-systems.md, slice 4, MS12): a building's machine is one kind of thing to the rest of the game, whichever
// model runs inside it. A machine on the shared stock-and-flow model (CompPhobosMachine) and a Chemistry works (CompPhobosPlant, ProcessPlant inside)
// are both a building machine: named by the one alert, writing to the one log, mended by the one rule.

/// <summary>
/// What the rest of the game asks of any building machine of ours (MS10, MS12): what needs seeing to, and what its own lines in the building's log say.
/// A building may carry more than one (a generator hall with an asphalt day tank): each answers for itself, and they share the building's one log.
/// Registered on the map as it is set down, so the one alert walks one list.
/// </summary>
public interface IBuildingMachine
{
    /// <summary>The building it works in.</summary>
    ThingWithComps Building { get; }

    /// <summary>What needs seeing to now, a sentence each, added to <paramref name="into"/>; nothing when all is well, or the player switched it off.</summary>
    void Troubles(List<string> into);

    /// <summary>
    /// Whether a line of the building's log is one this machine wrote, and if so its words: null for a line about something it no longer has, which is
    /// passed over. A machine on the shared model answers last, for every line no other claims.
    /// </summary>
    bool Says(MachineLine line, out string? words);
}

/// <summary>The building's one log, read the same way wherever it is shown (Framework 0.812.0, MS10 and MS12).</summary>
public static class MachineLogWords
{
    /// <summary>
    /// What a line of a building's log says, or null for one to pass over: asked of each machine the building carries, the shared model's last, since
    /// it answers for every line.
    /// </summary>
    public static string? Of(ThingWithComps building, MachineLine line)
    {
        CompPhobosMachine? model = null;
        List<ThingComp> comps = building.AllComps;
        for (int i = 0; i < comps.Count; i++)
        {
            if (comps[i] is CompPhobosMachine machine) model = machine;
            else if (comps[i] is IBuildingMachine other && other.Says(line, out string? words)) return words;
        }
        return model != null && model.Says(line, out string? said) ? said : null;
    }

    /// <summary>What a line of a machine on the shared model says (Framework 0.631.0): words only, from its Defs and the language files.</summary>
    public static string Of(CompPhobosMachine machine, MachineLine line)
    {
        switch (line.stage)
        {
            case MachineLine.FittedStage:
                return "PhobosFramework_MachineLogFitted".Translate(PartLabel(line.system).Named("PART")).Resolve();
            case MachineLine.TakenOutStage:
                return "PhobosFramework_MachineLogTakenOut".Translate(PartLabel(line.system).Named("PART")).Resolve();
            case MachineLine.ShedStage:
                return "PhobosFramework_MachineLogShed".Translate().Resolve();
            case MachineLine.BackStage:
                return "PhobosFramework_MachineLogBack".Translate().Resolve();
        }
        QuantitySpec? quantity = null;
        foreach (MachineSystemState state in machine.States)
        {
            if (state.Spec.defName != line.system) continue;
            int index = state.Spec.QuantityIndex(line.quantity);
            if (index >= 0) quantity = state.Spec.quantities[index];
        }
        string reading = quantity == null ? line.quantity : (quantity.detailLabel ?? quantity.label).CapitalizeFirst();
        if (line.stage == MachineLine.ServicedStage) return "PhobosFramework_MachineLogServiced".Translate(reading.Named("READING")).Resolve();
        if (quantity != null && line.stage >= 0 && line.stage < quantity.stages.Count)
            return "PhobosFramework_MachineLogStage".Translate(reading.Named("READING"), quantity.stages[line.stage].label.Named("STAGE")).Resolve();
        return "PhobosFramework_MachineLogNormal".Translate(reading.Named("READING")).Resolve();
    }

    static string PartLabel(string defName) => DefDatabase<ThingDef>.GetNamedSilentFail(defName)?.label ?? defName;
}

/// <summary>
/// A builder's mending of a building machine (Framework 0.812.0, MS9 and MS12): what a plant's parts and a machine's services share, the materials brought
/// and the work done, by the same builders' jobs as an upgrade (<see cref="IBuildingWork"/>). Which job comes next and what it takes are
/// <see cref="MendRule"/>'s; each kind says what its jobs are.
/// </summary>
public abstract class MendWork : IBuildingWork
{
    /// <summary>The work done on the job at hand, and what has been brought for it.</summary>
    protected float workDone;
    protected Dictionary<ThingDef, int> delivered = new();

    public abstract ThingWithComps Building { get; }
    public abstract int SkillNeeded { get; }
    public abstract float Progress { get; }
    public abstract bool ReadyForWork { get; }
    public abstract List<(ThingDef what, int count)> Missing();
    public abstract bool Work(Pawn pawn, float amount);

    /// <summary>How many of a material have been brought for the job at hand.</summary>
    protected int Delivered(ThingDef what) => delivered.TryGetValue(what, out int count) ? count : 0;

    /// <summary>What is still to be brought of what the job needs.</summary>
    protected List<(ThingDef what, int count)> MissingOf(List<(ThingDef what, int count)> needs) => BuildingUpgradeRule.Missing(needs, Delivered);

    void IBuildingWork.Brought(ThingDef what, int count) => delivered[what] = Delivered(what) + count;

    /// <summary>Ends the work at hand and puts down what was brought for it.</summary>
    public void StopWork(Map? map)
    {
        Dictionary<ThingDef, int> brought = delivered;
        delivered = new Dictionary<ThingDef, int>();
        workDone = 0f;
        Cleared();
        if (map != null && brought.Count > 0) BuildingWorks.PutDown(brought, Building.Position, map);
    }

    /// <summary>The job at hand is over, done or not: the kind forgets which it was.</summary>
    protected abstract void Cleared();

    /// <summary>The job at hand is done: what was brought went into it.</summary>
    protected void Finished()
    {
        delivered.Clear();
        workDone = 0f;
        Cleared();
    }

    /// <summary>Saves the work done and what was brought under the kind's own keys, as each saved them before.</summary>
    protected void ExposeWork(string workKey, string broughtKey)
    {
        Scribe_Values.Look(ref workDone, workKey);
        Scribe_Collections.Look(ref delivered, broughtKey, LookMode.Def, LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        delivered ??= new Dictionary<ThingDef, int>();
        delivered.RemoveAll(pair => pair.Key == null);
    }
}
