using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Buildings;
using Phobos.Framework.Forecasts;
using Phobos.Framework.Environment;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>What a plant's turnaround takes beside its parts (Framework 0.1027.0; docs/development/machines-and-chemistry/running-a-works.md, HM349). Every figure is authored.</summary>
public class PlantTurnaroundSpec
{
    /// <summary>One builder's days at each stage; making the parts good has its own from their services.</summary>
    public float openDays = 1f, cleanDays = 2f, closeDays = 1f;
    /// <summary>How many may work at it at once.</summary>
    public int hands = 6;
    public int constructionSkill = 6;
    /// <summary>What it takes whatever the parts are like: gaskets, bolts, bricks.</summary>
    public List<ThingDefCountClass> costList = new();
    /// <summary>What makes the cleaning shorter (Framework 0.1050.0), taken where the colony has that many and never waited for: vinegar for a boiler's scale.</summary>
    public ThingDef? cleaner;
    public int cleanerCount = 5;
    /// <summary>The share of the cleaning's work it saves.</summary>
    public float cleanerSaves = 0.5f;
    /// <summary>The folder of the scaffold's pictures (<see cref="ScaffoldRule"/>); none, and it shows none.</summary>
    [NoTranslate] public string scaffold = "";

    public IEnumerable<string> ConfigErrors(PlantSpec plant)
    {
        if (plant.fouling == null) yield return "has a turnaround but nothing builds up in it, so it would never be due";
        if (openDays <= 0f || cleanDays <= 0f || closeDays <= 0f || hands < 1) yield return "has a turnaround with a stage of no work, or no hands";
        if (cleaner != null && (cleanerCount < 1 || cleanerSaves is <= 0f or >= 1f)) yield return "has a turnaround whose cleaner is none, or saves nothing or all of the work";
        if (cleaner != null && costList.Any(line => line.thingDef == cleaner)) yield return "has a turnaround that takes its cleaner anyway";
        if (costList.Any(line => line.thingDef == null)) yield return "has a turnaround that takes materials that are not there";
    }
}

/// <summary>
/// A plant's turnaround (Framework 0.1027.0; docs/development/machines-and-chemistry/running-a-works.md, HM349 to HM352): planned for a day, its goods brought before
/// it, then shut, cooled, opened, cleaned, made good and closed, by many hands and the same builders' jobs as mending. Everything in it is then as new, for less than
/// mending each part alone. The figures are <see cref="FoulingRule"/>'s and <see cref="TurnaroundRule"/>'s.
/// </summary>
public sealed class PlantTurnaround : MendWork, IBuildingWork, IBuildingWorkHands
{
    /// <summary>A letter comes this long before the foulest part fails, days: a season.</summary>
    public const int WarnDays = GenDate.DaysPerQuadrum;

    readonly CompPhobosPlant comp;
    TurnaroundStage stage;
    /// <summary>The day it is planned for, game ticks, and whether that is the end of the harvest.</summary>
    int plannedFor;
    bool afterHarvest;
    /// <summary>What it takes and the work of making the parts good, fixed as the plant is shut: while it is only planned both follow the parts' wear.</summary>
    Dictionary<ThingDef, int> goods = new();
    float mendWork;
    /// <summary>The failure its letter has been sent for, counted from the last clean; -1 for none.</summary>
    int warnedOf = -1;
    [Unsaved]
    bool registered;

    public PlantTurnaround(CompPhobosPlant comp) => this.comp = comp;

    /// <summary>What its turnaround takes, or null for a plant that has none.</summary>
    public PlantTurnaroundSpec? Spec => comp.Props.plant?.turnaround;
    public TurnaroundStage Stage => stage;
    /// <summary>Whether the plant is shut for it.</summary>
    public bool Holds => stage > TurnaroundStage.Planned;
    /// <summary>Whether it stands open, with its scaffold up.</summary>
    public bool Open => stage > TurnaroundStage.Cooling;
    public bool AfterHarvest => afterHarvest;
    /// <summary>Days until the day it is planned for.</summary>
    public float DaysToGo => Mathf.Max(0f, (plannedFor - Find.TickManager.TicksGame) / (float)GenDate.TicksPerDay);

    // ---- What it takes ----

    /// <summary>What it would take now: every part's own mending at its share, and what the turnaround itself takes.</summary>
    public (Dictionary<ThingDef, int> goods, float mendWork) Takes()
    {
        var takes = new Dictionary<ThingDef, int>();
        float work = 0f;
        if (Spec is not { } spec || comp.Run is not { } run) return (takes, work);
        foreach (PlantPartService service in comp.Props.plant!.services)
        {
            float health = (float)run.HealthOf(run.Spec.Part(service.part));
            if (health >= 1f) continue;
            work += (float)(MendRule.Work(service.work, health, service.whole) * TurnaroundRule.Share);
            foreach ((ThingDef what, int count) in comp.Mending.Needs(service.part, health)) takes[what] = takes.TryGetValue(what, out int before) ? before + count : count;
        }
        foreach (ThingDef what in takes.Keys.ToList()) takes[what] = TurnaroundRule.Goods(takes[what]);
        foreach (ThingDefCountClass line in spec.costList) takes[line.thingDef] = takes.TryGetValue(line.thingDef, out int before) ? before + line.count : line.count;
        // Never asked for: only what lies there to be had, or was brought already, is counted in.
        if (spec.cleaner is { } cleaner && !takes.ContainsKey(cleaner) && Delivered(cleaner) + PlantHands.Outside(comp.parent.Map, cleaner) + Carried(cleaner) >= spec.cleanerCount)
            takes[cleaner] = spec.cleanerCount;
        return (takes, work);
    }

    /// <summary>What of it is in somebody's hands, on its way here as likely as not.</summary>
    int Carried(ThingDef what) => comp.parent.Map.mapPawns.FreeColonistsAndPrisonersSpawned.Sum(pawn => pawn.carryTracker?.CarriedThing is { } held && held.def == what ? held.stackCount : 0);

    /// <summary>Whether these goods have what makes its cleaning shorter (Framework 0.1050.0).</summary>
    bool Cleans(Dictionary<ThingDef, int> with) => Spec?.cleaner is { } cleaner && with.ContainsKey(cleaner);
    float CleaningWork(bool helped) => StagedBuildRule.StageWork(Spec!.cleanDays, helped ? 1f - Spec.cleanerSaves : 1f);

    float WorkOf(TurnaroundStage at) => at switch
    {
        TurnaroundStage.Opening => StagedBuildRule.StageWork(Spec!.openDays, 1f),
        TurnaroundStage.Cleaning => CleaningWork(Cleans(goods)),
        TurnaroundStage.Mending => Mathf.Max(1f, mendWork),
        TurnaroundStage.Closing => StagedBuildRule.StageWork(Spec!.closeDays, 1f),
        _ => 0f,
    };

    /// <summary>The days it would stand, were it begun now.</summary>
    public float DaysItTakes()
    {
        (Dictionary<ThingDef, int> takes, float mending) = Takes();
        float work = WorkOf(TurnaroundStage.Opening) + CleaningWork(Cleans(takes)) + WorkOf(TurnaroundStage.Closing) + mending;
        return (float)TurnaroundRule.Days(work, Spec!.hands);
    }

    // ---- The order ----

    /// <summary>The days until the harvest is in here, or why nobody can say.</summary>
    public (int days, string? why) HarvestIn()
    {
        if (MapComponent_PhobosFrostCalendar.For(comp.parent.Map) is not { Measured: true } calendar) return (0, "PhobosTurnaround_NoSeasons".Translate().Resolve());
        return FrostCalendarRule.Season(calendar.Calendar) switch
        {
            FrostSeason.Seasons => (TurnaroundRule.DaysToHarvestIn(calendar.Today, FrostCalendarRule.UsualAutumnDay(calendar.Calendar)), null),
            FrostSeason.Unknown => (0, "PhobosTurnaround_SeasonsUnknown".Translate().Resolve()),
            FrostSeason.AllYear => (0, "PhobosTurnaround_FrostAllYear".Translate().Resolve()),
            _ => (0, "PhobosTurnaround_NoSeasons".Translate().Resolve()),
        };
    }

    /// <summary>Plans it for so many days from now; its goods are brought from today.</summary>
    public void Plan(int days, bool harvest)
    {
        if (Spec == null || Holds) return;
        stage = TurnaroundStage.Planned;
        plannedFor = Find.TickManager.TicksGame + days * GenDate.TicksPerDay;
        afterHarvest = harvest;
        if (Seen.Wants("framework.turnaround-planned", comp.parent, harvest ? "harvest" : days == 0 ? "now" : "later"))
            Seen.Note("framework.turnaround-planned", comp.parent, comp.parent.def.defName, harvest ? "harvest" : days == 0 ? "now" : "later");
        Look();
    }

    /// <summary>The other plants of its works that have a turnaround and are not at one: what a shared stop takes in.</summary>
    public List<CompPhobosPlant> Others() => WorksSheet.Of(comp).Faces.Where(face => face.Plant is { } plant && plant != comp && plant.Turnaround.Spec != null && !plant.Turnaround.Holds)
        .Select(face => face.Plant!).ToList();

    /// <summary>Calls it off: what was brought is put down, and a plant that stands open is closed as it was, with nothing made good.</summary>
    public void CallOff()
    {
        if (stage == TurnaroundStage.None) return;
        bool shut = Holds;
        StopWork(comp.parent.MapHeld);
        End();
        if (shut) Messages.Message("PhobosTurnaround_CalledOff".Translate(comp.parent.LabelNoParenthesisCap.Named("BUILD")), comp.parent, MessageTypeDefOf.NeutralEvent, historical: false);
    }

    void End()
    {
        stage = TurnaroundStage.None;
        afterHarvest = false;
        goods.Clear();
        comp.Run?.Stop(false);
        Look();
        Redraw();
    }

    void Redraw()
    {
        if (comp.parent.Spawned) comp.parent.DirtyMapMesh(comp.parent.Map);
    }

    // ---- Its look ----

    /// <summary>Once a look of the plant's: begins on its day once its goods are there, opens it once it is cool, and warns a season before its foulest part fails.</summary>
    public void Look()
    {
        if (comp.Run is not { } run || !comp.parent.Spawned) return;
        if (Spec == null)
        {
            // An update took its turnaround away while goods lay in it.
            if (delivered.Count > 0) StopWork(comp.parent.Map);
            return;
        }
        plannedGoods = null;
        Register();
        run.Stop(Holds);
        if (stage == TurnaroundStage.Planned && Find.TickManager.TicksGame >= plannedFor && Missing().Count == 0) Begin(run);
        else if (stage == TurnaroundStage.Cooling && run.Hottest() < PlantSpec.Kelvin(TurnaroundRule.OpensBelow)) Next();
        if (InHand(run) || run.JustFailed >= 0 || warnedOf == run.Failures || comp.parent.Faction != Faction.OfPlayer || DaysToFailure(run) > WarnDays) return;
        warnedOf = run.Failures;
        Find.LetterStack.ReceiveLetter("PhobosTurnaround_WarnLabel".Translate(comp.parent.LabelNoParenthesis.Named("BUILD")), "PhobosTurnaround_WarnText".Translate(comp.parent.LabelNoParenthesis.Named("BUILD"),
            FailsLabel(run).Named("PART"), DaysWords(DaysToFailure(run)).Named("TIME"), run.Spec.fouling!.label.Named("DIRT")), LetterDefOf.NegativeEvent, comp.parent);
        if (Seen.Wants("framework.turnaround-warned", comp.parent)) Seen.Note("framework.turnaround-warned", comp.parent, comp.parent.def.defName, null, new[] { new KeyValuePair<string, double>("days", DaysToFailure(run)) });
    }

    /// <summary>The builders' jobs see it only while there is something for them, so an idle one costs them nothing and never decides how many may mend.</summary>
    internal void Register()
    {
        bool wanted = stage != TurnaroundStage.None;
        if (wanted == registered) return;
        registered = wanted;
        if (wanted) MapRegistry<IBuildingWork>.Add(comp.parent.Map, this);
        else MapRegistry<IBuildingWork>.Remove(comp.parent.Map, this);
    }

    /// <summary>The building leaves the map. Lifted to be set down again, its turnaround goes along.</summary>
    public void Despawned(Map map)
    {
        if (registered) MapRegistry<IBuildingWork>.Remove(map, this);
        registered = false;
        if (stage != TurnaroundStage.None && !BuildingWorks.GoesAlong(comp.parent)) StopWork(map);
    }

    void Begin(PlantRun run)
    {
        (goods, mendWork) = Takes();
        comp.Mending.StopWork(comp.parent.Map);
        stage = TurnaroundStage.Cooling;
        workDone = 0f;
        run.Stop(true);
        Messages.Message("PhobosTurnaround_Shut".Translate(comp.parent.LabelNoParenthesisCap.Named("BUILD")), comp.parent, MessageTypeDefOf.NeutralEvent);
        Noted();
    }

    void Noted()
    {
        if (Seen.Wants("framework.turnaround-stage", comp.parent, stage.ToString())) Seen.Note("framework.turnaround-stage", comp.parent, comp.parent.def.defName, stage.ToString());
    }

    void Next()
    {
        workDone = 0f;
        stage++;
        Noted();
        if (stage is TurnaroundStage.Opening) Redraw();
    }

    // ---- As the builders' jobs see it ----

    public override ThingWithComps Building => comp.parent;
    public override int SkillNeeded => Spec?.constructionSkill ?? 0;
    public override float Progress => WorkOf(stage) <= 0f ? 0f : Mathf.Clamp01(workDone / WorkOf(stage));
    public int Hands => Holds ? Spec!.hands : ManyHandsRule.BySize(comp.parent.def.size.Area);
    public override bool ReadyForWork => Open && !WantsMaterials;
    /// <summary>What it takes while it is only planned, worked out once a look, as every builder's search asks.</summary>
    [Unsaved]
    Dictionary<ThingDef, int>? plannedGoods;

    Dictionary<ThingDef, int> Goods => stage == TurnaroundStage.Planned ? plannedGoods ??= Takes().goods : goods;

    public bool WantsMaterials
    {
        get
        {
            if (stage is TurnaroundStage.None or TurnaroundStage.Closing) return false;
            foreach ((ThingDef what, int count) in Goods)
            {
                if (Delivered(what) < count) return true;
            }
            return false;
        }
    }

    /// <summary>Goods are brought from the day it is planned, for every stage at once, so the plant stands no longer than the work takes.</summary>
    public override List<(ThingDef what, int count)> Missing()
    {
        if (stage is TurnaroundStage.None or TurnaroundStage.Closing) return new List<(ThingDef, int)>();
        return MissingOf(Goods.Select(line => (line.Key, line.Value)).ToList());
    }

    public override bool Work(Pawn pawn, float amount)
    {
        if (!ReadyForWork) return true;
        PlantBooks.Mended(comp, pawn, amount);
        workDone += amount;
        if (workDone < WorkOf(stage)) return false;
        if (stage == TurnaroundStage.Closing) Finish();
        else Next();
        return true;
    }

    /// <summary>What was brought goes in, at the very end, so a turnaround called off gives all of it back; what is over is put down.</summary>
    void UseGoods()
    {
        if (Cleans(goods) && Seen.Wants("framework.turnaround-cleaner", comp.parent)) Seen.Note("framework.turnaround-cleaner", comp.parent, comp.parent.def.defName);
        foreach (KeyValuePair<ThingDef, int> line in goods) delivered[line.Key] = Delivered(line.Key) - line.Value;
        delivered.RemoveAll(pair => pair.Value <= 0);
        if (delivered.Count > 0) BuildingWorks.PutDown(delivered, comp.parent.Position, comp.parent.Map);
        delivered = new Dictionary<ThingDef, int>();
    }

    void Finish()
    {
        PlantRun run = comp.Run!;
        double dirt = FoulingRule.Dirt(run.Runs);
        // A part changed whole gives back what its mending would.
        var back = new Dictionary<ThingDef, int>();
        foreach (PlantPartService service in comp.Props.plant!.services.Where(service => service.whole && run.HealthOf(run.Spec.Part(service.part)) < 1))
        {
            foreach (ThingDefCountClass line in service.costList)
            {
                int count = MendRule.GivesBack(line.count, service.givesBack);
                if (count > 0) back[line.thingDef] = back.TryGetValue(line.thingDef, out int before) ? before + count : count;
            }
        }
        if (back.Count > 0) BuildingWorks.PutDown(back, comp.parent.Position, comp.parent.Map);
        UseGoods();
        run.MakeGood();
        comp.Mending.AllMade();
        warnedOf = -1;
        comp.parent.GetComp<CompPhobosRunningDays>()?.Serviced();
        comp.LogTurnaround();
        Finished();
        End();
        Find.LetterStack.ReceiveLetter("PhobosTurnaround_DoneLabel".Translate(comp.parent.LabelNoParenthesis.Named("BUILD")), "PhobosTurnaround_DoneText".Translate(comp.parent.LabelNoParenthesis.Named("BUILD")), LetterDefOf.PositiveEvent, comp.parent);
        bool held = run.Runs <= 0 && Enumerable.Range(0, run.Spec.parts.Count).All(part => run.HealthOf(part) >= 1);
        if (Seen.WantsResult("framework.turnaround-done", held, comp.parent))
            Seen.Result("framework.turnaround-done", held, comp.parent, comp.parent.def.defName, null, new[] { new KeyValuePair<string, double>("fouledBefore", dirt), new KeyValuePair<string, double>("runsAfter", run.Runs) });
    }

    protected override void Cleared() { }

    // ---- What comes of putting it off ----

    public static double DaysToDue(PlantRun run) => FoulingRule.DaysTo(run.Runs, FoulingRule.Due, run.RunsPerDay);
    public static double DaysToFailure(PlantRun run) => FoulingRule.DaysTo(run.Runs, FoulingRule.FailsAt(run.Failures), run.RunsPerDay);
    public static string FailsLabel(PlantRun run) => run.Spec.parts[run.Spec.Part(run.Spec.fouling!.fails)].label;

    /// <summary>Its foulest part has failed, as it was told it would.</summary>
    internal void PartFailed(PlantRun run)
    {
        comp.LogFailed(run.Spec.parts[run.JustFailed].key);
        if (Seen.Wants("framework.fouling-failed", comp.parent)) Seen.Note("framework.fouling-failed", comp.parent, run.Spec.parts[run.JustFailed].key, comp.parent.def.defName, new[] { new KeyValuePair<string, double>("runs", run.Runs) });
        if (comp.parent.Faction != Faction.OfPlayer) return;
        Find.LetterStack.ReceiveLetter("PhobosTurnaround_FailedLabel".Translate(comp.parent.LabelNoParenthesis.Named("BUILD")), "PhobosTurnaround_FailedText".Translate(comp.parent.LabelNoParenthesis.Named("BUILD"),
            run.Spec.parts[run.JustFailed].label.Named("PART"), run.Spec.fouling!.label.Named("DIRT")), LetterDefOf.NegativeEvent, comp.parent);
    }

    /// <summary>Whether a turnaround comes before the failure: under way, or planned for a day before it, with its goods there by then.</summary>
    bool InHand(PlantRun run) => Holds || (stage == TurnaroundStage.Planned && DaysToGo < DaysToFailure(run) && (DaysToGo > 0f || !WantsMaterials));

    /// <summary>For the machines' one alert: its foulest part fails within a season.</summary>
    public string? Trouble(PlantRun run)
    {
        if (Spec == null || InHand(run) || DaysToFailure(run) > WarnDays) return null;
        return "PhobosTurnaround_Trouble".Translate(FailsLabel(run).Named("PART"), DaysWords(DaysToFailure(run)).Named("TIME")).Resolve();
    }

    // ---- Words ----

    /// <summary>A span of days in the game's own words: "1.3 years", "6 days".</summary>
    public static string DaysWords(double days) => ((int)Math.Min(int.MaxValue, days * GenDate.TicksPerDay)).ToStringTicksToPeriod(allowSeconds: false);

    public static string Listed(IEnumerable<KeyValuePair<ThingDef, int>> goods)
    {
        List<string> lines = goods.Where(line => line.Value > 0).Select(line => line.Key.label + " x" + line.Value).ToList();
        return lines.Count == 0 ? "PhobosUpgrade_CostNothing".Translate().Resolve() : lines.ToCommaList(useAnd: true);
    }

    /// <summary>Where it stands, in one line: for the building's own text and its window.</summary>
    public string? StageLine()
    {
        if (stage == TurnaroundStage.None || comp.Run is not { } run) return null;
        List<(ThingDef what, int count)> missing = Missing();
        string wants = missing.Count == 0 ? "" : " " + "PhobosTurnaround_Wants".Translate(Listed(missing.Select(line => new KeyValuePair<ThingDef, int>(line.what, line.count))).Named("GOODS")).Resolve();
        string line = stage switch
        {
            TurnaroundStage.Planned when DaysToGo <= 0f => "PhobosTurnaround_PlannedNow".Translate().Resolve(),
            TurnaroundStage.Planned => (afterHarvest ? "PhobosTurnaround_PlannedHarvest" : "PhobosTurnaround_Planned").Translate(DaysWords(DaysToGo).Named("TIME")).Resolve(),
            TurnaroundStage.Cooling => "PhobosTurnaround_Cooling".Translate(CompPhobosHeatedStore.Celsius(run.Hottest()).Named("NOW"), CompPhobosHeatedStore.Celsius(PlantSpec.Kelvin(TurnaroundRule.OpensBelow)).Named("OPENS")).Resolve(),
            _ => "PhobosTurnaround_Working".Translate(StageLabel(stage).Named("STAGE"), Progress.ToStringPercent().Named("SHARE"), Hands.Named("HANDS")).Resolve(),
        };
        return line + wants;
    }

    public static string StageLabel(TurnaroundStage stage) => (stage switch
    {
        TurnaroundStage.Cooling => "PhobosTurnaround_StageCooling".Translate(),
        TurnaroundStage.Opening => "PhobosTurnaround_StageOpening".Translate(),
        TurnaroundStage.Cleaning => "PhobosTurnaround_StageCleaning".Translate(),
        TurnaroundStage.Mending => "PhobosTurnaround_StageMending".Translate(),
        _ => "PhobosTurnaround_StageClosing".Translate(),
    }).Resolve();

    // ---- Its scaffold ----

    [Unsaved]
    List<(ScaffoldPiece piece, Material material)>? scaffold;

    /// <summary>Lays the scaffold over the plant while it is open, above its own picture and all that is laid on it.</summary>
    public void Print(SectionLayer layer)
    {
        if (!Open || Spec is not { scaffold: { Length: > 0 } folder }) return;
        IntVec2 size = comp.parent.RotatedSize;
        scaffold ??= new List<(ScaffoldPiece, Material)>();
        scaffold.Clear();
        foreach (ScaffoldPiece piece in ScaffoldRule.Pieces(size.x, size.z)) scaffold.Add((piece, MaterialPool.MatFrom(folder + "/" + piece.Picture, ShaderDatabase.Cutout)));
        Vector3 centre = comp.parent.TrueCenter();
        float lift = 0.1f;
        foreach ((ScaffoldPiece piece, Material material) in scaffold)
        {
            Printer_Plane.PrintPlane(layer, centre + new Vector3((float)piece.X, lift, (float)piece.Z), new Vector2((float)piece.W, (float)piece.H), material, (float)piece.Turn);
            lift += 0.002f;
        }
    }

    // ---- The save ----

    public void ExposeData()
    {
        Scribe_Values.Look(ref warnedOf, "PhobosTurnaround_warned", -1);
        string at = stage.ToString();
        Scribe_Values.Look(ref at, "PhobosTurnaround_stage", nameof(TurnaroundStage.None));
        if (Scribe.mode == LoadSaveMode.LoadingVars && !Enum.TryParse(at, out stage)) stage = TurnaroundStage.None;
        // A plant with none under way writes nothing more.
        if (Scribe.mode == LoadSaveMode.Saving && stage == TurnaroundStage.None) return;
        Scribe_Values.Look(ref plannedFor, "PhobosTurnaround_day");
        Scribe_Values.Look(ref afterHarvest, "PhobosTurnaround_harvest");
        Scribe_Values.Look(ref mendWork, "PhobosTurnaround_mendWork");
        Scribe_Collections.Look(ref goods, "PhobosTurnaround_goods", LookMode.Def, LookMode.Value);
        ExposeWork("PhobosTurnaround_work", "PhobosTurnaround_brought");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        goods ??= new Dictionary<ThingDef, int>();
        goods.RemoveAll(pair => pair.Key == null);
        // A plant whose blueprint has none any more.
        if (Spec == null) stage = TurnaroundStage.None;
    }
}
