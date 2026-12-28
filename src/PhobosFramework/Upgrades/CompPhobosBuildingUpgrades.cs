using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;
using Phobos.VehicleSystems;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Upgrades;

/// <summary>Lets a placed building take upgrades (<see cref="PhobosBuildingUpgradeDef"/>s that list it in their <c>buildings</c>): the
/// player orders one, and a colonist brings its materials and fits it, or takes it off again. Goes on the building's ThingDef with no
/// fields; the building's own comps then read the abilities and figures the fitted upgrades give (the depot bay's faster pump, the fuel
/// pump's charging cable). Since Framework 0.617.0 it goes on an item too: an item lying on a home of the player's takes upgrades as a
/// building does (<see cref="BuildingWorks.OwnerOf"/>), and keeps them when it is carried, as a packed building does; loaded into a
/// launcher, they go up with it (<see cref="IPhobosFittedParts"/>).</summary>
public class CompProperties_PhobosBuildingUpgrades : CompProperties
{
    public CompProperties_PhobosBuildingUpgrades() => compClass = typeof(CompPhobosBuildingUpgrades);
}

/// <summary>
/// Which upgrades a building has fitted, those queued for it (<see cref="Queue"/>, 0.884.0), and the one piece of work under way: an upgrade being fitted, with the materials brought so
/// far, or one being taken off (D'thorga Framework 0.210.0; <see cref="PhobosBuildingUpgradeDef"/>). Its own comps ask "is this fitted" and
/// "what does this figure read" from a kept list, so nothing is worked out each tick. Buttons and the window read this and call
/// <see cref="BuildingUpgrades"/>; nothing here changes the building's state but through it.
/// </summary>
public class CompPhobosBuildingUpgrades : ThingComp, IBuildingWork, IPhobosFittedParts, ISteadyLook
{
    BuildingUpgradeQueue? queue;

    /// <summary>Every upgrade ordered, the one under way too, in order (0.884.0; docs/development/upgrade-queues.md).</summary>
    public BuildingUpgradeQueue Queue => queue ??= new BuildingUpgradeQueue(this);

    void ISteadyLook.SteadyLook() => Queue.Look();

    List<PhobosBuildingUpgradeDef> fitted = new();

    /// <summary>The upgrades fitted, for a launcher that takes this item up (Framework 0.617.0).</summary>
    IEnumerable<Def> IPhobosFittedParts.FittedParts => fitted;

    /// <summary>An item with upgrades still to be fitted is not loaded for launch (0.885.0, UQ10).</summary>
    string? IPhobosFittedParts.NotReady => Queue.Any ? "PhobosUpgradeQueue_NotReady".Translate(parent.LabelShort.Named("THING"), Queue.Count.Named("COUNT")).Resolve() : null;

    void IPhobosFittedParts.PutBack(IReadOnlyCollection<string> parts)
    {
        foreach (string name in parts)
            if (DefDatabase<PhobosBuildingUpgradeDef>.GetNamedSilentFail(name) is { } def) SetFitted(def, true);
    }
    PhobosBuildingUpgradeDef? ordered;
    bool removing;
    float workDone;
    /// <summary>The materials brought for the order, by kind: held as counts, the things themselves used up as they arrive.</summary>
    Dictionary<ThingDef, int> delivered = new();

    /// <summary>The abilities the fitted upgrades give. Derived, never saved.</summary>
    readonly HashSet<string> grants = new();

    /// <summary>The figures the fitted upgrades set, each at the largest any of them sets (0.275.0). Derived, never saved.</summary>
    readonly Dictionary<string, float> figures = new();

    /// <summary>What the fitted upgrades weigh, in kg: their materials (0.410.0). Derived, never saved.</summary>
    float fittedMass;

    /// <summary>The factors and floors the fitted upgrades put on its machine's parameters, by system and name (0.795.0). Derived, never saved.</summary>
    readonly Dictionary<(string system, string name), float> parameterFactors = new(), parameterFloors = new();
    /// <summary>The Machine tab's words for each moved parameter: the first label a fitted upgrade gives it (0.795.0). Derived, never saved.</summary>
    readonly Dictionary<(string system, string name), string> parameterLabels = new();

    /// <summary>
    /// Sent to every comp on the building, through the game's own <c>ReceiveCompSignal</c>, when an upgrade is fitted or taken off
    /// (0.275.0), so a comp that works figures out from the upgrades knows to work them out again.
    /// </summary>
    public const string ChangedSignal = "PhobosBuildingUpgradesChanged";

    public IReadOnlyList<PhobosBuildingUpgradeDef> Fitted => fitted;
    public PhobosBuildingUpgradeDef? Ordered => ordered;
    public bool Removing => removing;
    public float WorkDone => workDone;
    /// <summary>The upgrades to show for it: those offered for its kind, and any it has that no longer are, so that can be taken off (0.416.0).</summary>
    public List<PhobosBuildingUpgradeDef> Available
    {
        get
        {
            List<PhobosBuildingUpgradeDef> offered = PhobosBuildingUpgradeDef.For(parent.def);
            return fitted.Exists(def => !offered.Contains(def)) ? offered.Concat(fitted.Where(def => !offered.Contains(def))).ToList() : offered;
        }
    }

    public bool Has(PhobosBuildingUpgradeDef def) => fitted.Contains(def);

    /// <summary>Whether a fitted upgrade gives this ability.</summary>
    public bool Grants(string ability) => grants.Contains(ability);

    /// <summary>
    /// What a figure reads on this building: set by a fitted upgrade, else the building's own. Read from a kept table, so it costs a
    /// lookup and allocates nothing (0.275.0; it walked every fitted upgrade before).
    /// </summary>
    public float Figure(string name, float fallback) => figures.TryGetValue(name, out float value) ? value : fallback;

    /// <summary>
    /// A machine parameter as the fitted upgrades leave it (Framework 0.795.0): its value by their factors, held at their highest floor, by the
    /// same rule as a vehicle's fittings (<see cref="ParameterFitRule"/>). Read from kept tables; nothing is worked out at the ask.
    /// </summary>
    public float Parameter(string system, string name, float value) =>
        parameterFactors.Count == 0 && parameterFloors.Count == 0 ? value
            : ParameterFitRule.Fitted(value, ParameterFitRule.Factor(parameterFactors, system, name), ParameterFitRule.Floor(parameterFloors, system, name));

    /// <summary>The parameters of one system the fitted upgrades move, with their tab label and factor: those with a label only, as a vehicle's
    /// Engineer figures list them.</summary>
    public IEnumerable<(string label, float factor)> MovedParameters(string system)
    {
        foreach (KeyValuePair<(string system, string name), string> pair in parameterLabels)
        {
            if (pair.Key.system != system && pair.Key.system != "") continue;
            yield return (pair.Value, ParameterFitRule.Factor(parameterFactors, system, pair.Key.name));
        }
    }

    public int Delivered(ThingDef what) => delivered.TryGetValue(what, out int count) ? count : 0;

    /// <summary>What is still to be brought for the order; nothing for a removal or no order.</summary>
    public List<(ThingDef what, int count)> Missing() =>
        ordered == null || removing ? new List<(ThingDef, int)>() : BuildingUpgradeRule.Missing(ordered.Cost, Delivered);

    /// <summary>The work the order takes in all.</summary>
    public float TotalWork => ordered == null ? 0f : removing ? BuildingUpgradeRule.RemoveWork(ordered.work, ordered.removeWorkShare) : ordered.work;

    public float Progress => BuildingUpgradeRule.Progress(workDone, TotalWork);

    /// <summary>Whether the order still lacks something. A building with no order, as most have none, answers without making a list.</summary>
    public bool WantsMaterials => ordered != null && !removing && Missing().Count > 0;

    /// <summary>An order with everything brought, ready for a colonist to work.</summary>
    public bool ReadyForWork => ordered != null && Missing().Count == 0;

    // ---- As the builders' jobs see it ----

    ThingWithComps IBuildingWork.Building => parent;
    int IBuildingWork.SkillNeeded => ordered?.constructionSkill ?? 0;
    void IBuildingWork.Brought(ThingDef what, int count) => BuildingUpgrades.Brought(this, what, count);
    bool IBuildingWork.Work(Pawn pawn, float amount) => BuildingUpgrades.Work(this, amount);

    // ---- Changed only through BuildingUpgrades ----

    /// <summary>Takes up a job, with what was brought and done for it before it was set aside.</summary>
    internal void SetOrder(PhobosBuildingUpgradeDef def, bool remove, Dictionary<ThingDef, int> brought, float work)
    {
        ordered = def;
        removing = remove;
        delivered = brought;
        workDone = work;
    }

    /// <summary>Ends the order; returns what had been brought, for the service to put down.</summary>
    internal Dictionary<ThingDef, int> ClearOrder()
    {
        Dictionary<ThingDef, int> brought = delivered;
        delivered = new Dictionary<ThingDef, int>();
        ordered = null;
        removing = false;
        workDone = 0f;
        return brought;
    }

    internal void AddDelivered(ThingDef what, int count) => delivered[what] = Delivered(what) + count;

    internal void AddWork(float amount) => workDone += amount;

    internal void SetFitted(PhobosBuildingUpgradeDef def, bool on)
    {
        if (on && !fitted.Contains(def)) fitted.Add(def);
        if (!on) fitted.Remove(def);
        RebuildGrants();
        parent.BroadcastCompSignal(ChangedSignal);
        if (parent.Spawned && Looks != null) parent.DirtyMapMesh(parent.Map);
    }

    void RebuildGrants()
    {
        grants.Clear();
        figures.Clear();
        fittedMass = fitted.Sum(def => BuildingUpgradeRule.Weight(def.Cost, what => what.BaseMass));
        parameterFactors.Clear();
        parameterFloors.Clear();
        parameterLabels.Clear();
        foreach (PhobosBuildingUpgradeDef def in fitted)
        {
            foreach (string ability in def.grants) grants.Add(ability);
            foreach (ParameterFactorSpec spec in def.parameterFactors)
            {
                ParameterFitRule.AddFactor(parameterFactors, spec.system, spec.parameter, spec.factor);
                if (!spec.label.NullOrEmpty() && !parameterLabels.ContainsKey((spec.system ?? "", spec.parameter))) parameterLabels[(spec.system ?? "", spec.parameter)] = spec.label;
            }
            foreach (ParameterFloorSpec spec in def.parameterFloors) ParameterFitRule.AddFloor(parameterFloors, spec.system, spec.parameter, spec.value);
        }
        // The rule decides what several upgrades setting one figure come to; the table only keeps its answer.
        foreach (string name in fitted.SelectMany(def => def.figures).Select(f => f.name).Distinct())
        {
            figures[name] = BuildingUpgradeRule.Figure(fitted.SelectMany(def => def.figures).Where(f => f.name == name).Select(f => f.value), 0f);
        }
    }

    /// <summary>
    /// A building that can be packed up weighs its fitted upgrades too (0.410.0), so a mast with a steel tower on it is as heavy to carry as
    /// its parts. The game asks this of every stat, so anything else leaves at once.
    /// </summary>
    public override float GetStatOffset(StatDef stat) => stat == StatDefOf.Mass ? fittedMass : base.GetStatOffset(stat);

    public override void GetStatsExplanation(StatDef stat, StringBuilder sb, string whitespace = "")
    {
        base.GetStatsExplanation(stat, sb, whitespace);
        if (stat != StatDefOf.Mass || fittedMass <= 0f) return;
        sb.AppendLine(whitespace + "PhobosUpgrade_StatFitted".Translate(fittedMass.ToStringByStyle(stat.toStringStyle, ToStringNumberSense.Offset).Named("WEIGHT")).Resolve());
    }

    // ---- The map, the save and the screen ----

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        RebuildGrants();
        MapRegistry<IBuildingWork>.Add(parent.Map, this);
        MapRegistry<IUpgradeWork>.Add(parent.Map, Queue);
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
        // A building put up with upgrades already on it was packed and moved, as a new one has none. A gravship's landing is no such move.
        if (!respawningAfterLoad && fitted.Count > 0 && !parent.BeingTransportedOnGravship && Seen.Wants("framework.upgraded-moved", parent, parent.def.defName))
            Seen.Note("framework.upgraded-moved", parent, parent.def.label + ", " + fitted.Count + " upgrades, " + parent.GetStatValue(StatDefOf.Mass).ToString("0.#") + " kg", parent.def.defName);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapRegistry<IBuildingWork>.Remove(map, this);
        MapRegistry<IUpgradeWork>.Remove(map, Queue);
        MapRegistry<ISteadyLook>.Remove(map, this);
        // Lifted to be set down again (a gravship, a room that closes): the order, what was brought and the queue go along, and carry on
        // where it lands (Framework 0.959.0).
        if (BuildingWorks.GoesAlong(parent)) return;
        // Taken down, moved or destroyed with work under way: what was brought for it is put down where the building stood. Fitted
        // upgrades stay with the building, so a building moved keeps them; so does its queue, which starts again where it is put down (0.884.0).
        if (ordered != null) BuildingWorks.PutDown(ClearOrder(), parent.Position, map);
        Queue.Left(map, parent.Position);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref fitted, "PhobosUpgradesFitted", LookMode.Def);
        Scribe_Defs.Look(ref ordered, "PhobosUpgradesOrdered");
        Scribe_Values.Look(ref removing, "PhobosUpgradesRemoving");
        Scribe_Values.Look(ref workDone, "PhobosUpgradesWorkDone");
        Scribe_Collections.Look(ref delivered, "PhobosUpgradesDelivered", LookMode.Def, LookMode.Value);
        Queue.ExposeData("PhobosUpgradeQueue");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            // An upgrade whose Def has gone (its mod removed) is dropped quietly: there is nothing left to say what it did.
            fitted ??= new List<PhobosBuildingUpgradeDef>();
            fitted.RemoveAll(def => def == null);
            delivered ??= new Dictionary<ThingDef, int>();
            delivered.RemoveAll(pair => pair.Key == null);
            RebuildGrants();
        }
    }

    /// <summary>What its upgrades look like on it (0.416.0), or null.</summary>
    List<PhobosUpgradeLook>? Looks => parent.def.GetModExtension<PhobosUpgradeLooksExtension>()?.looks;

    /// <summary>A fitted upgrade whose look takes the place of the building's own picture: a taller mast for the mast.</summary>
    public override bool DontDrawParent()
    {
        if (fitted.Count == 0 || Looks is not { } looks) return false;
        UpgradeView now = UpgradeView.Now(parent);
        return looks.Any(look => look.replaces && look.Shows(now));
    }

    /// <summary>The looks of what is fitted, into the map's mesh with the building (0.416.0): nothing is drawn each frame.</summary>
    public override void PostPrintOnto(SectionLayer layer)
    {
        base.PostPrintOnto(layer);
        if (fitted.Count == 0 || Looks is not { } looks) return;
        UpgradeView now = UpgradeView.Now(parent);
        foreach (PhobosUpgradeLook look in looks)
        {
            if (!look.Shows(now)) continue;
            // An upright picture is drawn facing north when the building faces south, and its looks with it (Framework 0.662.1). A look with
            // sides is drawn upright from the side it faces (Framework 0.675.0).
            float turn = look.turns ? Phobos.Framework.Buildings.Graphic_PhobosUpright.ShownFor(parent).AsAngle : 0f;
            Vector3 at = parent.DrawPos + (turn == 0f ? look.drawOffset : look.drawOffset.RotatedBy(turn));
            at.y = parent.DrawPos.y + look.altitude;
            (Material material, bool mirrored) = look.For(parent.Rotation);
            Printer_Plane.PrintPlane(layer, at, look.drawSize, material, turn, mirrored);
            if (Seen.Wants("framework.upgrade-look", parent, look.with[0].defName)) Seen.Note("framework.upgrade-look", parent, look.texPath, look.with[0].defName);
        }
    }

    public override void PostDraw()
    {
        base.PostDraw();
        for (int i = 0; i < fitted.Count; i++)
        {
            if (fitted[i].OverlayGraphic is not { } graphic) continue;
            if (!fitted[i].OverlayShownWith(fitted.Contains))
            {
                // Framework 0.541.0: another fitted upgrade's picture takes its place.
                if (Seen.Wants("framework.upgrade-overlay-hidden", parent, fitted[i].defName)) Seen.Note("framework.upgrade-overlay-hidden", parent, parent.def.label, fitted[i].defName);
                continue;
            }
            Vector3 at = parent.DrawPos;
            at.y += fitted[i].overlayAltitude;
            graphic.Draw(at, parent.Rotation, parent);
        }
    }

    public override string? CompInspectStringExtra()
    {
        if (Available.Count == 0) return null;
        var text = new StringBuilder();
        if (fitted.Count > 0) text.Append("PhobosUpgrade_InspectFitted".Translate(fitted.Select(d => d.label).ToCommaList(useAnd: true).Named("UPGRADES")).Resolve());
        if (ordered != null)
        {
            if (text.Length > 0) text.AppendLine();
            text.Append(BuildingUpgrades.OrderLine(this));
        }
        if (Queue.RestLine() is { } rest)
        {
            if (text.Length > 0) text.AppendLine();
            text.Append(rest);
        }
        return text.Length == 0 ? null : text.ToString();
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (BuildingWorks.OwnerOf(parent) != Faction.OfPlayer || Available.Count == 0) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosUpgrade_Button".Translate(),
            defaultDesc = "PhobosUpgrade_ButtonDesc".Translate(),
            icon = BuildingUpgrades.Icon,
            action = Queue.Open,
        };
    }
}
