using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Items;
using Phobos.Framework.WorldLines;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Pits;

/// <summary>
/// Who digs at a pit (D'thorga Industry 0.12.0; HM372). A person's digging is the game's own mining speed, so a skill, an implant, a gene or a tool of any mod counts by itself; so does a colony
/// mechanoid that can mine, a machine any mod has told the Framework of (<see cref="CaravanMachines"/>: the Fossor's arm, a drill rig, a truck), and the people of an outpost on the tile next door.
/// <para><b>Those who live in the pit are the game's own world pawns</b>, kept for good by the game's own list, with their needs at rest as for everybody it keeps off a map: the pit feeds them from its
/// larder once a day. The game goes on ageing them and tending their wounds. This holds only the list of who they are.</para>
/// </summary>
public partial class WorldObject_PhobosPit
{
    List<Pawn> lodgers = new();
    // In nutrition, as the game counts it.
    float larder;
    int hungry;
    int hired, wanted;
    int purse;

    List<Caravan>? camped; // not saved: looked up again each moment
    (int Tick, int Frame) campedAt = (-1, -1);

    /// <summary>The colony's people who live here.</summary>
    public IReadOnlyList<Pawn> Lodgers => lodgers;
    public int Hired => hired;
    public int Wanted => wanted;
    public int Purse => purse;
    public float Larder => larder;

    /// <summary>The colony's caravans that stand still on the tile. Kept for a moment, since its page asks every frame.</summary>
    List<Caravan> Camped()
    {
        (int, int) now = (Find.TickManager.TicksGame / 60, Time.frameCount / 30);
        if (camped != null && campedAt == now && !camped.Exists(static caravan => caravan.Destroyed)) return camped;
        campedAt = now;
        return camped = Find.WorldObjects.ObjectsAt(Tile).OfType<Caravan>().Where(static caravan => caravan.IsPlayerControlled && CaravanTravel.Halted(caravan)).ToList();
    }

    // ---- Digging ----

    static bool Mines(Pawn pawn) => pawn is { Dead: false, Downed: false } && (pawn.RaceProps.Humanlike ? !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Mining)
        : pawn.IsColonyMech && pawn.RaceProps.mechEnabledWorkTypes.Contains(WorkTypeDefOf.Mining));

    /// <summary>What somebody digs beside a person of middling skill: 1 at the game's own middling mining speed.</summary>
    public static float Pace(Pawn pawn) => Mines(pawn) ? Mathf.Max(0f, pawn.GetStatValue(StatDefOf.MiningSpeed)) : 0f;

    static IEnumerable<Pawn> Diggers(Caravan caravan) => CaravanHands.All(caravan).Concat(caravan.PawnsListForReading.Where(static pawn => !pawn.RaceProps.Humanlike)).Where(Mines);

    LineCrew Machines(Caravan caravan) => LineCrew.Of(caravan, Kind.crew, atSea: false);

    /// <summary>The people of an outpost, or any place another mod keeps people in, on this tile or the next.</summary>
    IEnumerable<Pawn> Neighbours()
    {
        if (CaravanHands.Elsewhere is not { } elsewhere) return Enumerable.Empty<Pawn>();
        WorldGrid grid = Find.WorldGrid;
        return Find.WorldObjects.AllWorldObjects.Where(each => each != this && each is not Caravan && each.Faction == Faction.OfPlayer && each.Tile.Layer == Tile.Layer && grid.IsNeighborOrSame(each.Tile, Tile))
            .SelectMany(each => elsewhere(each) ?? Enumerable.Empty<Pawn>()).Where(CaravanHands.CanWork);
    }

    /// <summary>How many people's digging those here come to now.</summary>
    /// <param name="building">The colony's own are building the next stage, so only the hired dig.</param>
    /// <param name="work">Whether an hour of it is done now, so that the machines use their fuel.</param>
    /// <param name="fighting">At a fire, where the dredger is no help.</param>
    PitHands Hands(List<Caravan> here, bool building, bool work, bool fighting = false)
    {
        PitDredge dredge = fighting ? default : Dredge;
        double paid = hired * F.hiredPace;
        if (building && Builders(here).Any()) return PitRule.Hands(Enumerable.Empty<PitCrew>(), paid, F, dredge);
        var crews = new List<PitCrew>();
        foreach (Caravan caravan in here)
        {
            float own = Diggers(caravan).Sum(Pace);
            LineCrew machines = Machines(caravan);
            bool run = machines.Any && own > 0f;
            crews.Add(new PitCrew(own, run ? machines.SpeedUp : 1.0));
            if (!work || !run) continue;
            machines.Work(1f);
            if (Seen.Wants("industry.pit-machines")) Seen.Note("industry.pit-machines", null, Label + ": " + machines.Text(), null, new[] { new KeyValuePair<string, double>("times", machines.SpeedUp) });
        }
        double neighbours = Neighbours().Sum(Pace) * F.neighbourShare;
        if (work && neighbours > 0.0 && Seen.Wants("industry.pit-neighbours")) Seen.Note("industry.pit-neighbours", null, Label, null, new[] { new KeyValuePair<string, double>("hands", neighbours) });
        return PitRule.Hands(crews, lodgers.Sum(Pace) + paid + neighbours, F, dredge);
    }

    /// <summary>What a day would bring at this moment's hands, in kilograms.</summary>
    public double PerDayNow
    {
        get
        {
            if (!Digs || Burning) return 0.0;
            double hands = Hands(Camped(), BuildingNow, work: false).All;
            return PitRule.Dig(hands * (1.0 - CoverPart(hands)), Standing!.digs, Room, Left, F);
        }
    }

    /// <summary>Whether everybody here has left the digging to cover bare faces.</summary>
    public bool OnlyCovering => Digs && Room > 0.0 && !Burning && Hands(Camped(), BuildingNow, work: false).All is > 0.0 and double hands && CoverPart(hands) >= 1.0;

    List<Pawn> Builders(List<Caravan> here) => here.SelectMany(CaravanHands.All).Concat(lodgers.Where(CaravanHands.CanWork)).Concat(Neighbours()).Distinct().ToList();

    // ---- Living here ----

    /// <summary>What somebody eats in a day, by their own body and genes.</summary>
    static float Eats(Pawn pawn) => pawn.needs?.food is { } food ? food.FoodFallPerTickAssumingCategory(HungerCategory.Fed) * GenDate.TicksPerDay : 0f;

    public float EatsPerDay => lodgers.Sum(Eats);

    /// <summary>Why somebody of a caravan's cannot come to live here, in words that follow their name and a colon; null when they can.</summary>
    internal string? StayRefusal(Caravan caravan, Pawn pawn)
    {
        if (!caravan.PawnsListForReading.Contains(pawn)) return "PhobosPit_StaySeated".Translate().Resolve();
        if (pawn.IsQuestLodger()) return "PhobosPit_StayGuest".Translate().Resolve();
        if (!pawn.DevelopmentalStage.Adult()) return "PhobosPit_StayYoung".Translate().Resolve();
        if (pawn.health.HasHediffsNeedingTend() || pawn.InMentalState) return "PhobosPit_StayIll".Translate().Resolve();
        if (HediffDefOf.PregnantHuman != null && pawn.health.hediffSet.HasHediff(HediffDefOf.PregnantHuman)) return "PhobosPit_StayPregnant".Translate().Resolve();
        if (!Mines(pawn)) return "PhobosPit_StayNoMining".Translate().Resolve();
        // What stays behind needs somebody to lead it: animals, prisoners and vehicles cannot go on alone.
        List<Pawn> rest = caravan.PawnsListForReading.Where(other => other != pawn).ToList();
        return rest.Count > 0 && !CaravanHands.All(caravan).Any(other => other != pawn && CaravanUtility.IsOwner(other, Faction.OfPlayer)) ? "PhobosPit_StayLast".Translate().Resolve() : null;
    }

    /// <summary>Somebody leaves their caravan and lives in the pit from now on. What they carried for the caravan stays with it.</summary>
    internal bool Stay(Caravan caravan, Pawn pawn)
    {
        if (StayRefusal(caravan, pawn) != null) return false;
        List<Pawn> others = caravan.PawnsListForReading.Where(other => other != pawn).ToList();
        if (others.Count > 0) CaravanInventoryUtility.MoveAllInventoryToSomeoneElse(pawn, others);
        caravan.RemovePawn(pawn);
        if (!Find.WorldPawns.Contains(pawn)) Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.KeepForever);
        else Find.WorldPawns.ForcefullyKeptPawns.Add(pawn);
        lodgers.Add(pawn);
        if (caravan.PawnsListForReading.Count == 0 && !caravan.Destroyed) caravan.Destroy();
        campedAt = (-1, -1);
        if (Seen.WantsResult("industry.pit-lodgers", pawn.IsWorldPawn() && pawn.GetCaravan() == null, pawn, "came"))
            Seen.Result("industry.pit-lodgers", pawn.IsWorldPawn() && pawn.GetCaravan() == null, pawn, Label, "came", new[] { new KeyValuePair<string, double>("living", lodgers.Count) });
        return true;
    }

    /// <summary>People who live here set out: they stand on the tile as a caravan, with food for the road from the larder. Null with nobody to go.</summary>
    internal Caravan? SendOut(IReadOnlyList<Pawn> who, bool tell = true)
    {
        List<Pawn> going = who.Where(pawn => lodgers.Contains(pawn) && !pawn.Dead && !pawn.Destroyed).ToList();
        if (going.Count == 0) return null;
        const int RoadDays = 5;
        float eat = going.Sum(Eats) * RoadDays;
        lodgers.RemoveAll(going.Contains);
        foreach (Pawn pawn in going) Find.WorldPawns.ForcefullyKeptPawns.Remove(pawn);
        Caravan party = CaravanMaker.MakeCaravan(going, Faction.OfPlayer, Tile, addToWorldPawnsIfNotAlready: true);
        float each = ThingDefOf.Pemmican.GetStatValueAbstract(StatDefOf.Nutrition);
        int packs = each <= 0f ? 0 : Mathf.FloorToInt(Mathf.Min(larder, eat) / each);
        larder = Mathf.Max(0f, larder - packs * each);
        while (packs > 0)
        {
            Thing food = ThingMaker.MakeThing(ThingDefOf.Pemmican);
            food.stackCount = Mathf.Min(packs, ThingDefOf.Pemmican.stackLimit);
            packs -= food.stackCount;
            CaravanInventoryUtility.GiveThing(party, food);
        }
        campedAt = (-1, -1);
        if (tell) Messages.Message("PhobosPit_SetOut".Translate(going.Select(static pawn => pawn.LabelShortCap).ToCommaList(useAnd: true).Named("PEOPLE"), Label.Named("PIT")).Resolve(), party, MessageTypeDefOf.TaskCompletion, historical: false);
        bool all = going.TrueForAll(pawn => pawn.GetCaravan() == party);
        if (Seen.WantsResult("industry.pit-lodgers", all, going[0], "left")) Seen.Result("industry.pit-lodgers", all, going[0], Label, "left", new[] { new KeyValuePair<string, double>("left", going.Count) });
        return party;
    }

    /// <summary>The game is about to end with people of the colony's still living here: it does not know of them, so they set out, and it goes on.</summary>
    void LastOnesOut()
    {
        if (SendOut(lodgers.ToList(), tell: false) is not { } party) return;
        Find.GameEnder.CheckOrUpdateGameOver();
        PitWords.Letter("PhobosPit_LastLabel", "PhobosPit_Last".Translate(Label.Named("PIT")), LetterDefOf.NegativeEvent, party);
        if (Seen.WantsResult("industry.pit-last", !Find.GameEnder.gameEnding)) Seen.Result("industry.pit-last", !Find.GameEnder.gameEnding, null, Label);
    }

    void Eat()
    {
        foreach (Pawn dead in lodgers.Where(static pawn => pawn == null || pawn.Dead || pawn.Destroyed).ToList())
            if (dead != null) Messages.Message("PhobosPit_Died".Translate(dead.LabelShortCap.Named("PERSON"), Label.Named("PIT")).Resolve(), this, MessageTypeDefOf.PawnDeath);
        // Whoever another mod has taken elsewhere meanwhile lives there now.
        lodgers.RemoveAll(static pawn => pawn == null || pawn.Dead || pawn.Destroyed || pawn.Spawned || pawn.Faction != Faction.OfPlayer || pawn.GetCaravan() != null);
        float need = EatsPerDay;
        if (lodgers.Count == 0 || need <= 0f)
        {
            hungry = 0;
            return;
        }
        if (larder >= need)
        {
            (larder, hungry) = (larder - need, 0);
            if (Seen.Wants("industry.pit-fed")) Seen.Note("industry.pit-fed", null, Label, null, new[] { new KeyValuePair<string, double>("ate", need), new KeyValuePair<string, double>("people", lodgers.Count) });
            return;
        }
        larder = 0f;
        if (++hungry < Kind.hungryDays)
        {
            Messages.Message("PhobosPit_Hungry".Translate(Label.Named("PIT")).Resolve(), this, MessageTypeDefOf.NegativeEvent);
            return;
        }
        hungry = 0;
        if (SendOut(lodgers.ToList(), tell: false) is not { } party) return;
        PitWords.Letter("PhobosPit_StarvedLabel", "PhobosPit_Starved".Translate(Label.Named("PIT")), LetterDefOf.NegativeEvent, party);
        if (Seen.Wants("industry.pit-starved")) Seen.Note("industry.pit-starved", null, Label);
    }

    // ---- Food and silver brought ----

    /// <summary>What of a caravan's food would keep in a larder and feed people: no drugs, nothing they would only eat in despair, nothing gone off.</summary>
    static IEnumerable<Thing> Food(Caravan caravan) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(static thing => thing.def.IsNutritionGivingIngestible && thing.def.ingestible is
        { HumanEdible: true, drugCategory: DrugCategory.None, preferability: >= FoodPreferability.RawBad } && thing is not Corpse).OrderBy(static thing => thing.def.ingestible.preferability);

    internal static float FoodOf(Caravan caravan) => Food(caravan).Sum(static thing => thing.stackCount * thing.GetStatValue(StatDefOf.Nutrition));

    /// <summary>A caravan leaves about so much food, the plainest first. What was brought is kept in the pit's cellar and does not spoil (simplified).</summary>
    internal void LeaveFood(Caravan caravan, float nutrition)
    {
        float left = 0f;
        foreach (Thing thing in Food(caravan).ToList())
        {
            float each = thing.GetStatValue(StatDefOf.Nutrition);
            if (each <= 0f || left >= nutrition) continue;
            int pieces = Mathf.Min(thing.stackCount, Mathf.CeilToInt((nutrition - left) / each - 0.001f));
            left += pieces * each;
            thing.SplitOff(pieces).Destroy();
        }
        if (left <= 0f) return;
        larder += left;
        Messages.Message("PhobosPit_FoodLeft".Translate(caravan.LabelCap.Named("CARAVAN"), left.ToString("0.#").Named("FOOD"), Label.Named("PIT")).Resolve(), this, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    internal static int SilverOf(Caravan caravan) => Stacks.Count(SiteBuild.Carried(caravan, ThingDefOf.Silver));

    internal void LeaveSilver(Caravan caravan, int silver)
    {
        int left = Stacks.Spend(SiteBuild.Carried(caravan, ThingDefOf.Silver), silver);
        purse += left;
        if (left > 0) Messages.Message("PhobosPit_SilverLeft".Translate(caravan.LabelCap.Named("CARAVAN"), left.Named("SILVER"), Label.Named("PIT")).Resolve(), this, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    internal void TakeSilver(Caravan caravan)
    {
        foreach (Thing pile in Stacks.Silver(purse)) CaravanInventoryUtility.GiveThing(caravan, pile);
        purse = 0;
    }

    // ---- Hired hands ----

    static bool Sends(Settlement town) => town is { Destroyed: false, Faction: { IsPlayer: false, defeated: false } faction } && faction.def.humanlikeFaction && !faction.def.permanentEnemy && !faction.HostileTo(Faction.OfPlayer);

    /// <summary>The towns near enough, and friendly enough, to send hands: the nearest first. One that remembers the smoke of a pit sends nobody until it is put right (0.14.0).</summary>
    public static List<Settlement> Towns(PhobosPitExtension kind, PlanetTile tile) => Find.WorldObjects.Settlements.Where(town => Sends(town) && PitTowns.Owed(town) == 0 && WorldPlaces.TilesApart(town.Tile, tile) <= kind.hireTiles)
        .OrderBy(town => WorldPlaces.TilesApart(town.Tile, tile)).ToList();

    /// <summary>The most hands its neighbours can send.</summary>
    public int Hireable => PitRule.Hireable(Towns(Kind, Tile).Count, Kind.handsEachTown, Kind.mostHired);

    internal void Hire(int hands)
    {
        wanted = Mathf.Clamp(hands, 0, Kind.mostHired);
        // Nobody needs to be paid off: they go home the same day.
        hired = Mathf.Min(hired, wanted);
    }

    /// <summary>Those who worked today are paid; whoever cannot be goes home, and tomorrow's come if there is silver for them.</summary>
    void PayDay()
    {
        if (hired == 0 && wanted == 0) return;
        PitShares paid = PitRule.HandOut(purse, hired, Kind.payPerDay);
        int spent = purse - Mathf.FloorToInt((float)paid.Left + 0.001f), left = hired - paid.Served;
        purse -= spent;
        if (hired > 0 && Seen.Wants("industry.pit-hired", null, left > 0 ? "unpaid" : "paid"))
            Seen.Note("industry.pit-hired", null, Label, left > 0 ? "unpaid" : "paid", new[] { new KeyValuePair<string, double>("paid", paid.Served), new KeyValuePair<string, double>("silver", spent), new KeyValuePair<string, double>("left", left) });
        hired = paid.Served;
        if (left > 0)
        {
            Messages.Message("PhobosPit_Unpaid".Translate(left.Named("COUNT"), Label.Named("PIT")).Resolve(), this, MessageTypeDefOf.NegativeEvent);
            return;
        }
        int most = Mathf.Min(wanted, Hireable);
        if (hired > most)
        {
            Messages.Message("PhobosPit_CalledHome".Translate((hired - most).Named("COUNT"), Label.Named("PIT")).Resolve(), this, MessageTypeDefOf.NegativeEvent);
            hired = most;
        }
        // Nobody walks here for an empty purse: a day's pay for each must lie in it.
        else if (hired < most) hired = Mathf.Max(hired, Mathf.Min(most, Kind.payPerDay <= 0f ? most : Mathf.FloorToInt(purse / Kind.payPerDay)));
    }

    void ExposePeople()
    {
        Scribe_Collections.Look(ref lodgers, "PhobosPit_Lodgers", LookMode.Reference);
        Scribe_Values.Look(ref larder, "PhobosPit_Larder");
        Scribe_Values.Look(ref hungry, "PhobosPit_Hungry");
        Scribe_Values.Look(ref hired, "PhobosPit_Hired");
        Scribe_Values.Look(ref wanted, "PhobosPit_Wanted");
        Scribe_Values.Look(ref purse, "PhobosPit_Purse");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        lodgers ??= new List<Pawn>();
        lodgers.RemoveAll(static pawn => pawn == null);
    }
}
