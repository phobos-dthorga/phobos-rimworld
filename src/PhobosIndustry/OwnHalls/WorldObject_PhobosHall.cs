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
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.OwnHalls;

/// <summary>Who works in a hall now: those who live there, the people next door, and the hired, as far as there are places.</summary>
public sealed record HallHands(IReadOnlyList<Pawn> Own, IReadOnlyList<Pawn> Next, int Hired)
{
    public int All => Own.Count + Next.Count + Hired;
}

/// <summary>What is known of a hall: its store, what it makes a day, and why it stands still. <paramref name="Since"/> is when that was last heard, or null for now.</summary>
public readonly record struct HallKnown(HallStore Store, double Lately, HallStop Stop, int? Since);

/// <summary>
/// A hall of the colony's own on empty land (D'thorga Industry 0.27.0; docs/development/world/world-industry.md, IN55 to IN74): founded by a caravan, built in stages from what caravans bring, and worked by
/// people of the colony's who live in it, those of an outpost next door and hired hands. It has no map: it is a ledger.
/// <para><b>What goes out is worth what went in and the work put into it</b> (<see cref="OwnHallRule"/>), so no good makes a fortune and no silver comes from nothing. No chance anywhere.</para>
/// <para><b>Not among the towns' 40 places</b> (IN58), and never closed for one.</para>
/// <para><b>Cost</b>: once a game hour a look at who is on its tile; once a day one sum, each hall at its own hour (IN59). Nothing between, and nothing at all without a hall.</para>
/// <para><b>Every key here is in saves: never rename one.</b></para>
/// </summary>
public partial class WorldObject_PhobosHall : WorldObject, IPeopledPlace
{
    static readonly PhobosHallExtension None = new();

    /// <summary>How many quadrums of figures it keeps.</summary>
    const int QuadrumsKept = 6;

    SiteBuild? build;
    SettledPeople? people;
    // A kind by its name, so that a hall whose kind is gone is still a hall, shut, with its people and goods to fetch.
    string kind = "";
    RecipeDef? recipe;
    bool off, shut;
    int keep;
    double begun;
    HallStore store = new();
    bool radio;
    List<HallQuadrum> quadrums = new();
    double lately, busy;
    int daysRun;
    HallStop told;

    // What was last known of it from afar, for as long as nobody can say.
    int knownAt = -1;
    HallStore knownStore = new();
    double knownLately;
    HallStop knownStop;

    public PhobosHallExtension Hall => def.GetModExtension<PhobosHallExtension>() ?? None;
    public OwnHallFigures F => Hall.figures;
    public SiteBuild Build => build ??= new SiteBuild(Stages, "PhobosHall");
    HallStage? Standing => Build.Standing as HallStage;
    public PhobosHallKindDef? HallKind => DefDatabase<PhobosHallKindDef>.GetNamedSilentFail(kind);

    /// <summary>It goes by the name of its kind: "foundry".</summary>
    public override string Label => Design is { } works ? works.Plans.Name : InTown ? "PhobosHall_InTown".Translate((HallKind?.label ?? base.Label).Named("HALL"), TownName.Named("TOWN")).Resolve() : HallKind?.label ?? base.Label;

    public int Places => Standing?.places ?? 0;
    public double Holds => Standing?.holds ?? 0.0;
    public HallStore Store => store;
    public RecipeDef? Recipe => recipe;
    public HallWork? Work => IsWorks ? WorksRuns : recipe == null ? null : HallGoods.Work(recipe);
    /// <summary>How many of its goods it makes before it stops; 0 for no end but its room.</summary>
    public int Keep => keep;
    public bool Off => off;
    /// <summary>Shut by a quarrel with whoever holds the land.</summary>
    public bool Shut => shut;
    /// <summary>What a day has made on average over the last fifteen, in pieces.</summary>
    public double Lately => lately;
    public IReadOnlyList<HallQuadrum> Quadrums => quadrums;

    static double Pays => IndustryMod.Settings.hallsPayPercent / 100.0;

    public static WorldObject_PhobosHall Found(WorldObjectDef def, PlanetTile tile, PhobosHallKindDef kind)
    {
        var hall = (WorldObject_PhobosHall)WorldObjectMaker.MakeWorldObject(def);
        hall.Tile = tile;
        hall.SetFaction(Faction.OfPlayer);
        hall.kind = kind.defName;
        hall.Build.Founded();
        Find.WorldObjects.Add(hall);
        hall.Learn();
        return hall;
    }

    /// <summary>Every hall of the colony's, in the order they were founded.</summary>
    public static IEnumerable<WorldObject_PhobosHall> All => Find.WorldObjects.AllWorldObjects.OfType<WorldObject_PhobosHall>().OrderBy(static hall => hall.ID);

    // ---- People ----

    public SettledPeople People => people ??= new SettledPeople(this);
    WorldObject IPeopledPlace.Spot => this;
    /// <summary>In a town only the town's own people are hired, and as many as its size gives (IN68).</summary>
    public PeopleTerms Terms => InTown ? Hall.Terms with { HireTiles = 0.5f, HandsEachTown = TownHands, MostHired = TownHands } : Design is { } works ? Hall.Terms with { MostHired = works.Places } : Hall.Terms;
    string? IPeopledPlace.NoUse(Pawn pawn) => Work is { } work && !Fit(pawn, work) ? "PhobosHall_StayNoSkill".Translate(work.Skill.label.Named("SKILL")).Resolve() : null;

    string IPeopledPlace.WouldDo(Pawn pawn)
    {
        if (Work is not { } work) return pawn.LabelShortCap;
        if (work.Design != null) return "PhobosGreatWorks_StayOne".Translate(pawn.LabelShortCap.Named("PERSON"), work.Skill.label.Named("SKILL"), Level(pawn, work).Named("LEVEL"), (OwnHallRule.Worth(Level(pawn, work), F) / F.worthMiddling).ToString("0.#").Named("HANDS"), work.Design.Hands.Named("WANTED")).Resolve();
        return "PhobosHall_StayOne".Translate(pawn.LabelShortCap.Named("PERSON"), work.Skill.label.Named("SKILL"), Level(pawn, work).Named("LEVEL"), OwnHallRule.Worth(Level(pawn, work), F, Pays).ToString("0").Named("SILVER")).Resolve();
    }

    string? IPeopledPlace.HiredWouldDo(int hands) => Design is { } works ? "PhobosGreatWorks_HiredDo".Translate((hands * F.hiredWorth / F.worthMiddling).ToString("0.#").Named("HANDS"), works.Hands.Named("WANTED")).Resolve() : "PhobosHall_HiredAdd".Translate((hands * F.hiredWorth * Pays).ToString("0").Named("SILVER")).Resolve();

    PeopleWords IPeopledPlace.Words => new(
        InTown ? "PhobosHall_HireTownDesc".Translate(TownName.Named("TOWN"), F.payPerDay.ToString("0").Named("PAY"), TownHands.Named("EACH")).Resolve() : "PhobosHall_HireDesc".Translate(F.payPerDay.ToString("0").Named("PAY"), Hall.hireTiles.ToString("0").Named("TILES"), Hall.handsEachTown.Named("EACH")).Resolve(),
        "PhobosHall_StayDesc".Translate(Label.Named("HALL")).Resolve(), "PhobosHall_OutDesc".Translate().Resolve(), "PhobosHall_StarvedLabel".Translate().Resolve(), (IsWorks ? "PhobosGreatWorks_LastLabel" : "PhobosHall_LastLabel").Translate().Resolve());

    static bool Fit(Pawn pawn, HallWork work) => CaravanHands.CanWork(pawn) && pawn.skills?.GetSkill(work.Skill) is { TotallyDisabled: false };

    static int Level(Pawn pawn, HallWork work) => pawn.skills?.GetSkill(work.Skill)?.Level ?? 0;

    /// <summary>Whether what the stage being built takes is all there, so that the colony's own are building and not working in it.</summary>
    bool BuildingNow => !Build.Finished && !Build.Wanting(nextStageOnly: true).Any() && People.Builders().Any();

    /// <summary>Who works there now, the most skilled first: the colony's own take the places before the hired do (IN34a).</summary>
    HallHands Hands(HallWork work, int places)
    {
        if (arrears) return new HallHands(Array.Empty<Pawn>(), Array.Empty<Pawn>(), 0);
        bool building = !InTown && BuildingNow;
        List<Pawn> own = building || People.Hungry ? new List<Pawn>() : People.Lodgers.Where(pawn => Fit(pawn, work)).OrderByDescending(pawn => Level(pawn, work)).Take(places).ToList();
        List<Pawn> next = building ? new List<Pawn>() : People.Neighbours().Where(pawn => Fit(pawn, work)).OrderByDescending(pawn => Level(pawn, work)).Take(places - own.Count).ToList();
        return new HallHands(own, next, Math.Clamp(People.Hired, 0, places - own.Count - next.Count));
    }

    /// <summary>What those hands add in a day, in silver; in a works, how much of its full day they do (0.31.0), which no setting changes.</summary>
    double DayWorth(HallHands hands, HallWork work) => work.Design is { } works ? ScaleUpRule.Crew(Worth(hands, work, 1.0) / F.worthMiddling, works.Hands) : Worth(hands, work, Pays);

    double Worth(HallHands hands, HallWork work, double pays) => OwnHallRule.DayWorth(hands.Own.Select(pawn => (double)Level(pawn, work)), hands.Next.Select(pawn => (double)Level(pawn, work)), hands.Hired, F, pays);

    bool Skilled(HallHands hands, HallWork work) => hands.Own.Any(work.Masters) || hands.Next.Any(work.Masters) || hands.Hired > 0 && work.HiredMaster(F);

    // ---- Power ----

    /// <summary>What it asks of the lines, in watts: what a bench for its goods draws, for each who would work there.</summary>
    public float WantsFromLines => off || shut || refitLeft > 0 || Places == 0 || PoweredByTown || Work is not { } work || work.Design == null && work.WattsEach <= 0f ? 0f : Draws(Hands(work, Places), work);

    /// <summary>What those hands draw at work: each what a bench does, or a works by how much of its day they do.</summary>
    float Draws(HallHands hands, HallWork work) => work.Design is { } works ? works.Watts * (float)DayWorth(hands, work) : hands.All * work.WattsEach;

    /// <summary>The part of the power it needs that reaches it, 0 to 1.</summary>
    double Powered(HallHands hands, HallWork work)
    {
        float wants = Draws(hands, work);
        return wants <= 0f || PoweredByTown ? 1.0 : Math.Clamp((WorldComponent_PhobosPowerLines.Current?.At(Tile)?.Gets ?? 0f) / wants, 0f, 1f);
    }

    // ---- How it stands ----

    /// <summary>Whether whoever holds the land is at war with the colony, and the player lets that shut a hall (IN39, IN72).</summary>
    bool AtWar => IndustryMod.Settings.warShutsHalls && Landlord is { IsPlayer: false } holder && holder.HostileTo(Faction.OfPlayer);

    /// <summary>How many more batches it should make, by what it should keep.</summary>
    int Wanted(HallWork work) => sells ? HallTradeRule.Until(keep, work == Work ? TownsWant : 0, store.CountAll(work.Makes), work.Count) : HallStoreRule.Until(keep, store.CountAll(work.Makes), work.Count);

    int Room(HallWork work, HallBatch batch) => HallStoreRule.Room(Holds - store.Kilograms, batch.Kilograms, work.KilogramsOut(batch));

    /// <summary>Why it stands still now, or none while it works.</summary>
    public HallStop Stop
    {
        get
        {
            HallWork? work = Work;
            HallHands hands = work == null ? new HallHands(Array.Empty<Pawn>(), Array.Empty<Pawn>(), 0) : Hands(work, Places);
            HallBatch? batch = work == null ? null : HallStoreRule.Pick(work.Ingredients, store.Count);
            return OwnHallRule.Stop(new HallState(War: shut || AtWar, Known: IsWorks ? work != null : HallKind != null, Off: off, Built: Places > 0, Chosen: work != null, Hungry: People.Hungry, Unpaid: People.Unpaid || arrears, Anybody: hands.All > 0,
                Skilled: work != null && Skilled(hands, work), Powered: work != null && Powered(hands, work) > 0.0, Wanted: work == null ? 0 : Wanted(work), Fed: batch?.Fed ?? 0, Room: batch == null ? 0 : Room(work!, batch),
                Refitting: refitLeft > 0, Mended: Mended));
        }
    }

    /// <summary>What a day would make with those who are there now, in pieces, with all the goods it needs; of its own good or of another it could make.</summary>
    public double PerDay(HallWork work)
    {
        HallHands hands = Hands(work, Places);
        if (hands.All == 0 || !Skilled(hands, work) || (HallStoreRule.Pick(work.Ingredients, store.Count) ?? HallStoreRule.Cheapest(work.Ingredients)) is not { } batch) return 0.0;
        // Another good's power is asked of the lines only once it is chosen, so nothing is said of it here.
        double powered = work == Work ? Powered(hands, work) : 1.0;
        return DayWorth(hands, work) * powered / work.WorkOn(batch) * work.Count;
    }

    // ---- The hour and the day ----

    protected override void Tick()
    {
        base.Tick();
        if (Destroyed) return;
        int turn = Find.TickManager.TicksGame + ID;
        if (turn % GenTicks.TickRareInterval == 0) People.LastOnesOut();
        if (turn % GenDate.TicksPerHour != 0) return;
        if (TownLost()) return;
        if (!Build.Finished && (InTown ? TownBuilds(1f / GenDate.HoursPerDay) : Build.Work(People.Builders(), 1f / GenDate.HoursPerDay, Tile))) FinishStage(built: true);
        if (People.Camped().Count > 0) Learn();
        if (turn % GenDate.TicksPerDay == 0) Day();
    }

    HallQuadrum ThisQuadrum
    {
        get
        {
            int now = Find.TickManager.TicksAbs / GenDate.TicksPerQuadrum;
            if (quadrums.Count == 0 || quadrums[^1].quadrum != now) quadrums.Add(new HallQuadrum { quadrum = now });
            while (quadrums.Count > QuadrumsKept) quadrums.RemoveAt(0);
            return quadrums[^1];
        }
    }

    /// <summary>One day's sum (IN59), in this order, so that nobody works unfed: food, a quarrel over the land, the work, and the pay. The dev button calls it too.</summary>
    internal void Day()
    {
        // A bench learnt of since yesterday may make the same with no power.
        HallGoods.Forget();
        People.Eat();
        Quarrel();
        bool turned = quadrums.Count > 0 && quadrums[^1].quadrum != Find.TickManager.TicksAbs / GenDate.TicksPerQuadrum;
        TownsShare(turned);
        RefitDay();
        BuyGoods();
        Mend();
        HallStop stop = Stop;
        bool worked = stop is HallStop.None && MakeGoods();
        if (daysRun > 0 || worked) busy = PitRule.Lately(busy, !worked ? 0.0 : IsWorks ? FullDay : Hands(Work!, Places).All / (double)Math.Max(1, Hall.MostPlaces), daysRun);
        if (worked) Wears();
        if (!worked && daysRun > 0) lately = PitRule.Lately(lately, 0.0, daysRun);
        if (worked || daysRun > 0) daysRun++;
        // Nobody is kept waiting at a hall where there is nothing to do and nothing to come.
        if (shut || off || Places == 0 || Work == null) People.SendHiredHome();
        else
        {
            int before = People.Purse;
            People.PayDay(worked);
            if (before > People.Purse) ThisQuadrum.paid += before - People.Purse;
        }
        SellGoods();
        Tip();
        TownsShare(turned: false);
        SilverHome(turned);
        Tell();
        if (Speaks) Learn();
    }

    /// <summary>Goods are made from what lies there, as far as the day's work, the goods and the room go. True when there was work to do.</summary>
    bool MakeGoods()
    {
        HallWork work = Work!;
        HallHands hands = Hands(work, Places);
        double spare = begun + DayWorth(hands, work) * Powered(hands, work), each = 0.0, made = 0.0, used = 0.0, weighed = store.Kilograms;
        int pieces = 0, have = store.CountAll(work.Makes);
        bool worked = false;
        while (HallStoreRule.Pick(work.Ingredients, store.Count) is { } batch)
        {
            int most = Math.Min(batch.Fed, Math.Min(Wanted(work), Room(work, batch)));
            if (most <= 0) break;
            worked = true;
            each = work.WorkOn(batch);
            int batches = OwnHallRule.Make(0.0, spare, each, batch.Fed, most).Batches;
            if (batches > 0)
            {
                foreach (HallNeed take in batch.Takes) store.Take(DefDatabase<ThingDef>.GetNamed(take.Good), null, take.Each * batches);
                foreach (ThingDefCountClass product in work.Products) store.Put(product.thingDef, work.StuffOf(product.thingDef, batch), product.count * batches);
                weighed += (work.KilogramsOut(batch) - batch.Kilograms) * batches;
                spare -= each * batches;
                made += work.WorthOut(batch) * batches;
                used += batch.Worth * batches;
                pieces += work.Count * batches;
            }
            if (batches < most) break;
        }
        // Work on the next batch is kept, up to a whole one.
        if (worked) begun = Math.Min(spare, each);
        HallQuadrum now = ThisQuadrum;
        if (worked) now.days++;
        (now.made, now.used, now.pieces) = (now.made + made, now.used + used, now.pieces + pieces);
        lately = PitRule.Lately(lately, pieces, daysRun);
        if (pieces == 0) return worked;
        bool held = store.CountAll(work.Makes) - have == pieces && Math.Abs(store.Kilograms - weighed) < 0.05 + weighed * 1e-6;
        if (work.Design != null)
        {
            if (Seen.WantsResult("industry.works-day", held))
                Seen.Result("industry.works-day", held, null, Label + ": " + pieces + " " + work.Makes.label, null, new[]
                    { new KeyValuePair<string, double>("pieces", pieces), new KeyValuePair<string, double>("size", size), new KeyValuePair<string, double>("people", hands.All), new KeyValuePair<string, double>("crew", DayWorth(hands, work)) });
            return worked;
        }
        if (Seen.WantsResult("industry.hall-day", held))
            Seen.Result("industry.hall-day", held, null, Label + ": " + pieces + " " + work.Makes.label, null, new[]
            {
                new KeyValuePair<string, double>("pieces", pieces), new KeyValuePair<string, double>("people", hands.All), new KeyValuePair<string, double>("added", made - used), new KeyValuePair<string, double>("worth", DayWorth(hands, work)),
            });
        return worked;
    }

    /// <summary>A quarrel with whoever holds the land shuts it, and nobody is taken (IN72): the hired go home, the colony's own set out, and the goods stay. Peace opens it again.</summary>
    void Quarrel()
    {
        bool war = AtWar;
        if (war == shut) return;
        shut = war;
        string holder = Landlord?.Name ?? "";
        if (!war)
        {
            Find.LetterStack.ReceiveLetter("PhobosHall_OpenedLabel".Translate(), "PhobosHall_Opened".Translate(Label.Named("HALL")), LetterDefOf.PositiveEvent, Look);
            if (Seen.Wants("industry.hall-war", null, "opened")) Seen.Note("industry.hall-war", null, Label, "opened", new[] { new KeyValuePair<string, double>("shut", Stop == HallStop.War ? 1 : 0) });
            return;
        }
        int living = People.Lodgers.Count;
        People.SendHiredHome();
        Caravan? party = People.SendAllOut();
        Find.LetterStack.ReceiveLetter("PhobosHall_ShutLabel".Translate(), "PhobosHall_Shut".Translate(Label.Named("HALL"), holder.Named("FACTION")) + (party == null ? "" : "\n\n" + "PhobosHall_ShutPeople".Translate().Resolve()),
            LetterDefOf.NegativeEvent, party == null ? Look : party);
        bool held = People.Lodgers.Count == 0 && People.Hired == 0 && (living == 0 || party?.PawnsListForReading.Count == living);
        if (Seen.WantsResult("industry.hall-war", held, null, "shut")) Seen.Result("industry.hall-war", held, null, Label + ", " + holder, "shut", new[] { new KeyValuePair<string, double>("people", living) });
    }

    /// <summary>Says once why it has stopped, where word of it comes home.</summary>
    void Tell()
    {
        HallStop now = Stop;
        if (now == told || now == HallStop.Building) return;
        told = now;
        // What the player has just done, or reads in a letter of its own, is not said again.
        if (!Speaks || now is HallStop.None or HallStop.Off or HallStop.War or HallStop.NoGood) return;
        Messages.Message("PhobosHall_Stopped".Translate(Label.Named("HALL"), HallWords.Why(this, now).Named("WHY")).Resolve(), Look, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Work is { } work && Seen.Wants("industry.hall-stopped", null, now.ToString()))
            Seen.Note("industry.hall-stopped", null, Label, now.ToString(), new[]
            {
                new KeyValuePair<string, double>("fed", HallStoreRule.Pick(work.Ingredients, store.Count)?.Fed ?? 0), new KeyValuePair<string, double>("wanted", Wanted(work)),
            });
    }

    internal void FinishStage(bool quietly = false, bool built = false)
    {
        if (Build.Stage is not { } stage) return;
        int before = Places;
        Build.Finish();
        if (InTown) TownBuilt(before);
        Find.World.renderer.Notify_StaticWorldObjectPosChanged();
        Learn();
        if (quietly) return;
        string can = Places == 0 ? (IsWorks ? "PhobosGreatWorks_CannotWorkYet" : "PhobosHall_CannotWorkYet").Translate().Resolve() : "PhobosHall_CanWork".Translate(Places.Named("PLACES"), HallWords.Weight(Holds).Named("HOLDS")).Resolve() + (Work == null ? " " + "PhobosHall_ChooseNow".Translate().Resolve() : "");
        Find.LetterStack.ReceiveLetter((!Build.Finished ? "PhobosHall_StageDoneLabel" : IsWorks ? "PhobosGreatWorks_DoneLabel" : "PhobosHall_DoneLabel").Translate(), Build.Stage is { } next
            ? "PhobosHall_StageDone".Translate(Label.Named("HALL"), stage.label.Named("STAGE"), next.label.Named("NEXT"), next.CostText.Named("COST"), can.Named("CAN"))
            : "PhobosHall_Done".Translate(Label.Named("HALL"), stage.label.Named("STAGE"), can.Named("CAN")), LetterDefOf.PositiveEvent, Look);
        if (built && Seen.Wants("industry.hall-stage", null, Build.Finished ? "finished" : "stage"))
            Seen.Note("industry.hall-stage", null, Label + ", " + stage.label, Build.Finished ? "finished" : "stage", new[] { new KeyValuePair<string, double>("done", Build.Done), new KeyValuePair<string, double>("places", Places) });
    }

    // ---- What is known of it from afar (IN74) ----

    bool OnLine => WorldComponent_PhobosPowerLines.Current is { } lines && lines.TouchingAll(Tile).Any(static span => span.built);

    public bool HasRadio => radio;
    /// <summary>In a town, word comes home where one of the colony's homes reaches that people by radio (the region's reach, kept for about an hour).</summary>
    bool TownSpeaks => InTown && Landlord is { } people && Find.Maps.Any(map => map.IsPlayerHome && RadioDiplomacy.InReach(map).Any(link => link.Settlement.Faction == people));
    /// <summary>Whether what lies there can be read from home now.</summary>
    public bool Speaks => radio || OnLine || TownSpeaks || People.Camped().Count > 0;

    void Learn() => (knownAt, knownStore, knownLately, knownStop) = (Find.TickManager.TicksGame, store.Copy(), lately, Stop);

    public HallKnown Known => Speaks ? new HallKnown(store, lately, Stop, null) : new HallKnown(knownStore, knownLately, knownStop, knownAt);

    // ---- Orders ----

    /// <summary>It makes this from now on. Work begun on the last good is lost; what lies there stays.</summary>
    public void Choose(RecipeDef? what)
    {
        if (what == recipe) return;
        (recipe, begun, lately, keep) = (what, 0.0, 0.0, 0);
        daysRun = 0;
        if (Speaks) Learn();
    }

    public void KeepUpTo(int count)
    {
        keep = Math.Max(0, count);
        if (Speaks) Learn();
    }

    public void Close(bool close)
    {
        off = close;
        if (off) People.SendHiredHome();
        if (Speaks) Learn();
    }

    // ---- Goods, a radio and its end ----

    /// <summary>How many more of a good there is room for, as goods to work with.</summary>
    internal int RoomFor(ThingDef good)
    {
        // Parts to mend a works with: two quadrums' of them, and no more.
        if (IsPart(good)) return Math.Max(0, Design!.Components * 2 - store.Count(good));
        double inputs = store.Piles.Where(pile => pile.stuff == null && Work?.Uses(pile.good) == true).Sum(static pile => pile.Kilograms);
        double room = HallStoreRule.RoomForInputs(Holds, inputs, store.Kilograms);
        return good.BaseMass <= 0f ? int.MaxValue : (int)Math.Min(int.MaxValue, Math.Floor(room / good.BaseMass + 1e-6));
    }

    /// <summary>What a caravan carries that the hall could work with: plain goods, nothing that is gone off or worn by somebody.</summary>
    internal static IEnumerable<Thing> Brought(Caravan caravan, HallWork work) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(thing => work.Uses(thing.def) && thing.Stuff == null && thing is not (Corpse or MinifiedThing));

    /// <summary>A caravan leaves so many of a good to be worked with.</summary>
    internal int Bring(Caravan caravan, ThingDef good, int count)
    {
        if (Work is not { } work) return 0;
        int before = store.Count(good), left = Stacks.Spend(Brought(caravan, work).Where(thing => thing.def == good), Math.Min(count, RoomFor(good)));
        store.Put(good, null, left);
        Learn();
        if (left > 0) Messages.Message("PhobosHall_Brought".Translate(caravan.LabelCap.Named("CARAVAN"), left.Named("COUNT"), good.label.Named("WHAT"), Label.Named("HALL")).Resolve(), Look, MessageTypeDefOf.TaskCompletion, historical: false);
        bool held = store.Count(good) - before == left;
        if (left > 0 && Seen.WantsResult("industry.hall-goods", held, null, "brought")) Seen.Result("industry.hall-goods", held, null, Label + ": " + left + " " + good.label, "brought", new[] { new KeyValuePair<string, double>("pieces", left) });
        return left;
    }

    internal int Load(Caravan caravan, HallPile pile, int count)
    {
        (ThingDef good, string name) = (pile.good, pile.Name);
        int before = store.CountAll(good), loaded = store.Load(caravan, pile, count);
        Learn();
        if (loaded > 0) Messages.Message("PhobosHall_Loaded".Translate(caravan.LabelCap.Named("CARAVAN"), loaded.Named("COUNT"), name.Named("WHAT")).Resolve(), caravan, MessageTypeDefOf.TaskCompletion, historical: false);
        bool held = before - store.CountAll(good) == loaded;
        if (loaded > 0 && Seen.WantsResult("industry.hall-goods", held, null, "loaded")) Seen.Result("industry.hall-goods", held, null, Label + ": " + loaded + " " + name, "loaded", new[] { new KeyValuePair<string, double>("pieces", loaded) });
        return loaded;
    }

    internal string? RadioRefusal(Caravan caravan) => Hall.radioCost.All(cost => Stacks.Count(SiteBuild.Carried(caravan, cost.thingDef)) >= cost.count) ? null
        : "PhobosPit_RadioShort".Translate(HallWords.Goods(Hall.radioCost).Named("COST")).Resolve();

    internal void SetUpRadio(Caravan caravan)
    {
        if (radio || RadioRefusal(caravan) != null) return;
        foreach (ThingDefCountClass cost in Hall.radioCost) Stacks.Spend(SiteBuild.Carried(caravan, cost.thingDef), cost.count);
        radio = true;
        Learn();
        Messages.Message("PhobosHall_RadioUp".Translate(Label.Named("HALL")).Resolve(), Look, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("industry.hall-radio")) Seen.Note("industry.hall-radio", null, Label, null, new[] { new KeyValuePair<string, double>("heard", Speaks ? 1 : 0) });
    }

    /// <summary>What comes back when it is taken down (IN71): half of every stage begun, and all that was brought for the next.</summary>
    internal List<ThingDefCountClass> GivesBack()
    {
        var back = new Dictionary<ThingDef, int>();
        List<ThingDefCountClass> wanting = Build.Wanting(nextStageOnly: false).ToList();
        int begunStages = Build.Done + (Build.Finished || Build.Wanting(nextStageOnly: true).Any() ? 0 : 1);
        foreach (ThingDefCountClass cost in Stages.Take(begunStages).SelectMany(static stage => stage.cost).GroupBy(static cost => cost.thingDef)
                     .Select(static same => new ThingDefCountClass(same.Key, same.Sum(static cost => cost.count))))
            back[cost.thingDef] = (int)(cost.count * Hall.givesBack);
        foreach (IGrouping<ThingDef, ThingDefCountClass> open in Stages.Skip(begunStages).SelectMany(static stage => stage.cost).GroupBy(static cost => cost.thingDef))
            back[open.Key] = back.GetValueOrDefault(open.Key) + open.Sum(static cost => cost.count) - (wanting.FirstOrDefault(want => want.thingDef == open.Key)?.count ?? 0);
        return back.Where(static one => one.Value > 0).Select(static one => new ThingDefCountClass(one.Key, one.Value)).ToList();
    }

    /// <summary>It is taken down by whoever of the colony's is there, and everything and everybody in it goes with them. With nobody there, everything in it is lost.</summary>
    internal void TakeDown()
    {
        ClearOut(GivesBack());
        Destroy();
    }

    /// <summary>Whether anybody of the colony's is there, to take with them what is in it.</summary>
    internal bool SomebodyThere => People.Lodgers.Count > 0 || People.Camped().Any(static caravan => CaravanHands.All(caravan).Any());

    /// <summary>Everybody and everything in it, and these goods too, go with whoever of the colony's is there. Null with nobody there.</summary>
    Caravan? ClearOut(List<ThingDefCountClass> back)
    {
        Caravan? party = People.Camped().FirstOrDefault(static caravan => CaravanHands.All(caravan).Any());
        party = People.SendAllOut() is { } own && party == null ? own : party;
        if (party != null)
        {
            int silver = People.Purse, piles = store.Piles.Sum(static pile => pile.count);
            foreach (ThingDefCountClass good in back) store.Put(good.thingDef, null, good.count);
            foreach (HallPile pile in store.Piles.ToList()) store.Load(party, pile, pile.count);
            int had = Stacks.Count(SiteBuild.Carried(party, ThingDefOf.Silver));
            People.TakeSilver(party);
            People.TakeFood(party, People.Larder);
            bool held = store.Piles.Count == 0 && People.Purse == 0 && Stacks.Count(SiteBuild.Carried(party, ThingDefOf.Silver)) - had == silver;
            if (back.Count > 0) Messages.Message("PhobosHall_TakenDown".Translate(Label.Named("HALL"), party.LabelCap.Named("CARAVAN")).Resolve(), party, MessageTypeDefOf.TaskCompletion, historical: false);
            if (Seen.WantsResult("industry.hall-down", held)) Seen.Result("industry.hall-down", held, null, Label, null, new[] { new KeyValuePair<string, double>("goods", piles), new KeyValuePair<string, double>("silver", silver), new KeyValuePair<string, double>("back", back.Sum(static good => good.count)) });
        }
        return party;
    }

    /// <summary>However it goes, those who live there stand on the tile as a caravan.</summary>
    public override void Destroy()
    {
        People.SendAllOut();
        base.Destroy();
    }

    // For trying it.
    internal void DevGoods(int batches)
    {
        if (Work is not { } work || HallStoreRule.Cheapest(work.Ingredients) is not { } batch) return;
        foreach (HallNeed take in batch.Takes) store.Put(DefDatabase<ThingDef>.GetNamed(take.Good), null, take.Each * batches);
        if (Design is { Components: > 0 } works) store.Put(ThingDefOf.ComponentIndustrial, null, works.Components);
        Learn();
    }

    /// <summary>How much of its kind's full smoke it gives: by how many of the most who could work there did, of late.</summary>
    public double WorksSmoke => shut || off ? 0.0 : busy;

    /// <summary>What it smokes in a quadrum, as the part of a tile's pollution, and how much of that is metals: as a town's large hall of its kind, or as a works by what it burns (0.31.0).</summary>
    public (double Smoke, double Metals) Smokes => Design is { } works ? (works.Smoke * WorksSmoke, 0.0)
        : HallKind is { } own && PhobosHallKindDef.Of(own.defName) is { } figures ? (figures.SmokeAt(Framework.Rules.HallSize.Large) * WorksSmoke, figures.MetalsShare) : (0.0, 0.0);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref kind, "PhobosHall_Kind", "");
        ExposeWorks();
        Build.ExposeData();
        Scribe_Defs.Look(ref recipe, "PhobosHall_Recipe");
        Scribe_Values.Look(ref off, "PhobosHall_Off");
        Scribe_Values.Look(ref shut, "PhobosHall_Shut");
        Scribe_Values.Look(ref keep, "PhobosHall_Keep");
        Scribe_Values.Look(ref begun, "PhobosHall_Begun");
        store.ExposeData("PhobosHall_Store");
        Scribe_Values.Look(ref radio, "PhobosHall_Radio");
        Scribe_Collections.Look(ref quadrums, "PhobosHall_Quadrums", LookMode.Deep);
        Scribe_Values.Look(ref lately, "PhobosHall_Lately");
        Scribe_Values.Look(ref busy, "PhobosHall_Busy");
        Scribe_Values.Look(ref daysRun, "PhobosHall_DaysRun");
        Scribe_Values.Look(ref told, "PhobosHall_Told");
        Scribe_Values.Look(ref knownAt, "PhobosHall_KnownAt", -1);
        knownStore.ExposeData("PhobosHall_KnownStore");
        Scribe_Values.Look(ref knownLately, "PhobosHall_KnownLately");
        Scribe_Values.Look(ref knownStop, "PhobosHall_KnownStop");
        ExposeTrade();
        ExposeTown();
        People.ExposeData("PhobosHall");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        kind ??= "";
        quadrums ??= new List<HallQuadrum>();
        // What is known is worked out again in the game that is loaded.
        HallGoods.Forget();
    }

    // ---- Seen in play ----

    void IPeopledPlace.SeenCame(Pawn who, bool held)
    {
        if (Seen.WantsResult("industry.hall-people", held, who, "came")) Seen.Result("industry.hall-people", held, who, Label, "came", new[] { new KeyValuePair<string, double>("living", People.Lodgers.Count) });
    }

    void IPeopledPlace.SeenLeft(Pawn who, bool held, int count)
    {
        if (Seen.WantsResult("industry.hall-people", held, who, "left")) Seen.Result("industry.hall-people", held, who, Label, "left", new[] { new KeyValuePair<string, double>("left", count) });
    }

    void IPeopledPlace.SeenFed(float ate)
    {
        if (Seen.Wants("industry.hall-people", null, "fed")) Seen.Note("industry.hall-people", null, Label, "fed", new[] { new KeyValuePair<string, double>("ate", ate), new KeyValuePair<string, double>("people", People.Lodgers.Count) });
    }

    void IPeopledPlace.SeenStarved()
    {
        if (Seen.Wants("industry.hall-people", null, "starved")) Seen.Note("industry.hall-people", null, Label, "starved");
    }

    void IPeopledPlace.SeenLast(bool held)
    {
        if (Seen.WantsResult("industry.hall-people", held, null, "last")) Seen.Result("industry.hall-people", held, null, Label, "last");
    }

    void IPeopledPlace.SeenPaid(int paid, int silver, int left)
    {
        if (Seen.Wants("industry.hall-people", null, left > 0 ? "unpaid" : "paid"))
            Seen.Note("industry.hall-people", null, Label, left > 0 ? "unpaid" : "paid", new[] { new KeyValuePair<string, double>("paid", paid), new KeyValuePair<string, double>("silver", silver), new KeyValuePair<string, double>("left", left) });
    }
}
