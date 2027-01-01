using System;
using System.Collections.Generic;
using Phobos.Framework.Debug;
using Phobos.Framework.Environment;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Plants;

/// <summary>A works' rows of its own in its window, under its settings (Framework 0.1069.0), from a sibling comp: it says how tall they are and draws them.</summary>
public interface IPlantWindowRows
{
    float RowsHeight { get; }
    void DrawRows(Rect space);
}

/// <summary>
/// What one kind of a works' batches gives (Framework 0.1072.0; docs/development/machines-and-chemistry/fine-chemicals-medicines.md, FC83 and FC84), for a works that makes
/// more than one: the kind's key, the thing it gives, how many, and where it waits to be emptied. A works' one and only kind says all this on the comp itself.
/// </summary>
public class PhobosBatchProduct
{
    [NoTranslate] public string batch = "";
    public ThingDef? product;
    public int gives;
    /// <summary>The vessel it is made in, and the step in which it waits to be emptied; left out, the comp's own.</summary>
    [NoTranslate] public string vessel = "", readyStep = "";
}

/// <summary>Batches that somebody begins and somebody empties, on a works whose batch is <see cref="PlantBatchSpec.byHand"/>.</summary>
public class CompProperties_PhobosBatches : CompProperties
{
    /// <summary>What a batch gives, and how many of it at the most. For a works of several kinds, the first kind's.</summary>
    public ThingDef? product;
    public int gives;
    /// <summary>An upgrade (its defName) with which it gives more, and how many then.</summary>
    [NoTranslate] public string better = "";
    public int givesBetter;
    /// <summary>The vessel it is made in, and the step in which it waits to be emptied, where it keeps.</summary>
    [NoTranslate] public string vessel = "", readyStep = "";
    /// <summary>What each of the plant's other kinds of batch gives (Framework 0.1072.0); none, for a works that makes one thing.</summary>
    public List<PhobosBatchProduct> products = new();
    /// <summary>The ticks it takes to begin one, to empty one, and to wash the works out between two kinds. Authored.</summary>
    public int beginTicks = 900, emptyTicks = 400, washTicks = 7500;

    public CompProperties_PhobosBatches() => compClass = typeof(CompPhobosBatches);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (product == null || gives <= 0 || better != "" && givesBetter <= gives) yield return parentDef.defName + ": CompProperties_PhobosBatches gives nothing, or no more with its upgrade";
        if (product != null && Math.Max(gives, givesBetter) > product.stackLimit) yield return parentDef.defName + ": CompProperties_PhobosBatches gives more than one stack of " + product.defName;
        PlantSpec? plant = parentDef.GetCompProperties<CompProperties_PhobosPlant>()?.plant?.plant;
        if (plant?.batch is not { byHand: true } batch) yield return parentDef.defName + ": CompProperties_PhobosBatches is on no plant whose batch is begun by hand";
        else if (plant.Vessel(vessel) < 0 || !batch.steps.Exists(step => step.key == readyStep)) yield return parentDef.defName + ": CompProperties_PhobosBatches names a vessel or a step its plant has not";
        if (plant == null) yield break;
        foreach (PhobosBatchProduct each in products)
        {
            string who = parentDef.defName + ": what the batch " + each.batch + " gives";
            if (!plant.batches.Exists(kind => kind.key == each.batch)) yield return who + " names no other kind of batch of its plant";
            if (each.product == null || each.gives <= 0) yield return who + " is nothing, or none of it";
            else if (each.gives > each.product.stackLimit) yield return who + " is more than one stack of " + each.product.defName;
            if (each.vessel != "" && plant.Vessel(each.vessel) < 0) yield return who + " is made in no vessel of its plant";
            if (each.readyStep != "" && !plant.AllSteps().Exists(step => step.key == each.readyStep)) yield return who + " waits in no step of its plant";
        }
        foreach (PlantBatchSpec kind in plant.batches)
        {
            if (!products.Exists(each => each.batch == kind.key)) yield return parentDef.defName + ": nothing says what the batch " + kind.key + " gives";
        }
    }
}

/// <summary>
/// The batches of a works that a chemist begins and somebody empties (Framework 0.1069.0; docs/development/machines-and-chemistry/chemistry-fine-chemicals.md, FC63 to FC65 and FC69). It
/// keeps what the player asks (how much to keep about, who may begin one, one batch now), who began the batch under way and what it will give, and how long it has stood. The figures are
/// <see cref="HandBatchRule"/>'s; the steps are the plant's.
/// </summary>
public class CompPhobosBatches : ThingComp, ISteadyLook, IPlantTrouble, IBuildingMachine, IPlantWindowRows
{
    /// <summary>The steps of the two rows of buttons.</summary>
    public static readonly int[] KeepSteps = HatchLevels.OutSteps, SkillSteps = { HandBatchRule.LeastSkill, 8, HandBatchRule.MasterSkill };
    /// <summary>What a line of the building's log holds in its system's place when it is about a batch: who began it, and how many it gave.</summary>
    const string LogSystem = "PhobosBatches";
    /// <summary>A halt shorter than this, hours, is not told: the look at which a step begins finds its neutrons not yet come.</summary>
    const double TellAfter = 0.25;
    const double LookHours = 250.0 / GenDate.TicksPerHour;

    int keepAtLeast, leastSkill = HandBatchRule.LeastSkill;
    bool oneNow;
    /// <summary>How much of each other kind the player would keep, by the kind's key (Framework 0.1072.0): a works of several kinds keeps a level for each.</summary>
    Dictionary<string, int> keepOfKind = new();
    /// <summary>The batch under way: the most it could give, the chemist's share, the share standing has left, how long it has stood, and who began it.</summary>
    int whole;
    double share = 1, kept = 1, stood;
    string begunBy = "";

    [Unsaved]
    CompPhobosPlant? plant;
    [Unsaved]
    CompPhobosNeutronUser? neutrons;

    public CompProperties_PhobosBatches Props => (CompProperties_PhobosBatches)props;
    public ThingWithComps Building => parent;
    public CompPhobosPlant? Plant => plant;
    PlantBatch? Batch => plant?.Run?.Batch;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        plant = parent.GetComp<CompPhobosPlant>();
        neutrons = parent.GetComp<CompPhobosNeutronUser>();
        MapRegistry<CompPhobosBatches>.Add(parent.Map, this);
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<CompPhobosBatches>.Remove(map, this);
        MapRegistry<ISteadyLook>.Remove(map, this);
        base.PostDeSpawn(map, mode);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref keepAtLeast, "PhobosBatches_keepAtLeast");
        Scribe_Values.Look(ref leastSkill, "PhobosBatches_leastSkill", HandBatchRule.LeastSkill);
        Scribe_Values.Look(ref oneNow, "PhobosBatches_oneNow");
        Scribe_Values.Look(ref whole, "PhobosBatches_whole");
        Scribe_Values.Look(ref share, "PhobosBatches_share", 1);
        Scribe_Values.Look(ref kept, "PhobosBatches_kept", 1);
        Scribe_Values.Look(ref stood, "PhobosBatches_stood");
        Scribe_Values.Look(ref begunBy, "PhobosBatches_begunBy", "");
        Scribe_Collections.Look(ref keepOfKind, "PhobosBatches_keepOfKind", LookMode.Value, LookMode.Value);
        keepOfKind ??= new Dictionary<string, int>();
    }

    // ---- Which kind, and what it gives ----

    /// <summary>The kind of batch under way or, between batches, the one a control asks for next; "" for a works that makes one thing.</summary>
    public string Kind => plant?.Run?.Batch is { } batch && Props.products.Count > 0 ? KeyOf(batch.Kind) : "";

    string KeyOf(int kind) => plant?.Run?.Spec.AllBatches() is { } all && kind >= 0 && kind < all.Count ? all[kind].key : "";

    /// <summary>What the kind now under way or asked for gives, or null where nothing says.</summary>
    PhobosBatchProduct? Line => Props.products.Find(each => each.batch == Kind);

    /// <summary>The thing the kind now under way or asked for gives.</summary>
    public ThingDef? Product => Line?.product ?? Props.product;
    /// <summary>The vessel that kind is made in, and the step in which it waits to be emptied.</summary>
    string Vessel => Line is { vessel: not "" } line ? line.vessel : Props.vessel;
    string ReadyStep => Line is { readyStep: not "" } line ? line.readyStep : Props.readyStep;

    // ---- What the player asks ----

    /// <summary>How much of what it is making now the player would keep about the colony. A works of several kinds keeps a level for each.</summary>
    public int KeepAtLeast
    {
        get => Kind is var kind && kind != "" ? keepOfKind.TryGetValue(kind, out int kept) ? kept : 0 : keepAtLeast;
        set
        {
            if (Kind is var kind && kind != "") keepOfKind[kind] = value;
            else keepAtLeast = value;
        }
    }
    public int LeastSkill { get => leastSkill; set => leastSkill = value; }
    /// <summary>One batch is wanted whatever is kept, until somebody has begun it.</summary>
    public bool OneNow { get => oneNow; set => oneNow = value; }

    // ---- The batch ----

    /// <summary>The most a batch begun now could give. The upgrade that gives more is the works' own one kind's.</summary>
    public int Whole => Line is { } line ? line.gives : Props.better != "" && plant?.Fitted(Props.better) == true ? Props.givesBetter : Props.gives;
    public int GivesAt(int skill) => HandBatchRule.Gives(Whole, HandBatchRule.Share(skill), 1);

    public bool UnderWay => Batch?.Now != null;
    /// <summary>It is finished and waits to be emptied: it keeps so for as long as it must.</summary>
    public bool Ready => Batch?.Now is { } now && now.key == ReadyStep && plant!.Run!.Held(plant.Run.Spec.Vessel(Vessel)) > 0.05;
    /// <summary>What the batch under way gives as things stand.</summary>
    public int Gives => HandBatchRule.Gives(whole > 0 ? whole : Whole, share, kept);

    /// <summary>Whether it must be washed out before the kind now asked for can begin (Framework 0.1072.0; FC85).</summary>
    public bool NeedsWash => Batch?.NeedsWash == true;

    /// <summary>Whether a batch under way has stopped part-way, by a power cut, the player's switch or something it lacks. One that waits its turn at a busy source has not.</summary>
    public bool Standing => Batch is { Now: { } step } batch && step.key != ReadyStep
        && (!plant!.HasPower || plant.Tripped || plant.Run!.Stopped || plant.Run.ShutOff || batch.Waiting != null && neutrons is not { WaitsTurn: true });

    public void SteadyLook()
    {
        if (!parent.Spawned || plant?.Run == null || !UnderWay) return;
        bool stands = Standing;
        double before = kept;
        (stood, kept) = HandBatchRule.Stand(stood, kept, LookHours, stands);
        if (!FrameworkMod.Settings.batchesSpoil) kept = before;
        if (stands && Seen.Wants("chemistry.batch-stands", parent, kept < before ? "spoils" : "waits"))
            Seen.Note("chemistry.batch-stands", parent, null, kept < before ? "spoils" : "waits", new[] { new KeyValuePair<string, double>("hoursStood", stood), new KeyValuePair<string, double>("shareKept", kept) });
    }

    // ---- Beginning one ----

    /// <summary>Why no batch could be begun now, whoever came, or null.</summary>
    public string? WhyNot()
    {
        if (plant?.Run is not { Batch: { } batch } run) return "PhobosBatch_NoPower".Translate().Resolve();
        if (Ready) return "PhobosBatch_NotEmptied".Translate().Resolve();
        if (batch.Now != null) return "PhobosBatch_UnderWay".Translate().Resolve();
        if (run.ShutOff || run.NoMoreBatches || run.Stopped) return "PhobosBatch_SwitchedOff".Translate().Resolve();
        if (!plant.HasPower || plant.Tripped) return "PhobosBatch_NoPower".Translate().Resolve();
        if (neutrons is { AnyNear: false }) return "PhobosNeutron_None".Translate(neutrons.Reach.Named("CELLS")).Resolve();
        return batch.CanBegin ? null : batch.Waiting?.waits ?? "PhobosBatch_NotYet".Translate().Resolve();
    }

    /// <summary>Whether another batch is wanted: by the player's press, or because less is about the colony than they would keep.</summary>
    public bool Wanted
    {
        get
        {
            if (oneNow) return true;
            if (KeepAtLeast <= 0 || Product is not { } product) return false;
            int coming = 0;
            IReadOnlyList<CompPhobosBatches> all = MapRegistry<CompPhobosBatches>.On(parent.Map);
            for (int i = 0; i < all.Count; i++) if (all[i].UnderWay && all[i].Product == product) coming += all[i].Gives;
            return HandBatchRule.Wanted(KeepAtLeast, PlantHands.Outside(parent.Map, product), coming);
        }
    }

    /// <summary>A pawn's Intellectual, or -1 for one who has none or can't use it.</summary>
    public static int SkillOf(Pawn pawn) => pawn.skills?.GetSkill(SkillDefOf.Intellectual) is { TotallyDisabled: false } skill ? skill.Level : -1;

    /// <summary>Why this pawn may not begin one now, or null. An order by hand asks only the least skill there is, whatever the player's row says.</summary>
    public string? WhyNot(Pawn pawn, bool forced)
    {
        if (!forced && !Wanted) return "PhobosBatch_NotWanted".Translate().Resolve();
        int least = forced ? HandBatchRule.LeastSkill : leastSkill;
        return SkillOf(pawn) < least ? "PhobosBatch_Unskilled".Translate(least.Named("SKILL")).Resolve() : WhyNot();
    }

    /// <summary>The colonist on this map who would get the most from a batch, of those who may begin one by themselves; null for none.</summary>
    public Pawn? Best()
    {
        Pawn? best = null;
        List<Pawn> pawns = parent.Map.mapPawns.FreeColonistsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            if (!pawns[i].Downed && SkillOf(pawns[i]) >= leastSkill && (best == null || SkillOf(pawns[i]) > SkillOf(best))) best = pawns[i];
        }
        return best;
    }

    /// <summary>Somebody begins a batch: their skill settles what it gives.</summary>
    public void Begin(Pawn pawn)
    {
        if (Batch?.Begin() != true) return;
        (whole, share, kept, stood, oneNow) = (Whole, HandBatchRule.Share(SkillOf(pawn)), 1, 0, false);
        begunBy = pawn.LabelShort;
        if (Seen.Wants("chemistry.batch-begun", parent)) Seen.Note("chemistry.batch-begun", parent, null, null,
            new[] { new KeyValuePair<string, double>("skill", SkillOf(pawn)), new KeyValuePair<string, double>("gives", Gives), new KeyValuePair<string, double>("whole", whole) });
    }

    /// <summary>
    /// Somebody washes the works out, so that the kind now asked for may begin (Framework 0.1072.0; FC85). What is left of the last kind goes with the wash: the vessel it
    /// was made in is emptied.
    /// </summary>
    public void Wash(Pawn pawn)
    {
        if (!NeedsWash || plant?.Run is not { } run) return;
        int pot = run.Spec.Vessel(Vessel);
        if (pot >= 0)
        {
            run.Drain(pot, run.Held(pot), new Passage(StreamRoute.Hands, "wash"));
            Array.Clear(run.VesselOf(Vessel).Moles);
            run.Touch();
        }
        Batch?.Wash();
        if (Seen.Wants("chemistry.batch-washed", parent)) Seen.Note("chemistry.batch-washed", parent, Product?.label, null, null);
    }

    /// <summary>Somebody draws the finished batch off: everything in the pot goes, and what it came to is set down by them and carried to a store.</summary>
    public void Empty(Pawn pawn)
    {
        if (!Ready || plant?.Run is not { } run || Product is not { } product) return;
        int count = Gives, pot = run.Spec.Vessel(Vessel);
        run.Drain(pot, run.Held(pot), new Passage(StreamRoute.Hands, product.defName));
        Array.Clear(run.VesselOf(Vessel).Moles);
        run.Touch();
        Thing made = ThingMaker.MakeThing(product);
        made.stackCount = count;
        int now = Find.TickManager.TicksGame;
        plant.Log.Record(new MachineLine(now, LogSystem, begunBy, count), now);
        if (Seen.Wants("chemistry.batch-emptied", parent)) Seen.Note("chemistry.batch-emptied", parent, count + " " + (Product?.label ?? ""), null,
            new[] { new KeyValuePair<string, double>("count", count), new KeyValuePair<string, double>("whole", whole), new KeyValuePair<string, double>("shareKept", kept) });
        if (GenPlace.TryPlaceThing(made, pawn.Position, pawn.Map, ThingPlaceMode.Near, out Thing placed) && placed != null && HaulAIUtility.HaulToStorageJob(pawn, placed, forced: false) is { } haul)
            pawn.jobs.jobQueue.EnqueueFirst(haul);
    }

    // ---- What it says ----

    /// <summary>What standing does to it, or null while it goes on.</summary>
    string? StandingLine()
    {
        if (stood < TellAfter || !Standing) return null;
        if (!FrameworkMod.Settings.batchesSpoil) return "PhobosBatch_Stands".Translate().Resolve();
        if (stood < HandBatchRule.Grace) return "PhobosBatch_StandsGrace".Translate(Math.Ceiling(HandBatchRule.Grace - stood).ToString("0").Named("HOURS")).Resolve();
        return (kept > HandBatchRule.LeastKept ? "PhobosBatch_Spoils" : "PhobosBatch_Spoilt").Translate(Gives.Named("COUNT"), (Product?.label ?? "").Named("GOOD")).Resolve();
    }

    public string? Trouble => NeedsWash ? "PhobosBatch_WantsWash".Translate((Product?.label ?? "").Named("GOOD"), Mathf.RoundToInt(Props.washTicks / (float)GenDate.TicksPerHour).Named("HOURS")).Resolve() : StandingLine();

    void IBuildingMachine.Troubles(List<string> into) { }

    bool IBuildingMachine.Says(MachineLine line, out string? words)
    {
        words = null;
        if (line.system != LogSystem) return false;
        words = "PhobosBatch_Log".Translate(line.quantity.Named("PAWN"), line.stage.Named("COUNT"), (Product?.label ?? "").Named("GOOD")).Resolve();
        return true;
    }

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned || Batch == null) return "";
        if (Ready) return "PhobosBatch_Ready".Translate(Gives.Named("COUNT"), (Product?.label ?? "").Named("GOOD")).Resolve();
        if (UnderWay) return "PhobosBatch_By".Translate(begunBy.Named("PAWN"), Gives.Named("COUNT"), (Product?.label ?? "").Named("GOOD")).Resolve() + (StandingLine() is { } line ? "\n" + line : "");
        if (!Wanted) return KeepAtLeast > 0 ? "PhobosBatch_Enough".Translate((Product?.label ?? "").Named("GOOD")).Resolve() : "PhobosBatch_Unasked".Translate().Resolve();
        return WhyNot() == null ? "PhobosBatch_WaitsFor".Translate(leastSkill.Named("SKILL")).Resolve() : "";
    }

    float IPlantWindowRows.RowsHeight => BatchRows.Height;
    void IPlantWindowRows.DrawRows(Rect space) => BatchRows.Draw(space, this);
}
