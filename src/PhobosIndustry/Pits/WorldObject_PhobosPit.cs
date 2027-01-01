using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Items;
using Phobos.Framework.PowerLines;
using Phobos.Framework.WorldLines;
using Phobos.Framework.WorldMap;
using Phobos.Industry.People;
using Phobos.Industry.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Pits;

/// <summary>What is known of a pit, in kilograms: the store, the digging of late, and what its works made. <paramref name="Since"/> is when that was last heard, or null for now.</summary>
public readonly record struct PitKnown(double Store, double Lately, double Made, double Charred, int? Since);

/// <summary>
/// A pit on the world map (D'thorga Industry 0.12.0; docs/development/world/open-cut.md, HM370 to HM375): founded by a caravan, built in stages from what caravans bring, and dug by whoever is there.
/// It has no map. <b>Three kinds of hands</b> (the owner, 30 Dec 2026: "All three as possible options?"): a caravan that has halted there with its machines, people of the colony's who live in the pit
/// (<see cref="SettledPeople"/>), and hired hands from towns near by.
/// <para>It is the colony's own, so it does not count among the 40 places of the towns and is never closed for one.</para>
/// <para><b>Cost</b>: once a game hour a look at who is on its tile; once a day one sum. Nothing between, and nothing at all without a pit.</para>
/// <para><b>Every key here is in saves: never rename one.</b></para>
/// </summary>
public partial class WorldObject_PhobosPit : WorldObject
{
    static readonly PhobosPitExtension None = new();

    SiteBuild? build;
    // Whether its first stage took a bank against a river: said once, as it is founded, since the stages follow from it.
    bool river;

    // What the seed laid here, written when it is founded: a later change of the figures never takes away a seam somebody already digs.
    double held;
    bool presses;
    double dug;
    double store;
    // Hands counted since the last day's sum, in days of one person.
    double today;
    double lately;
    int daysDug;
    bool warned, toldFull, toldEnd;
    bool radio;

    // What was last known of it from afar, for as long as nobody can say.
    int knownAt = -1;
    double knownStore, knownLately;

    Material? material; // not saved: made again from the picture
    string? materialFor; // not saved: goes with the material

    public PhobosPitExtension Kind => def.GetModExtension<PhobosPitExtension>() ?? None;
    public PitFigures F => Kind.figures;
    public SiteBuild Build => build ??= new SiteBuild(Kind.Stages(river), "PhobosPit");
    PitStage? Standing => Build.Standing as PitStage;

    /// <summary>What still lies in the ground, in kilograms.</summary>
    public double Left => Math.Max(0.0, held - dug);
    public double Store => store;
    public bool Presses => presses;
    /// <summary>What a day has brought up on average over the last fifteen, in kilograms.</summary>
    public double Lately => lately;
    /// <summary>What can lie there waiting.</summary>
    public double Holds => Standing?.holds ?? 0.0;
    double Room => Math.Max(0.0, Holds - store);
    public bool Digs => Standing is { digs: > 0f } && Left > 0.0;

    public static WorldObject_PhobosPit Found(WorldObjectDef kind, PlanetTile tile)
    {
        var pit = (WorldObject_PhobosPit)WorldObjectMaker.MakeWorldObject(kind);
        pit.Tile = tile;
        pit.SetFaction(Faction.OfPlayer);
        pit.river = PhobosPitExtension.River(tile);
        PitSeam seam = PitGround.Seam(kind, tile);
        (pit.held, pit.presses) = (seam.Kilograms, seam.Presses);
        pit.Build.Founded();
        Find.WorldObjects.Add(pit);
        pit.Learn();
        return pit;
    }

    // ---- The hour and the day ----

    protected override void Tick()
    {
        base.Tick();
        if (Destroyed) return;
        int turn = Find.TickManager.TicksGame + ID;
        if (turn % GenTicks.TickRareInterval == 0) People.LastOnesOut();
        if (turn % GenDate.TicksPerHour != 0) return;
        Hour();
        if (turn % GenDate.TicksPerDay == 0) Day();
    }

    /// <summary>Whether what the stage being built takes is all there, so that whoever can build is building and not digging.</summary>
    bool BuildingNow => Site is { } site && !site.Wanting(nextStageOnly: true).Any();

    void Hour()
    {
        const float Days = 1f / GenDate.HoursPerDay;
        List<Caravan> camped = People.Camped();
        bool building = BuildingNow;
        if (building)
        {
            if (Site!.Work(People.Builders(), Days, Tile)) FinishStage(built: true);
        }
        DoWork(camped, building, Days, work: true);
        WorksHour();
        if (camped.Count > 0) Learn();
    }

    /// <summary>What stands beside it, for an hour: the works before the station burns for them.</summary>
    void WorksHour()
    {
        GasHour();
        BurnHour();
    }

    /// <summary>One day's sum: what was dug, what was paid and what was eaten. The dev button calls it too.</summary>
    internal void Day()
    {
        double brought = Digs ? PitRule.Dig(today, Standing!.digs, Room, Left, F) : 0.0;
        double before = store, leftBefore = Left, hands = today;
        today = 0.0;
        dug += brought;
        store += brought;
        if (Digs || daysDug > 0) lately = PitRule.Lately(lately, brought, daysDug++);
        bool held = Math.Abs(store - before - brought) < 0.01 && Math.Abs(leftBefore - Left - brought) < 0.01;
        DredgerDay(brought, hands);
        FireDay(brought);
        WorksDay();
        People.PayDay();
        People.Eat();
        if (brought > 0.0 && Seen.WantsResult("industry.pit-day", held))
            Seen.Result("industry.pit-day", held, null, Label + ": " + brought.ToString("0") + " kg", null, new[]
            {
                new KeyValuePair<string, double>("kilograms", brought), new KeyValuePair<string, double>("people", People.Lodgers.Count + People.Hired), new KeyValuePair<string, double>("left", Left),
            });
        Tell();
        if (Speaks) Learn();
    }

    /// <summary>What a day may have to say: the store full, the last year begun, and the end of it.</summary>
    void Tell()
    {
        if (!Digs)
        {
            if (Build.Done == 0 || held <= 0.0 || Left > 0.0 || toldEnd) return;
            toldEnd = true;
            PitWords.Letter("PhobosPit_EndLabel", "PhobosPit_End".Translate(Label.Named("PIT"), Good) + DeeperYet, LetterDefOf.NeutralEvent, this);
            if (Seen.Wants("industry.pit-end", null, "ended")) Seen.Note("industry.pit-end", null, Label, "ended", new[] { new KeyValuePair<string, double>("dug", dug), new KeyValuePair<string, double>("held", held) });
            return;
        }
        if (Room > 0.5) toldFull = false;
        else if (!toldFull)
        {
            toldFull = true;
            Messages.Message("PhobosPit_Full".Translate(Label.Named("PIT"), PitWords.Tonnes(store).Named("TONNES")).Resolve(), this, MessageTypeDefOf.NeutralEvent, historical: false);
        }
        if (warned || daysDug < 15 || !PitRule.Ending(Left, lately, F)) return;
        warned = true;
        PitWords.Letter("PhobosPit_EndingLabel", "PhobosPit_Ending".Translate(Label.Named("PIT"), Good, PitWords.Tonnes(Left).Named("TONNES"), PitWords.Lasts(Left, lately).Named("TIME")) + DeeperYet, LetterDefOf.NeutralEvent, this);
        if (Seen.Wants("industry.pit-end", null, "warned"))
            Seen.Note("industry.pit-end", null, Label, "warned", new[] { new KeyValuePair<string, double>("days", PitRule.DaysLeft(Left, lately) ?? -1.0) });
    }

    /// <summary>That a dredger would find more here, where one could and none does.</summary>
    string DeeperYet => Dredger == null || HasDredger ? "" : "\n\n" + "PhobosPit_EndDeeper".Translate(Dredger.label.Named("DREDGER")).Resolve();

    NamedArgument Good => Kind.good.label.Named("WHAT");

    internal void FinishStage(bool quietly = false, bool built = false)
    {
        if (Site is { } site && site != Build)
        {
            if (site == Refit)
            {
                FinishRefit(built);
                return;
            }
            FinishWorkStage(site, built);
            return;
        }
        if (Build.Stage is not { } stage) return;
        Build.Finish();
        Find.World.renderer.Notify_StaticWorldObjectPosChanged();
        Learn();
        if (quietly) return;
        string can = Standing is not { digs: > 0f } face ? "PhobosPit_CannotDigYet".Translate().Resolve() : "PhobosPit_CanDig".Translate(PitWords.Tonnes(face.holds).Named("TONNES")).Resolve();
        PitWords.Letter(Build.Finished ? "PhobosPit_DoneLabel" : "PhobosPit_StageDoneLabel", Build.Stage is { } next
            ? "PhobosPit_StageDone".Translate(Label.Named("PIT"), stage.label.Named("STAGE"), next.label.Named("NEXT"), next.CostText.Named("COST"), can.Named("CAN"))
            : "PhobosPit_Done".Translate(Label.Named("PIT"), stage.label.Named("STAGE"), can.Named("CAN")), LetterDefOf.PositiveEvent, this);
        if (built && Seen.Wants("industry.pit-stage", null, Build.Finished ? "finished" : "stage"))
            Seen.Note("industry.pit-stage", null, Label + ", " + stage.label, Build.Finished ? "finished" : "stage", new[] { new KeyValuePair<string, double>("done", Build.Done) });
    }

    // ---- What is known of it from afar (HM373) ----

    /// <summary>Whether a power line touches it: its workers send word along the poles.</summary>
    bool OnLine => WorldComponent_PhobosPowerLines.Current is { } lines && lines.TouchingAll(Tile).Any(static span => span.built);

    public bool HasRadio => radio;
    /// <summary>Whether what lies there can be read from home now.</summary>
    public bool Speaks => radio || OnLine || People.Camped().Count > 0;

    void Learn() => (knownAt, knownStore, knownLately, knownMade, knownCharred, knownOpen) = (Find.TickManager.TicksGame, store, lately, made, charred, open);

    /// <summary>What the colony knows of the store and the digging, and since when; null for now.</summary>
    public PitKnown Known => Speaks ? new PitKnown(store, lately, made, charred, null) : new PitKnown(knownStore, knownLately, knownMade, knownCharred, knownAt);

    // ---- Goods and silver ----

    /// <summary>Hands a caravan so many kilograms of what lies there, in whole pieces. Returns how many pieces.</summary>
    internal int Load(Caravan caravan, ThingDef good, int pieces)
    {
        string which = good == Kind.good ? "raw" : good == Press?.makes ? "made" : "char";
        pieces = Math.Min(pieces, Pieces(Lies(good), good));
        if (pieces <= 0) return 0;
        double before = Lies(good);
        for (int more = pieces; more > 0;)
        {
            Thing pile = ThingMaker.MakeThing(good);
            pile.stackCount = Math.Min(more, Math.Max(1, good.stackLimit));
            more -= pile.stackCount;
            CaravanInventoryUtility.GiveThing(caravan, pile);
        }
        double left = Math.Max(0.0, before - pieces * (double)good.BaseMass);
        SetLies(good, left);
        Learn();
        Messages.Message("PhobosPit_Loaded".Translate(caravan.LabelCap.Named("CARAVAN"), pieces.Named("COUNT"), good.label.Named("WHAT")).Resolve(), caravan, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("industry.pit-loaded", null, which))
            Seen.Note("industry.pit-loaded", null, Label + ": " + pieces + " " + good.label, which, new[] { new KeyValuePair<string, double>("pieces", pieces), new KeyValuePair<string, double>("gone", before - left) });
        return pieces;
    }

    /// <summary>What of a good lies there to be fetched, in kilograms.</summary>
    internal double Lies(ThingDef good) => good == Kind.good ? store : good == Press?.makes ? made : good == Gas?.makes ? charred : 0.0;

    void SetLies(ThingDef good, double kilograms)
    {
        if (good == Kind.good) store = kilograms;
        else if (good == Press?.makes) made = kilograms;
        else if (good == Gas?.makes) charred = kilograms;
    }

    /// <summary>
    /// What a belt may carry off, the best first (0.17.0; HM384): never what the station may burn until tomorrow, nor what the gas works takes in a day, and raw coal only when it is asked for by name while
    /// the briquette works wants it.
    /// </summary>
    internal IEnumerable<(ThingDef Good, double Kilograms)> ForBelt(ThingDef? asked)
    {
        if (!Build.Finished) yield break;
        if (HasGas && (asked == null || asked == Gas!.makes)) yield return (Gas!.makes, charred);
        if (HasPress && (asked == null || asked == Press!.makes)) yield return (Press!.makes, Math.Max(0.0, made - GasKeeps));
        if (asked == Kind.good || asked == null && !Pressing) yield return (Kind.good, Math.Max(0.0, store - StationKeeps));
    }

    /// <summary>A belt has taken so many pieces.</summary>
    internal void TakenByBelt(ThingDef good, int pieces) => SetLies(good, Math.Max(0.0, Lies(good) - pieces * (double)good.BaseMass));

    internal static int Pieces(double kilograms, ThingDef good) => (int)Math.Floor(kilograms / good.BaseMass + 1e-6);

    internal string? RadioRefusal(Caravan caravan) => Kind.radioCost.All(cost => Stacks.Count(SiteBuild.Carried(caravan, cost.thingDef)) >= cost.count) ? null
        : "PhobosPit_RadioShort".Translate(PitWords.Goods(Kind.radioCost).Named("COST")).Resolve();

    internal void SetUpRadio(Caravan caravan)
    {
        if (radio || RadioRefusal(caravan) != null) return;
        foreach (ThingDefCountClass cost in Kind.radioCost) Stacks.Spend(SiteBuild.Carried(caravan, cost.thingDef), cost.count);
        radio = true;
        Messages.Message("PhobosPit_RadioUp".Translate(Label.Named("PIT")).Resolve(), this, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("industry.pit-radio")) Seen.Note("industry.pit-radio", null, Label);
    }

    // ---- Its end ----

    /// <summary>However it goes, those who live there stand on the tile as a caravan, and what was dug stays dug.</summary>
    public override void Destroy()
    {
        People.SendAllOut();
        GameComponent_PhobosPits.Current?.GivenUp(def, Tile, dug);
        base.Destroy();
    }

    // For trying it.
    internal void DevMade()
    {
        made = Press?.holds ?? 0.0;
        charred = HasGas ? Gas!.holds / 2.0 : charred;
    }

    internal void DevSeam(double kilograms) => held = dug + Math.Max(0.0, kilograms);
    internal void DevStore(double kilograms)
    {
        store = Math.Clamp(kilograms, 0.0, Holds);
        PromisePower();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        // Before the stages, which it decides.
        Scribe_Values.Look(ref river, "PhobosPit_River");
        Build.ExposeData();
        Scribe_Values.Look(ref held, "PhobosPit_Held");
        Scribe_Values.Look(ref presses, "PhobosPit_Presses");
        Scribe_Values.Look(ref dug, "PhobosPit_Dug");
        Scribe_Values.Look(ref store, "PhobosPit_Store");
        Scribe_Values.Look(ref today, "PhobosPit_Today");
        Scribe_Values.Look(ref lately, "PhobosPit_Lately");
        Scribe_Values.Look(ref daysDug, "PhobosPit_DaysDug");
        Scribe_Values.Look(ref warned, "PhobosPit_Warned");
        Scribe_Values.Look(ref toldFull, "PhobosPit_ToldFull");
        Scribe_Values.Look(ref toldEnd, "PhobosPit_ToldEnd");
        Scribe_Values.Look(ref radio, "PhobosPit_Radio");
        Scribe_Values.Look(ref knownAt, "PhobosPit_KnownAt", -1);
        Scribe_Values.Look(ref knownStore, "PhobosPit_KnownStore");
        Scribe_Values.Look(ref knownLately, "PhobosPit_KnownLately");
        People.ExposeData("PhobosPit");
        ExposeWorks();
        ExposeDredger();
        ExposeFire();
    }
}
