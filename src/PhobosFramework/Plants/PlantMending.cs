using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// The mending of a plant's parts (Framework 0.426.0; docs/development/building-systems.md, BS5): one at a time, by the same builders' jobs as an upgrade
/// (<see cref="IBuildingWork"/>). Parts worn below a level the player sets are mended by themselves; any part may be asked for or left alone. A part in the heat of the
/// plant waits until that has cooled, and holds up no other meanwhile.
/// </summary>
public sealed class PlantMending : IBuildingWork
{
    /// <summary>The levels offered: 0 mends only what is asked for.</summary>
    public static readonly float[] Levels = { 0f, 0.25f, 0.5f, 0.75f };
    const float StartLevel = 0.5f;

    readonly CompPhobosPlant comp;
    float keepAbove = StartLevel;
    List<string> asked = new(), left = new();

    /// <summary>The part at work, its health when the work was begun, and what has been brought and done.</summary>
    string? current;
    float begunHealth, workDone;
    Dictionary<ThingDef, int> delivered = new();

    public PlantMending(CompPhobosPlant comp) => this.comp = comp;

    public float KeepAbove => keepAbove;

    /// <summary>
    /// The player's choice of the level each part is kept above (one of <see cref="Levels"/>; 0 mends only what is asked by hand). The window's
    /// buttons ask it here (the UI kit round, 6 Dec 2026: the window had set it itself).
    /// </summary>
    public void Keep(float level)
    {
        if (System.Array.IndexOf(Levels, level) >= 0) keepAbove = level;
    }

    PlantSpec Spec => comp.Props.plant!.plant;
    PlantPartService? ServiceOf(string? part) => part == null ? null : comp.Props.plant!.services.Find(service => service.part == part);
    PlantPartService? Service => ServiceOf(current);

    // ---- What the player asks ----

    public bool IsCurrent(string part) => current == part;
    public bool IsAsked(string part) => asked.Contains(part);
    /// <summary>It will be mended when its turn comes, or is being mended.</summary>
    public bool IsWanted(string part, double health) => current == part || asked.Contains(part) || (health < keepAbove && !left.Contains(part) && ServiceOf(part) != null);

    public void Ask(string part)
    {
        left.Remove(part);
        if (!asked.Contains(part)) asked.Add(part);
        Look();
    }

    /// <summary>Leaves a part as it is until it is asked for; what was brought for it is put down.</summary>
    public void Leave(string part)
    {
        asked.Remove(part);
        if (!left.Contains(part)) left.Add(part);
        if (current == part) StopWork(comp.parent.Map);
        Look();
    }

    // ---- What comes next ----

    /// <summary>Whether a part is cool enough to be touched.</summary>
    public bool CanBeTouched(string part) =>
        ServiceOf(part) is { } service && (service.coolVessel == "" || comp.Run!.VesselOf(service.coolVessel).Kelvin < PlantSpec.Kelvin(service.coolBelow));

    /// <summary>Once a look: takes up the next part, and stops one that has grown too hot to touch.</summary>
    public void Look()
    {
        if (comp.Run is not { } run || !comp.parent.Spawned) return;
        if (current != null && !CanBeTouched(current)) StopWork(comp.parent.Map);
        if (current != null) return;
        int next = PlantMendRule.Next(Spec.parts.Count, run.HealthOf, part => asked.Contains(Spec.parts[part].key), part => left.Contains(Spec.parts[part].key),
            part => CanBeTouched(Spec.parts[part].key), keepAbove);
        if (next < 0) return;
        current = Spec.parts[next].key;
        begunHealth = (float)run.HealthOf(next);
        workDone = 0f;
    }

    /// <summary>Ends the work at hand and puts down what was brought for it.</summary>
    public void StopWork(Map? map)
    {
        Dictionary<ThingDef, int> brought = delivered;
        delivered = new Dictionary<ThingDef, int>();
        current = null;
        workDone = 0f;
        if (map != null && brought.Count > 0) BuildingWorks.PutDown(brought, comp.parent.Position, map);
    }

    // ---- What it takes ----

    /// <summary>The materials for a part as it is now.</summary>
    public List<(ThingDef what, int count)> Needs(string part, float health)
    {
        var needs = new List<(ThingDef, int)>();
        if (ServiceOf(part) is not { } service) return needs;
        foreach (ThingDefCountClass line in service.costList)
        {
            int count = PlantMendRule.Needs(line.count, health, service.whole);
            if (count > 0) needs.Add((line.thingDef, count));
        }
        return needs;
    }

    float TotalWork => Service is { } service ? (float)PlantMendRule.Work(service.work, begunHealth, service.whole) : 0f;

    // ---- As the builders' jobs see it ----

    ThingWithComps IBuildingWork.Building => comp.parent;
    public int SkillNeeded => Service?.constructionSkill ?? 0;
    public float Progress => BuildingUpgradeRule.Progress(workDone, TotalWork);
    public bool ReadyForWork => current != null && Missing().Count == 0 && CanBeTouched(current);

    public List<(ThingDef what, int count)> Missing() =>
        current == null ? new List<(ThingDef, int)>() : BuildingUpgradeRule.Missing(Needs(current, begunHealth), what => delivered.TryGetValue(what, out int count) ? count : 0);

    void IBuildingWork.Brought(ThingDef what, int count) => delivered[what] = (delivered.TryGetValue(what, out int had) ? had : 0) + count;

    bool IBuildingWork.Work(Pawn pawn, float amount)
    {
        if (!ReadyForWork) return false;
        workDone += amount;
        if (workDone < TotalWork) return false;
        Finish();
        return true;
    }

    void Finish()
    {
        PlantPartService service = Service!;
        comp.Run!.SetHealth(Spec.Part(service.part), 1);
        if (Seen.Wants("framework.plant-mended", comp.parent)) Seen.Note("framework.plant-mended", comp.parent, service.part + " from " + begunHealth.ToStringPercent(), service.whole ? "changed whole" : service.coolVessel == "" ? "at work" : "cooled");
        asked.Remove(service.part);
        left.Remove(service.part);
        delivered.Clear();
        comp.Log.Add(Find.TickManager.TicksGame, service.part, -1);
        if (service.whole)
        {
            var back = new Dictionary<ThingDef, int>();
            foreach (ThingDefCountClass line in service.costList)
            {
                int count = PlantMendRule.GivesBack(line.count, service.givesBack);
                if (count > 0) back[line.thingDef] = count;
            }
            BuildingWorks.PutDown(back, comp.parent.Position, comp.parent.Map);
        }
        current = null;
        workDone = 0f;
        Look();
    }

    // ---- Words ----

    /// <summary>What a part needs now, or is waiting for, for its row in the window; null for one that is sound.</summary>
    public string? PartLine(string part, float health)
    {
        if (ServiceOf(part) is not { } service) return null;
        if (current == part)
        {
            List<(ThingDef what, int count)> missing = Missing();
            return missing.Count > 0 ? "PhobosPlant_MendWaiting".Translate(Listed(missing).Named("MATERIALS")).Resolve()
                : "PhobosPlant_MendWorking".Translate(Progress.ToStringPercent().Named("DONE")).Resolve();
        }
        if (!IsWanted(part, health) || (health >= 1f && !service.whole)) return null;
        return CanBeTouched(part) ? "PhobosPlant_MendNext".Translate().Resolve() : "PhobosPlant_MendTooHot".Translate(VesselLabel(service).Named("VESSEL"), service.coolBelow.ToStringTemperature("F0").Named("HEAT")).Resolve();
    }

    /// <summary>What mending a part would take, for its tooltip.</summary>
    public string CostLine(string part, float health)
    {
        if (ServiceOf(part) is not { } service) return "";
        string words = (service.whole ? "PhobosPlant_MendCostWhole" : "PhobosPlant_MendCost").Translate(Listed(Needs(part, health)).Named("MATERIALS"), service.constructionSkill.Named("LEVEL")).Resolve();
        return service.coolVessel == "" ? words
            : words + "\n\n" + "PhobosPlant_MendMustCool".Translate(VesselLabel(service).Named("VESSEL"), service.coolBelow.ToStringTemperature("F0").Named("HEAT")).Resolve();
    }

    string VesselLabel(PlantPartService service) => Spec.vessels[Spec.Vessel(service.coolVessel)].label;

    static string Listed(List<(ThingDef what, int count)> lines) =>
        lines.Count == 0 ? "PhobosUpgrade_CostNothing".Translate().Resolve() : lines.Select(line => line.what.label + " x" + line.count).ToCommaList(useAnd: true);

    /// <summary>The line for the building's own description: the part at work.</summary>
    public string? InspectLine() =>
        current == null ? null : "PhobosPlant_MendLine".Translate(Spec.parts[Spec.Part(current)].label.Named("PART"), PartLine(current, begunHealth)!.Named("STATE")).Resolve();

    // ---- The save ----

    public void ExposeData()
    {
        Scribe_Values.Look(ref keepAbove, "PhobosPlant_keepAbove", StartLevel);
        Scribe_Collections.Look(ref asked, "PhobosPlant_asked", LookMode.Value);
        Scribe_Collections.Look(ref left, "PhobosPlant_left", LookMode.Value);
        Scribe_Values.Look(ref current, "PhobosPlant_mending");
        Scribe_Values.Look(ref begunHealth, "PhobosPlant_mendingHealth");
        Scribe_Values.Look(ref workDone, "PhobosPlant_mendingWork");
        Scribe_Collections.Look(ref delivered, "PhobosPlant_mendingBrought", LookMode.Def, LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        asked ??= new List<string>();
        left ??= new List<string>();
        delivered ??= new Dictionary<ThingDef, int>();
        delivered.RemoveAll(pair => pair.Key == null);
        // A part the plant no longer has.
        if (current != null && ServiceOf(current) == null) current = null;
    }
}
