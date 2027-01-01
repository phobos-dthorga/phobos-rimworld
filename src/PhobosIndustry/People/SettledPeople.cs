using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Pits;
using Phobos.Industry.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.People;

/// <summary>What a place pays and how it is fed.</summary>
/// <param name="HireTiles">How far away a town may be to send hands, in tiles.</param>
/// <param name="HungryDays">How many days with too little food those who live there bear before they pack up.</param>
public readonly record struct PeopleTerms(float PayPerDay, float HireTiles, int HandsEachTown, int MostHired, int HungryDays);

/// <summary>A place on the world map where people of the colony's live and hired hands work: a pit, or a hall. It says who can work there and in which words; <see cref="SettledPeople"/> does the rest.</summary>
public interface IPeopledPlace
{
    WorldObject Spot { get; }
    /// <summary>What a message about it points at (0.29.0).</summary>
    WorldObject Look => Spot;
    /// <summary>Whether its hired hands are all from the one town it stands in (0.29.0).</summary>
    bool OneTown => false;
    SettledPeople People { get; }
    PeopleTerms Terms { get; }
    /// <summary>Why somebody is of no use there, in words that follow their name and a colon; null when they are.</summary>
    string? NoUse(Pawn pawn);
    /// <summary>The sentences that speak of what is done there.</summary>
    PeopleWords Words { get; }
    /// <summary>What somebody would do there, for the menu of who may stay.</summary>
    string WouldDo(Pawn pawn);
    /// <summary>What so many hired hands would bring, in words that follow their number and pay; null for nothing to say (0.27.0).</summary>
    string? HiredWouldDo(int hands) => null;

    // Seen in play: each place has test rows of its own, so each writes its own notes.
    void SeenCame(Pawn who, bool held);
    void SeenLeft(Pawn who, bool held, int count);
    void SeenFed(float ate);
    void SeenStarved();
    void SeenLast(bool held);
    void SeenPaid(int paid, int silver, int left);
}

/// <summary>The sentences of a place that differ by what is done there, as language keys already translated.</summary>
public sealed record PeopleWords(string HireDesc, string StayDesc, string OutDesc, string StarvedLabel, string LastLabel);

/// <summary>
/// Who lives and works at one of the colony's places on the world map (D'thorga Industry 0.26.0, out of the pit's own code of 0.12.0; HM372, and world industry's IN60 and IN61): people of the colony's who
/// have settled there, what they eat, hired hands from the towns near by, and the silver they are paid from.
/// <para><b>Those who live there are the game's own world pawns</b>, kept for good by the game's own list, with their needs at rest as for everybody it keeps off a map: the place feeds them from its
/// larder once a day. The game goes on ageing them and tending their wounds. This holds only the list of who they are.</para>
/// <para><b>A town's hands are counted once for all the colony's places</b> (<see cref="HandsRule"/>), the nearer first.</para>
/// <para><b>The keys it saves begin with the place's own word</b> (PhobosPit_Lodgers and so on) and are in saves: never rename one.</para>
/// </summary>
public sealed class SettledPeople
{
    readonly IPeopledPlace place; // not saved: whoever owns it gives itself
    List<Pawn> lodgers = new();
    // In nutrition, as the game counts it.
    float larder;
    int hungry;
    int hired, wanted;
    int purse;

    List<Caravan>? camped; // not saved: looked up again each moment
    (int Tick, int Frame) campedAt = (-1, -1);
    int hireable; // not saved: worked out again each moment
    (int Tick, int Frame) hireableAt = (-1, -1);

    public SettledPeople(IPeopledPlace place) => this.place = place;

    WorldObject Spot => place.Spot;
    PlanetTile Tile => place.Spot.Tile;
    string Label => place.Spot.Label;

    /// <summary>The colony's people who live here.</summary>
    public IReadOnlyList<Pawn> Lodgers => lodgers;
    public int Hired => hired;
    public int Wanted => wanted;
    public int Purse => purse;
    public float Larder => larder;
    /// <summary>Whether those who live here went short of food yesterday (0.27.0).</summary>
    public bool Hungry => lodgers.Count > 0 && hungry > 0;
    /// <summary>Whether hands are wanted and not even one can be paid (0.27.0).</summary>
    public bool Unpaid => wanted > 0 && hired == 0 && purse < place.Terms.PayPerDay;

    static (int, int) Moment => (Find.TickManager.TicksGame / 60, Time.frameCount / 30);

    /// <summary>The colony's caravans that stand still on the tile. Kept for a moment, since its page asks every frame.</summary>
    public List<Caravan> Camped()
    {
        (int, int) now = Moment;
        if (camped != null && campedAt == now && !camped.Exists(static caravan => caravan.Destroyed)) return camped;
        campedAt = now;
        return camped = Find.WorldObjects.ObjectsAt(Tile).OfType<Caravan>().Where(static caravan => caravan.IsPlayerControlled && CaravanTravel.Halted(caravan)).ToList();
    }

    /// <summary>The people of an outpost, or any place another mod keeps people in, on this tile or the next.</summary>
    public IEnumerable<Pawn> Neighbours()
    {
        if (CaravanHands.Elsewhere is not { } elsewhere) return Enumerable.Empty<Pawn>();
        WorldGrid grid = Find.WorldGrid;
        return Find.WorldObjects.AllWorldObjects.Where(each => each != Spot && each is not Caravan && each.Faction == Faction.OfPlayer && each.Tile.Layer == Tile.Layer && grid.IsNeighborOrSame(each.Tile, Tile))
            .SelectMany(each => elsewhere(each) ?? Enumerable.Empty<Pawn>()).Where(CaravanHands.CanWork);
    }

    /// <summary>Everybody of the colony's who is here or next door and could put something up.</summary>
    public List<Pawn> Builders() => Camped().SelectMany(CaravanHands.All).Concat(lodgers.Where(CaravanHands.CanWork)).Concat(Neighbours()).Distinct().ToList();

    /// <summary>Whether anybody is here to run a thing.</summary>
    public bool Manned => hired > 0 || lodgers.Count > 0 || Camped().Any(static caravan => CaravanHands.All(caravan).Any());

    // ---- Living here ----

    /// <summary>What somebody eats in a day, by their own body and genes.</summary>
    static float Eats(Pawn pawn) => pawn.needs?.food is { } food ? food.FoodFallPerTickAssumingCategory(HungerCategory.Fed) * GenDate.TicksPerDay : 0f;

    public float EatsPerDay => lodgers.Sum(Eats);

    public float FoodDays => EatsPerDay is > 0f and float eat ? larder / eat : 0f;

    /// <summary>Why somebody of a caravan's cannot come to live here, in words that follow their name and a colon; null when they can.</summary>
    public string? StayRefusal(Caravan caravan, Pawn pawn)
    {
        if (!caravan.PawnsListForReading.Contains(pawn)) return "PhobosPit_StaySeated".Translate().Resolve();
        if (pawn.IsQuestLodger()) return "PhobosPit_StayGuest".Translate().Resolve();
        if (!pawn.DevelopmentalStage.Adult()) return "PhobosPit_StayYoung".Translate().Resolve();
        if (pawn.health.HasHediffsNeedingTend() || pawn.InMentalState) return "PhobosPit_StayIll".Translate().Resolve();
        if (HediffDefOf.PregnantHuman != null && pawn.health.hediffSet.HasHediff(HediffDefOf.PregnantHuman)) return "PhobosPit_StayPregnant".Translate().Resolve();
        if (place.NoUse(pawn) is { } useless) return useless;
        // What stays behind needs somebody to lead it: animals, prisoners and vehicles cannot go on alone.
        List<Pawn> rest = caravan.PawnsListForReading.Where(other => other != pawn).ToList();
        return rest.Count > 0 && !CaravanHands.All(caravan).Any(other => other != pawn && CaravanUtility.IsOwner(other, Faction.OfPlayer)) ? "PhobosPit_StayLast".Translate().Resolve() : null;
    }

    /// <summary>Somebody leaves their caravan and lives here from now on. What they carried for the caravan stays with it.</summary>
    public bool Stay(Caravan caravan, Pawn pawn)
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
        place.SeenCame(pawn, pawn.IsWorldPawn() && pawn.GetCaravan() == null);
        return true;
    }

    /// <summary>People who live here set out: they stand on the tile as a caravan, with food for the road from the larder. Null with nobody to go.</summary>
    public Caravan? SendOut(IReadOnlyList<Pawn> who, bool tell = true)
    {
        List<Pawn> going = who.Where(pawn => lodgers.Contains(pawn) && !pawn.Dead && !pawn.Destroyed).ToList();
        if (going.Count == 0) return null;
        const int RoadDays = 5;
        float eat = going.Sum(Eats) * RoadDays;
        lodgers.RemoveAll(going.Contains);
        foreach (Pawn pawn in going) Find.WorldPawns.ForcefullyKeptPawns.Remove(pawn);
        Caravan party = CaravanMaker.MakeCaravan(going, Faction.OfPlayer, Tile, addToWorldPawnsIfNotAlready: true);
        TakeFood(party, eat);
        campedAt = (-1, -1);
        if (tell) Messages.Message("PhobosPit_SetOut".Translate(going.Select(static pawn => pawn.LabelShortCap).ToCommaList(useAnd: true).Named("PEOPLE"), Label.Named("PIT")).Resolve(), party, MessageTypeDefOf.TaskCompletion, historical: false);
        place.SeenLeft(going[0], going.TrueForAll(pawn => pawn.GetCaravan() == party), going.Count);
        return party;
    }

    /// <summary>A caravan takes food from the larder, up to so much of it, as pemmican.</summary>
    public void TakeFood(Caravan caravan, float nutrition)
    {
        float each = ThingDefOf.Pemmican.GetStatValueAbstract(StatDefOf.Nutrition);
        int packs = each <= 0f ? 0 : Mathf.FloorToInt(Mathf.Min(larder, nutrition) / each);
        larder = Mathf.Max(0f, larder - packs * each);
        while (packs > 0)
        {
            Thing food = ThingMaker.MakeThing(ThingDefOf.Pemmican);
            food.stackCount = Mathf.Min(packs, ThingDefOf.Pemmican.stackLimit);
            packs -= food.stackCount;
            CaravanInventoryUtility.GiveThing(caravan, food);
        }
    }

    public Caravan? SendAllOut(bool tell = false) => SendOut(lodgers.ToList(), tell);

    /// <summary>Called on a rare tick: the game is about to end with people of the colony's still living here. It does not know of them, so they set out, and it goes on.</summary>
    public void LastOnesOut()
    {
        if (lodgers.Count == 0 || !Find.GameEnder.gameEnding || SendAllOut() is not { } party) return;
        Find.GameEnder.CheckOrUpdateGameOver();
        Find.LetterStack.ReceiveLetter(place.Words.LastLabel, "PhobosPit_Last".Translate(Label.Named("PIT")), LetterDefOf.NegativeEvent, party);
        place.SeenLast(!Find.GameEnder.gameEnding);
    }

    /// <summary>A day's meals.</summary>
    public void Eat()
    {
        foreach (Pawn dead in lodgers.Where(static pawn => pawn == null || pawn.Dead || pawn.Destroyed).ToList())
            if (dead != null) Messages.Message("PhobosPit_Died".Translate(dead.LabelShortCap.Named("PERSON"), Label.Named("PIT")).Resolve(), place.Look, MessageTypeDefOf.PawnDeath);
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
            place.SeenFed(need);
            return;
        }
        larder = 0f;
        if (++hungry < place.Terms.HungryDays)
        {
            Messages.Message("PhobosPit_Hungry".Translate(Label.Named("PIT")).Resolve(), place.Look, MessageTypeDefOf.NegativeEvent);
            return;
        }
        hungry = 0;
        if (SendAllOut() is not { } party) return;
        Find.LetterStack.ReceiveLetter(place.Words.StarvedLabel, "PhobosPit_Starved".Translate(Label.Named("PIT")), LetterDefOf.NegativeEvent, party);
        place.SeenStarved();
    }

    // ---- Food and silver brought ----

    /// <summary>What of a caravan's food would keep in a larder and feed people: no drugs, nothing they would only eat in despair, nothing gone off.</summary>
    static IEnumerable<Thing> Food(Caravan caravan) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(static thing => thing.def.IsNutritionGivingIngestible && thing.def.ingestible is
        { HumanEdible: true, drugCategory: DrugCategory.None, preferability: >= FoodPreferability.RawBad } && thing is not Corpse).OrderBy(static thing => thing.def.ingestible.preferability);

    static float FoodOf(Caravan caravan) => Food(caravan).Sum(static thing => thing.stackCount * thing.GetStatValue(StatDefOf.Nutrition));

    /// <summary>A caravan leaves about so much food, the plainest first. What was brought is kept in the place's cellar and does not spoil (simplified).</summary>
    public void LeaveFood(Caravan caravan, float nutrition)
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
        Messages.Message("PhobosPit_FoodLeft".Translate(caravan.LabelCap.Named("CARAVAN"), left.ToString("0.#").Named("FOOD"), Label.Named("PIT")).Resolve(), place.Look, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    internal static int SilverOf(Caravan caravan) => Stacks.Count(SiteBuild.Carried(caravan, ThingDefOf.Silver));

    public void LeaveSilver(Caravan caravan, int silver)
    {
        int left = Stacks.Spend(SiteBuild.Carried(caravan, ThingDefOf.Silver), silver);
        purse += left;
        if (left > 0) Messages.Message("PhobosPit_SilverLeft".Translate(caravan.LabelCap.Named("CARAVAN"), left.Named("SILVER"), Label.Named("PIT")).Resolve(), place.Look, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    public void TakeSilver(Caravan caravan)
    {
        foreach (Thing pile in Stacks.Silver(purse)) CaravanInventoryUtility.GiveThing(caravan, pile);
        purse = 0;
    }

    /// <summary>Silver comes into the purse, or goes out of it. Never below nothing.</summary>
    public void Silver(int silver) => purse = Math.Max(0, purse + silver);

    // ---- Hired hands ----

    static bool Sends(Settlement town) => town is { Destroyed: false, Faction: { IsPlayer: false, defeated: false } faction } && faction.def.humanlikeFaction && !faction.def.permanentEnemy && !faction.HostileTo(Faction.OfPlayer);

    /// <summary>The towns near enough, and friendly enough, to send hands. One that remembers the smoke of a pit sends nobody until it is put right (0.14.0).</summary>
    static List<HandsTown> Towns(PlanetTile tile, float tiles) => Find.WorldObjects.Settlements.Where(town => Sends(town) && PitTowns.Owed(town) == 0)
        .Select(town => new HandsTown(town.ID, WorldPlaces.TilesApart(town.Tile, tile))).Where(town => town.Tiles <= tiles).ToList();

    /// <summary>The most hands the towns could send to a tile, after what they send to the colony's other places.</summary>
    /// <param name="here">The place that asks, if it stands already.</param>
    public static int Hireable(PlanetTile tile, PeopleTerms terms, IPeopledPlace? here = null)
    {
        var asked = new List<HandsAsked> { new(here?.Spot.ID ?? int.MaxValue, terms.MostHired, terms.HandsEachTown, Towns(tile, terms.HireTiles)) };
        foreach (WorldObject each in Find.WorldObjects.AllWorldObjects)
            if (each is IPeopledPlace { People.wanted: > 0 } other && other != here && !each.Destroyed)
                asked.Add(new HandsAsked(each.ID, other.People.wanted, other.Terms.HandsEachTown, Towns(each.Tile, other.Terms.HireTiles)));
        return HandsRule.Share(asked)[0];
    }

    /// <summary>The same for this place. Kept for a moment, since its page asks every frame.</summary>
    public int MostHireable
    {
        get
        {
            (int, int) now = Moment;
            if (hireableAt == now) return hireable;
            hireableAt = now;
            return hireable = Hireable(Tile, place.Terms, place);
        }
    }

    public void Hire(int hands)
    {
        wanted = Mathf.Clamp(hands, 0, place.Terms.MostHired);
        // Nobody needs to be paid off: they go home the same day.
        hired = Mathf.Min(hired, wanted);
    }

    /// <summary>The hired hands go home for now: there is nothing for them to do. They are still wanted, and come again with the next pay day.</summary>
    public void SendHiredHome() => hired = 0;

    /// <summary>Those who worked today are paid; whoever cannot be goes home, and tomorrow's come if there is silver for them.</summary>
    /// <param name="worked">Whether there was work today: without it nobody is owed anything.</param>
    public void PayDay(bool worked = true)
    {
        if (hired == 0 && wanted == 0) return;
        float pay = place.Terms.PayPerDay;
        int left = 0;
        if (worked)
        {
            PitShares paid = PitRule.HandOut(purse, hired, pay);
            int spent = purse - Mathf.FloorToInt((float)paid.Left + 0.001f);
            left = hired - paid.Served;
            purse -= spent;
            if (hired > 0) place.SeenPaid(paid.Served, spent, left);
            hired = paid.Served;
        }
        if (left > 0)
        {
            Messages.Message("PhobosPit_Unpaid".Translate(left.Named("COUNT"), Label.Named("PIT")).Resolve(), place.Look, MessageTypeDefOf.NegativeEvent);
            return;
        }
        int most = Mathf.Min(wanted, MostHireable);
        if (hired > most)
        {
            Messages.Message("PhobosPit_CalledHome".Translate((hired - most).Named("COUNT"), Label.Named("PIT")).Resolve(), place.Look, MessageTypeDefOf.NegativeEvent);
            if (Seen.Wants("industry.hands-called")) Seen.Note("industry.hands-called", null, Label, null, new[] { new KeyValuePair<string, double>("went", hired - most), new KeyValuePair<string, double>("stay", most) });
            hired = most;
        }
        // Nobody walks here for an empty purse: a day's pay for each must lie in it.
        else if (hired < most) hired = Mathf.Max(hired, Mathf.Min(most, pay <= 0f ? most : Mathf.FloorToInt(purse / pay)));
    }

    // ---- Buttons ----

    public Command_Action HireButton() => new()
    {
        defaultLabel = "PhobosPit_Hire".Translate(),
        defaultDesc = place.Words.HireDesc,
        icon = KitIcons.Get("UI/Commands/ForColonists"),
        action = () => Find.WindowStack.Add(new FloatMenu(HireMenu())),
    };

    public Command_Action OutButton()
    {
        var button = new Command_Action
        {
            defaultLabel = "PhobosPit_Out".Translate(),
            defaultDesc = place.Words.OutDesc,
            icon = KitIcons.Get("UI/Commands/FormCaravan"),
            action = () => Find.WindowStack.Add(new FloatMenu(OutMenu())),
        };
        if (lodgers.Count == 0) button.Disable("PhobosPit_PageNobodyLives".Translate());
        return button;
    }

    /// <summary>What a caravan that stands here can do for its people: somebody stays, food is left, silver is left or taken.</summary>
    /// <param name="moving">Why nothing can be done now, for a caravan on its way; else null.</param>
    public IEnumerable<Gizmo> CaravanButtons(Caravan caravan, string? moving)
    {
        List<Pawn> people = CaravanHands.All(caravan).ToList();
        yield return Asked("PhobosPit_Stay".Translate(), place.Words.StayDesc, "UI/Commands/Settle", moving ?? (people.Count == 0 ? "PhobosPit_StayNobody".Translate().Resolve() : null), () => StayMenu(caravan, people));
        float food = FoodOf(caravan);
        yield return Asked("PhobosPit_Food".Translate(), "PhobosPit_FoodDesc".Translate(FoodDays.ToString("0.#").Named("DAYS")).Resolve(), "UI/Buttons/Ingest", moving ?? (food <= 0f ? "PhobosPit_FoodNone".Translate().Resolve() : null), () => FoodMenu(caravan, food));
        int silver = SilverOf(caravan);
        yield return Asked("PhobosPit_Silver".Translate(), "PhobosPit_SilverDesc".Translate(purse.Named("SILVER")).Resolve(), "UI/Commands/OfferGifts", moving ?? (silver == 0 && purse == 0 ? "PhobosPit_SilverNone".Translate().Resolve() : null), () => SilverMenu(caravan, silver));
    }

    /// <summary>A button that opens a menu, greyed with its reason.</summary>
    public static Command_Action Asked(string label, string desc, string icon, string? refused, Func<List<FloatMenuOption>> menu)
    {
        var command = new Command_Action { defaultLabel = label, defaultDesc = desc, icon = KitIcons.Get(icon), action = () => Find.WindowStack.Add(new FloatMenu(menu())) };
        if (refused != null) command.Disable(refused);
        return command;
    }

    /// <summary>How many hands the menu offers.</summary>
    static readonly int[] Steps = { 0, 2, 4, 8, 12 };

    List<FloatMenuOption> HireMenu()
    {
        PeopleTerms terms = place.Terms;
        int most = MostHireable;
        var menu = new List<FloatMenuOption>();
        foreach (int hands in Steps.Where(count => count <= terms.MostHired))
        {
            string label = (hands == 0 ? "PhobosPit_HireNone".Translate() : "PhobosPit_HireCount".Translate(hands.Named("COUNT"), (hands * terms.PayPerDay).ToString("0").Named("PAY"))).Resolve();
            if (hands > 0 && place.HiredWouldDo(hands) is { } does) label += ": " + does;
            if (hands == wanted) label += " " + "PhobosPit_HireNow".Translate().Resolve();
            if (hands > most) menu.Add(new FloatMenuOption(label + ": " + (most > 0 ? "PhobosPit_HireFewer".Translate(most.Named("MOST")) : Towns(Tile, terms.HireTiles).Count > 0 ? "PhobosPit_HireBusy".Translate()
                : "PhobosPit_HireNobody".Translate(terms.HireTiles.ToString("0").Named("TILES"))).Resolve(), null));
            else menu.Add(new FloatMenuOption(label, () => Hire(hands)));
        }
        return menu;
    }

    List<FloatMenuOption> OutMenu()
    {
        var menu = new List<FloatMenuOption> { new("PhobosPit_OutAll".Translate(lodgers.Count.Named("COUNT")).Resolve(), () => SendAllOut(tell: true)) };
        menu.AddRange(lodgers.Select(pawn => new FloatMenuOption(pawn.LabelCap, () => SendOut(new[] { pawn }))));
        return menu;
    }

    List<FloatMenuOption> StayMenu(Caravan caravan, List<Pawn> people)
    {
        var menu = new List<FloatMenuOption>();
        int can = people.Count(pawn => StayRefusal(caravan, pawn) == null);
        if (can > 1) menu.Add(new FloatMenuOption("PhobosPit_StayAll".Translate().Resolve(), () =>
        {
            // Asked again for each: the last of them may have to stay with the animals.
            foreach (Pawn pawn in people) Stay(caravan, pawn);
        }));
        foreach (Pawn pawn in people)
            menu.Add(StayRefusal(caravan, pawn) is { } why ? new FloatMenuOption(pawn.LabelShortCap + ": " + why, null) : new FloatMenuOption(place.WouldDo(pawn), () => Stay(caravan, pawn)));
        return menu;
    }

    List<FloatMenuOption> FoodMenu(Caravan caravan, float food)
    {
        var menu = new List<FloatMenuOption> { new("PhobosPit_FoodAll".Translate(food.ToString("0.#").Named("FOOD")).Resolve(), () => LeaveFood(caravan, food)) };
        if (EatsPerDay is not (> 0f and float eat)) return menu;
        foreach (int days in new[] { 5, 15, 30, 60 })
            if (days * eat < food) menu.Add(new FloatMenuOption("PhobosPit_FoodDays".Translate(days.Named("DAYS"), (days * eat).ToString("0.#").Named("FOOD")).Resolve(), () => LeaveFood(caravan, days * eat)));
        return menu;
    }

    List<FloatMenuOption> SilverMenu(Caravan caravan, int silver)
    {
        var menu = new List<FloatMenuOption>();
        foreach (int sum in new[] { 100, 250, 500, 1000, 2500 })
            if (sum < silver) menu.Add(new FloatMenuOption("PhobosPit_SilverGive".Translate(sum.Named("SILVER")).Resolve(), () => LeaveSilver(caravan, sum)));
        if (silver > 0) menu.Add(new FloatMenuOption("PhobosPit_SilverGiveAll".Translate(silver.Named("SILVER")).Resolve(), () => LeaveSilver(caravan, silver)));
        if (purse > 0) menu.Add(new FloatMenuOption("PhobosPit_SilverTake".Translate(purse.Named("SILVER")).Resolve(), () => TakeSilver(caravan)));
        return menu;
    }

    // ---- What is said of them ----

    /// <summary>The lines of a page's part about its people.</summary>
    public List<string> Lines()
    {
        var hands = new List<string>
        {
            hired == 0 && wanted == 0 ? (place.OneTown ? "PhobosHall_PageHiredTownNone" : "PhobosPit_PageHiredNone").Translate(MostHireable.Named("MOST")).Resolve()
                : (place.OneTown ? "PhobosHall_PageHiredTown" : "PhobosPit_PageHired").Translate(hired.Named("COUNT"), wanted.Named("WANTED"), MostHireable.Named("MOST")).Resolve(),
        };
        if (wanted > 0 || purse > 0) hands.Add("PhobosPit_PagePurse".Translate(purse.Named("SILVER"), PurseLasts.Named("TIME")).Resolve());
        if (lodgers.Count == 0) hands.Add("PhobosPit_PageNobodyLives".Translate().Resolve());
        else
        {
            hands.Add("PhobosPit_PageLives".Translate(lodgers.Count.Named("COUNT"), lodgers.Select(static pawn => pawn.LabelShortCap).ToCommaList(useAnd: true).Named("PEOPLE")).Resolve());
            hands.Add("PhobosPit_PageLarder".Translate(FoodDays.ToString("0.#").Named("DAYS")).Resolve());
        }
        return hands;
    }

    string PurseLasts => wanted <= 0 || place.Terms.PayPerDay <= 0f ? "PhobosPit_LastsUnknown".Translate().Resolve()
        : ((int)Math.Min(int.MaxValue, purse / (place.Terms.PayPerDay * (double)wanted) * GenDate.TicksPerDay)).ToStringTicksToPeriod(allowSeconds: false);

    // ---- Saved ----

    /// <param name="key">The place's own word, which its keys begin with.</param>
    public void ExposeData(string key)
    {
        Scribe_Collections.Look(ref lodgers, key + "_Lodgers", LookMode.Reference);
        Scribe_Values.Look(ref larder, key + "_Larder");
        Scribe_Values.Look(ref hungry, key + "_Hungry");
        Scribe_Values.Look(ref hired, key + "_Hired");
        Scribe_Values.Look(ref wanted, key + "_Wanted");
        Scribe_Values.Look(ref purse, key + "_Purse");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        lodgers ??= new List<Pawn>();
        lodgers.RemoveAll(static pawn => pawn == null);
    }

    // For trying it.
    internal void DevGive(int silver, float food) => (purse, larder) = (purse + silver, larder + food);
}
