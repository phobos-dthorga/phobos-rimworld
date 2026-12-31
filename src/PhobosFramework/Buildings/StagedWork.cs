using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Buildings;

/// <summary>
/// Stages of work held by a thing on a map (Framework 0.933.0; YD3, YD5 and YD6 of docs/development/strategic-submarine-yard.md): for each stage in
/// turn, its goods are brought and then its work is done, and a finished stage is never lost. A frame (<see cref="Building_PhobosStagedBuild"/>) holds
/// one, and so does a hull whose later stages are worked round her after she has become a vehicle, so both keep one shape and one set of words.
/// The figures are <see cref="StagedBuildRule"/>'s. The owner says what happens as a stage stands.
/// </summary>
public sealed class StagedWork
{
    /// <summary>The share of a stage a hit must take before the player is told, and the ticks between such messages [A].</summary>
    const float TellShare = 0.01f;
    const int TellEveryTicks = 2500;

    int toldAt = -TellEveryTicks; // not saved: only spaces out the messages of hits
    readonly Func<IReadOnlyList<PhobosMapStage>> stages;
    readonly Func<float> workScale;
    readonly Func<int> before, whole;
    readonly Func<bool> craneReaches;

    int done;
    float share;
    Dictionary<ThingDef, int> brought = new();
    bool other; // the player's choice, for the stages still to come (Framework 0.1045.0)
    List<int> builtOther = new(); // the finished stages that were built the other way, for what taking it down gives back
    List<int> builders = new(); // the numbers (Persons.Of) of everybody who has worked at it (Framework 0.1052.0): their hands made it, whatever becomes of them
    bool heavyRings; // begun since a crane could be built: the stages that are heavy for new builds are (Framework 0.1054.0)
    bool jacked; // the heavy stage under way was begun by jacks and timber, so their wood is used up with it

    /// <param name="stages">The stages, read each time, so a changed Def is met at once.</param>
    /// <param name="workScale">The pace the player set.</param>
    /// <param name="before">How many stages of the same build stood before these, for the player's count; none by default.</param>
    /// <param name="whole">How many stages the whole build has; by default those before and these.</param>
    /// <param name="craneReaches">Whether a crane can work over it now (HM246); by default none does.</param>
    public StagedWork(Func<IReadOnlyList<PhobosMapStage>> stages, Func<float> workScale, Func<int>? before = null, Func<int>? whole = null, Func<bool>? craneReaches = null)
    {
        this.stages = stages;
        this.workScale = workScale;
        this.before = before ?? (static () => 0);
        this.craneReaches = craneReaches ?? (static () => false);
        this.whole = whole ?? (() => this.before() + Count);
    }

    /// <summary>How many of these stages stand.</summary>
    public int Done => done;
    public int Count => stages().Count;
    public bool AllBuilt => done >= Count;
    /// <summary>The stage under way, or waiting for its goods; null once every stage stands.</summary>
    public PhobosMapStage? Stage => AllBuilt ? null : stages()[done];
    /// <summary>The share of the stage under way that is built.</summary>
    public float Share => share;
    /// <summary>The number of the last stage that stands, and how many the whole build has, as the player counts them.</summary>
    public int NumberDone => before() + done;
    public int NumberOfAll => Math.Max(whole(), before() + Count);
    public int SkillNeeded => Stage?.skill ?? 0;
    public bool Ready => Stage != null && Missing().Count == 0;
    public bool Finished => StagedBuildRule.Finished(share);

    float WorkOf(PhobosMapStage stage) => WorkOf(stage, craneReaches());

    float WorkOf(PhobosMapStage stage, bool crane) => StagedBuildRule.StageWork(HeavyPartRule.PersonDays(stage.personDays, Heavy(stage), crane), workScale());

    /// <summary>Whether a stage is a heavy one here: always, or since this build was begun when a crane could be had (HM248).</summary>
    public bool Heavy(PhobosMapStage stage) => stage.heavy || (stage.heavyForNew && heavyRings);

    /// <summary>The numbers (<see cref="Persons.Of"/>) of everybody who has worked at this build since that was kept (Framework 0.1052.0); none of those who had before.</summary>
    public IReadOnlyList<int> Builders => builders;

    /// <summary>Somebody works at it.</summary>
    public void WorkedBy(Pawn pawn)
    {
        int person = Persons.Of(pawn);
        if (builders.Count > 0 && builders[builders.Count - 1] == person || builders.Contains(person)) return;
        builders.Add(person);
    }

    /// <summary>It carries on a build that others began: their names go with it.</summary>
    public void WorkedBefore(IEnumerable<int> others)
    {
        foreach (int each in others) if (!builders.Contains(each)) builders.Add(each);
    }

    /// <summary>Saves who built it, apart from the rest: a hull's stages end before the day she floats.</summary>
    public void ExposeBuilders(string saveAs)
    {
        Scribe_Collections.Look(ref builders, saveAs + "_Builders", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) builders ??= new List<int>();
    }

    /// <summary>Whether stages with two ways are built the other way from here on.</summary>
    public bool OtherWay => other;

    /// <summary>What a stage took, or takes as things stand.</summary>
    List<ThingDefCountClass> GoodsOf(int at) => (at < done ? builtOther.Contains(at) : other) && stages()[at].otherCost is { } second ? second : stages()[at].cost;

    /// <summary>A build laid down now goes the other way, where what that takes can be made in this game; an older one never comes here and keeps the first.</summary>
    public void LaidDown()
    {
        heavyRings = HeavyCranes.InGame;
        other = stages().Any(static stage => stage.otherCost != null) && Enumerable.Range(0, Count).All(at => New(stages()[at]).All(static good => DefDatabase<RecipeDef>.AllDefsListForReading.Exists(
            recipe => recipe.products.Exists(made => made.thingDef == good))));
    }

    /// <summary>It carries on a frame that went the other way.</summary>
    public void GoTheOtherWay() => other = true;

    /// <summary>The goods only the other way takes.</summary>
    static IEnumerable<ThingDef> New(PhobosMapStage stage) =>
        stage.otherCost?.Select(static each => each.thingDef).Where(good => !stage.cost.Exists(each => each.thingDef == good)) ?? Enumerable.Empty<ThingDef>();

    /// <summary>
    /// The button that chooses between the two ways, or null where no stage still to come has two (HM323). It changes the stage under way too until its work begins, and
    /// what was brought for it is set down beside the building.
    /// </summary>
    public Gizmo? WayButton(ThingWithComps build)
    {
        int at = done;
        while (at < Count && stages()[at].otherCost == null) at++;
        if (at >= Count) return null;
        PhobosMapStage stage = stages()[at];
        List<ThingDefCountClass> now = GoodsOf(at), then = other ? stage.cost : stage.otherCost!;
        static string Words(List<ThingDefCountClass> goods, List<ThingDefCountClass> against) => goods.Where(each => !against.Exists(one => one.thingDef == each.thingDef && one.count == each.count))
            .Select(static each => each.count + " " + each.thingDef.label).ToCommaList(useAnd: true);
        ThingDef shown = then.FirstOrDefault(each => !now.Exists(one => one.thingDef == each.thingDef))?.thingDef ?? then[0].thingDef;
        var button = new Command_Action
        {
            defaultLabel = "PhobosStagedBuild_Way".Translate(shown.label.Named("GOOD")).Resolve(),
            defaultDesc = "PhobosStagedBuild_WayTip".Translate(stage.label.Named("STAGE"), Words(now, then).Named("NOW"), Words(then, now).Named("THEN")).Resolve(),
            icon = shown.uiIcon,
            iconAngle = shown.uiIconAngle,
            action = () => ChangeWay(build),
        };
        if (at == done && share > 0f) button.Disable("PhobosStagedBuild_WayBegun".Translate(stage.label.Named("STAGE")).Resolve());
        return button;
    }

    void ChangeWay(ThingWithComps build)
    {
        other = !other;
        BuildingWorks.PutDown(TakeBrought(), build.Position, build.Map);
        if (Seen.Wants("framework.staged-build.way", build, other ? "other" : "first")) Seen.Note("framework.staged-build.way", build, Stage?.label, other ? "other" : "first");
    }

    /// <summary>What a stage takes as it would be built now: its own goods, and the wood of its jacks where it is heavy and no crane reaches (HM247).</summary>
    IEnumerable<(ThingDef what, int count)> CostOf(int at, bool crane)
    {
        PhobosMapStage stage = stages()[at];
        int wood = HeavyPartRule.Wood(Heavy(stage), crane, begun: at == done && share > 0f);
        foreach (ThingDefCountClass cost in GoodsOf(at))
        {
            bool timber = cost.thingDef == ThingDefOf.WoodLog;
            yield return (cost.thingDef, cost.count + (timber ? wood : 0));
            if (timber) wood = 0;
        }
        if (wood > 0) yield return (ThingDefOf.WoodLog, wood);
    }

    /// <summary>Starts again from the first stage, with nothing brought.</summary>
    public void Restart()
    {
        done = 0;
        share = 0f;
        jacked = other = heavyRings = false;
        builders.Clear();
        builtOther.Clear();
        brought.Clear();
    }

    /// <summary>Saves under keys that begin with <paramref name="saveAs"/>.</summary>
    public void Expose(string saveAs)
    {
        Scribe_Values.Look(ref done, saveAs + "_Done");
        Scribe_Values.Look(ref share, saveAs + "_Share");
        Scribe_Values.Look(ref jacked, saveAs + "_Jacked");
        Scribe_Values.Look(ref heavyRings, saveAs + "_HeavyRings");
        Scribe_Values.Look(ref other, saveAs + "_Other");
        Scribe_Collections.Look(ref builtOther, saveAs + "_BuiltOther", LookMode.Value);
        Scribe_Collections.Look(ref brought, saveAs + "_Brought", LookMode.Def, LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        brought ??= new Dictionary<ThingDef, int>();
        builtOther ??= new List<int>();
        brought.RemoveAll(static pile => pile.Key == null || pile.Value <= 0);
        done = Mathf.Clamp(done, 0, Count);
        share = Mathf.Clamp01(share);
    }

    /// <summary>What the stage under way still waits for.</summary>
    public List<(ThingDef what, int count)> Missing()
    {
        var missing = new List<(ThingDef, int)>();
        if (Stage == null) return missing;
        foreach ((ThingDef what, int count) in CostOf(done, craneReaches()))
        {
            int left = count - Has(what);
            if (left > 0) missing.Add((what, left));
        }
        return missing;
    }

    /// <summary>What these stages still take in all (Framework 0.937.0): the one under way less what was brought, and every one after it.</summary>
    public List<(ThingDef What, int Count)> StillWanted()
    {
        var wanted = new Dictionary<ThingDef, int>();
        bool crane = craneReaches();
        for (int i = done; i < Count; i++)
            foreach ((ThingDef what, int count) in CostOf(i, crane))
                wanted[what] = (wanted.TryGetValue(what, out int n) ? n : 0) + count - (i == done ? Mathf.Min(count, Has(what)) : 0);
        return wanted.Where(static each => each.Value > 0).Select(static each => (each.Key, each.Value)).ToList();
    }

    int Has(ThingDef what) => brought.TryGetValue(what, out int n) ? n : 0;

    public void Brought(ThingDef what, int count) => brought[what] = Has(what) + count;

    /// <summary>Work on the stage under way; true once it is all done and <see cref="FinishStage"/> is due.</summary>
    public bool Work(float amount)
    {
        if (Stage is not { } stage) return true;
        bool crane = craneReaches();
        if (Heavy(stage) && !crane) jacked = true;
        share = StagedBuildRule.Advance(share, amount, WorkOf(stage, crane));
        return Finished;
    }

    /// <summary>Dev mode only (Framework 0.1051.0): this share of the stage's work at once, so its picture can be watched growing. True once it is finished.</summary>
    internal bool WorkShare(float part) => Stage is not { } stage || Work(part * WorkOf(stage));

    /// <summary>For a picture alone (Framework 0.938.0): this many stages stand, with no goods brought, no message and no note.</summary>
    internal void StandAt(int stages)
    {
        Restart();
        done = Mathf.Clamp(stages, 0, Count);
    }

    /// <summary>A hit takes work back off the stage under way (YD10), never a finished one. How much of the stage it took.</summary>
    public float Hit(float damage)
    {
        if (Stage is not { } stage || damage <= 0f) return 0f;
        float had = share;
        share = StagedBuildRule.Hit(share, damage, stage.hitPoints);
        return had - share;
    }

    /// <summary>Tells the player of a hit that took this much of the stage under way: once an hour at most, and only for a noticeable share, so a fire's
    /// many small hits do not fill the messages.</summary>
    public void TellHit(Thing build, float lost)
    {
        int now = Find.TickManager.TicksGame;
        if (Stage is not { } stage || lost < TellShare || now - toldAt < TellEveryTicks) return;
        toldAt = now;
        Messages.Message("PhobosStagedBuild_Hit".Translate(build.LabelShort.Named("BUILD"), stage.label.Named("STAGE"), share.ToStringPercent().Named("LEFT")),
            build, MessageTypeDefOf.NegativeEvent);
    }

    /// <summary>The stage under way stands: its goods are built in, and the next stage waits for its own. The stage, or null when none was left.</summary>
    public PhobosMapStage? FinishStage()
    {
        if (Stage is not { } stage) return null;
        foreach (ThingDefCountClass cost in GoodsOf(done))
        {
            int left = Has(cost.thingDef) - cost.count;
            if (left > 0) brought[cost.thingDef] = left;
            else brought.Remove(cost.thingDef);
        }
        if (jacked)
        {
            int left = Has(ThingDefOf.WoodLog) - HeavyPartRule.JacksWood;
            if (left > 0) brought[ThingDefOf.WoodLog] = left;
            else brought.Remove(ThingDefOf.WoodLog);
            jacked = false;
        }
        if (other && stage.otherCost != null) builtOther.Add(done);
        done++;
        share = 0f;
        return stage;
    }

    /// <summary>What was brought for the stage under way and is not built in, taken out.</summary>
    public Dictionary<ThingDef, int> TakeBrought()
    {
        Dictionary<ThingDef, int> taken = brought;
        brought = new Dictionary<ThingDef, int>();
        return taken;
    }

    /// <summary>What taking it down gives back, good by good: all that is not built in, and this share of what the finished stages used.</summary>
    public Dictionary<ThingDef, int> GivenBack(float deconstructShare)
    {
        var used = new Dictionary<ThingDef, int>();
        for (int i = 0; i < done && i < Count; i++)
        {
            foreach (ThingDefCountClass cost in GoodsOf(i))
                used[cost.thingDef] = (used.TryGetValue(cost.thingDef, out int n) ? n : 0) + cost.count;
        }
        var back = new Dictionary<ThingDef, int>();
        foreach (ThingDef what in used.Keys.Union(brought.Keys))
        {
            int count = StagedBuildRule.GivenBack(Has(what), used.TryGetValue(what, out int u) ? u : 0, deconstructShare);
            if (count > 0) back[what] = count;
        }
        return back;
    }

    /// <summary>The hit points of the stages that stand and of the share of the one under way.</summary>
    public int HitPoints()
    {
        int finished = 0;
        for (int i = 0; i < done && i < Count; i++) finished += stages()[i].hitPoints;
        return StagedBuildRule.HitPoints(finished, Stage?.hitPoints ?? 0, share);
    }

    /// <summary>How much of these stages stands, by their work, 0 to 1.</summary>
    public float WholeShare
    {
        get
        {
            float all = 0f, built = 0f;
            for (int i = 0; i < Count; i++)
            {
                float days = stages()[i].personDays;
                all += days;
                if (i < done) built += days;
                else if (i == done) built += days * share;
            }
            return all <= 0f ? 1f : Mathf.Clamp01(built / all);
        }
    }

    /// <summary>What the player is told as a stage stands; <paramref name="last"/> when it was the whole build's last.</summary>
    public string StoodMessage(string build, PhobosMapStage stage, bool last) => (last
        ? "PhobosStagedBuild_AllBuilt".Translate(build.Named("BUILD"))
        : "PhobosStagedBuild_StageBuilt".Translate(build.Named("BUILD"), stage.label.Named("STAGE"), NumberDone.Named("NUMBER"), NumberOfAll.Named("ALL"))).Resolve();

    /// <summary>The lines for the inspect pane: the one thing it waits for, its goods or else its builders, and who may work on it. None once all stands.</summary>
    public IEnumerable<string> InspectLines(int hands)
    {
        if (Stage is not { } stage) yield break;
        NamedArgument label = stage.label.Named("STAGE"), number = (NumberDone + 1).Named("NUMBER"), all = NumberOfAll.Named("ALL");
        List<(ThingDef what, int count)> missing = Missing();
        yield return missing.Count > 0
            ? "PhobosStagedBuild_InspectWants".Translate(label, number, all, missing.Select(static m => m.count + " " + m.what.label).ToCommaList(useAnd: true).Named("MISSING")).Resolve()
            : "PhobosStagedBuild_InspectWorking".Translate(label, number, all, share.ToStringPercent().Named("DONE"),
                (WorkOf(stage) * (1f - share) / StagedBuildRule.WorkPerPersonDay).ToString("0.#").Named("DAYS")).Resolve();
        if (Heavy(stage)) yield return HeavyLine(stage);
        yield return "PhobosStagedBuild_InspectHands".Translate(hands.Named("HANDS"), stage.skill.Named("SKILL")).Resolve();
    }

    /// <summary>Both ways of setting a heavy stage, with what each costs, before anybody lifts a hand (HM247).</summary>
    string HeavyLine(PhobosMapStage stage)
    {
        static string Days(float work) => (work / StagedBuildRule.WorkPerPersonDay).ToString("0.#");
        NamedArgument with = Days(WorkOf(stage, crane: true)).Named("CRANE"), without = Days(WorkOf(stage, crane: false)).Named("JACKS"), wood = HeavyPartRule.JacksWood.Named("WOOD");
        return (craneReaches() ? "PhobosStagedBuild_HeavyByCrane".Translate(with, without, wood) : "PhobosStagedBuild_HeavyByJacks".Translate(with, without, wood)).Resolve();
    }
}
