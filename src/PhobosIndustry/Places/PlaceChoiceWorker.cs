using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Initiatives;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Halls;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.Places;

/// <summary>What a town's look says of one kind of place: its best tile or why it has none, who is short of what it would give, and what stands in its way.</summary>
readonly record struct PlaceAnswer(PhobosPlaceKindDef Kind, PlaceSite Site, PlaceLack Lack, PlaceRefusal Refusal)
{
    /// <summary>How short somebody is of what it would give, whether or not the town has a tile for it.</summary>
    public double Wanted { get; init; }

    /// <summary>How many times over the town counts it: more than 1 for a kind its people lean to (0.10.0).</summary>
    public double Lean { get; init; }

    /// <summary>What it is worth to the town, which its choice goes by. The world's cap goes by the site's own score, so a leaning town pushes nobody out for it.</summary>
    public double Score => Site.Score * Lean;
}

/// <summary>One kind a town looks over its land for: who is short of what, how much it wants it, how far it leans to it, and the search.</summary>
readonly record struct PlaceAsked(PhobosPlaceKindDef Kind, Dictionary<string, PlaceLack> Lacks, double Wanted, double Lean, PlaceSearch Search);

/// <summary>
/// The facts towns weigh their places by (D'thorga Industry 0.5.0; piece 4 of docs/development/world-industry-slice-4.md): each town's own land, looked over
/// for every kind at once, and what each standing place is worth now. Nothing here is saved, and nothing here opens anything.
/// <para><b>Cost</b>: a town's look, at most once a quadrum, and none for one whose neighbours want nothing a place could give. It reads the town's own tiles
/// within 12 steps, some hundreds at most, from arrays and figures the game holds, and works out <b>at most one new ground sheet</b>.</para>
/// </summary>
static class PlaceScores
{
    /// <summary>How near a tile's own sheet must come to what the quick look promised for the town to go by it at once.</summary>
    const double NearEnough = 0.98;

    static int lookTown = -1, lookTick = -1, takenTick = -1;
    static readonly Dictionary<string, PlaceAnswer> look = new(StringComparer.Ordinal);
    static readonly HashSet<int> taken = new();
    static readonly List<(int Tile, int Steps)> land = new();
    static readonly Dictionary<string, double> yields = new(StringComparer.Ordinal);
    // What each standing place's town would miss it, by tile, for the day's market. Worked out again with each.
    static HallMarket? lacksOf;
    static readonly Dictionary<int, double> lacks = new();

    public static void NewGame()
    {
        (lookTown, lookTick, takenTick, lacksOf) = (-1, -1, -1, null);
        look.Clear();
        lacks.Clear();
    }

    /// <summary>Whether towns may open places at all: the setting, world industry running, and somebody keeping the land.</summary>
    public static bool On => GameComponent_PhobosIndustryPlaces.Cap > 0 && WorldIndustry.Enabled && Territory.On;

    /// <summary>Whether what a look needs is at hand: whose land is whose, worked out since the load, and the book of deals.</summary>
    public static bool Ready => Territory.WorkedOutAt >= 0 && HallScores.Market() != null;

    /// <summary>
    /// How short a standing place's town and its partners would be of its family now without it, 0 to 1; 0 for one that is shut, 1 for one still being built.
    /// What it gave itself is given back first (0.6.0), or a place that meets its town's want would look worth nothing.
    /// </summary>
    public static double LackNow(IndustryPlace place)
    {
        if (place.Shut) return 0.0;
        if (place.stage.Length > 0 || HallScores.Market() is not { } market) return 1.0;
        if (lacksOf != market)
        {
            lacksOf = market;
            lacks.Clear();
        }
        if (lacks.TryGetValue(place.tile, out double known)) return known;
        string town = "t" + place.town;
        return lacks[place.tile] = place.Kind is { } kind && WorldIndustry.Settled()?.Sums.TryGetValue(town, out IndustryTownSums? sums) == true
            ? IndustryPlaceRule.LackOf(town, kind.Figures, place.family, sums.Output, market, PhobosPlaceKindDef.F,
                sums.Places.FirstOrDefault(run => run.Tile == place.tile).Moved).Share : 0.0;
    }

    /// <summary>What a town's look says of a kind of place, worked out for every kind together, once for each look.</summary>
    public static PlaceAnswer? For(Settlement town, PhobosPlaceKindDef kind)
    {
        int now = Find.TickManager.TicksGame;
        if (lookTown != town.ID || lookTick != now)
        {
            (lookTown, lookTick) = (town.ID, now);
            look.Clear();
            Look(town, now);
        }
        return look.TryGetValue(kind.defName, out PlaceAnswer answer) ? answer : null;
    }

    static float LineOf(PhobosPlaceKindDef kind) => OpenPlaceWorker.ChoiceOf(kind)?.line ?? float.MaxValue;

    static void Look(Settlement town, int now)
    {
        if (HallScores.Market() is not { } market || GameComponent_PhobosIndustryPlaces.Current is not { } book
            || WorldIndustry.Settled() is not { } world || !world.Sums.TryGetValue(LivingEconomy.KeyOf(town), out IndustryTownSums? sums)) return;
        IndustryPlaceFigures f = PhobosPlaceKindDef.F;
        List<string> has = book.Of(town.ID).Where(static place => !place.Abandoned).Select(static place => place.family).ToList();
        var asked = new List<PlaceAsked>();
        foreach (PhobosPlaceKindDef kind in PhobosPlaceKindDef.Opened)
        {
            Dictionary<string, PlaceLack> wants = IndustryPlaceRule.Lacks(LivingEconomy.KeyOf(town), kind.Figures, sums.Output, has, market, f);
            double lean = kind.LeanOf(town.Faction?.def);
            double most = wants.Count == 0 ? 0.0 : lean * wants.Values.Max(static one => one.Share);
            // Ground counts at most in full, so nothing nobody is short enough of can clear the line: its land is not looked over.
            if (InitiativeRule.Clears(most, LineOf(kind))) asked.Add(new PlaceAsked(kind, wants, most, lean, new PlaceSearch(kind.Figures, f, Shares(wants))));
        }
        if (asked.Count == 0) return;
        Gather(now);
        Territory.LandOf(town, f.farthest, land);
        PlanetLayer surface = Find.WorldGrid.Surface;
        foreach ((int id, int steps) in land)
        {
            bool stands = taken.Contains(id);
            var tile = new PlanetTile(id, surface);
            bool rough = PlaceGround.Quick(tile, yields);
            foreach (PlaceAsked one in asked)
                if (stands && one.Lean > 1.0 && book.TakesOver(one.Kind, town, tile) is { } left)
                    one.Search.Look(id, steps, IndustryPlaceRule.WithLeft(yields, PlaceTrade.LeftNow(left), f), rough: rough);
                else one.Search.Look(id, steps, yields, stands, rough);
        }
        // Whether the world has room is asked only for what would open, and before any sheet is worked out: in a full world most towns' would be for nothing.
        PlaceRefusal Room(int i, PlaceSite site) => site.Why == PlaceSiting.Found && InitiativeRule.Clears(site.Score * asked[i].Lean, LineOf(asked[i].Kind))
            ? book.May(asked[i].Kind, town, new PlanetTile(site.Tile, surface), site.Score, LackNow, out _) : PlaceRefusal.None;
        var sites = asked.Select(static one => one.Search.Best).ToList();
        PlaceRefusal[] refusals = sites.Select((site, i) => Room(i, site)).ToArray();
        int settled = Settle(book, town, asked, sites, refusals, surface, f);
        if (settled >= 0) refusals[settled] = Room(settled, sites[settled]);
        for (int i = 0; i < asked.Count; i++)
        {
            (PhobosPlaceKindDef kind, Dictionary<string, PlaceLack> wants, double most, double lean, _) = asked[i];
            look[kind.defName] = new PlaceAnswer(kind, sites[i], wants.TryGetValue(sites[i].Family, out PlaceLack lack) ? lack : default, refusals[i]) { Wanted = most, Lean = lean };
        }
    }

    static Dictionary<string, double> Shares(Dictionary<string, PlaceLack> wants) => wants.ToDictionary(static one => one.Key, static one => one.Value.Share, StringComparer.Ordinal);

    /// <summary>
    /// The one new ground sheet of a look: for the best of its sites that goes by the quick reading, where the town could pay for it. A sheet that bears the
    /// reading out settles it. One that does not leaves the town looking over its land until its next look, which knows that tile. A town that cannot pay
    /// works out none: its choice waits for the silver, and says how much. Nor does one the world has no room for. Answers which site its sheet bore out, -1 for none.
    /// </summary>
    static int Settle(GameComponent_PhobosIndustryPlaces book, Settlement town, List<PlaceAsked> asked, List<PlaceSite> sites,
        PlaceRefusal[] refusals, PlanetLayer surface, IndustryPlaceFigures f)
    {
        int best = -1, settled = -1;
        double Score(int i) => sites[i].Score * asked[i].Lean;
        bool Open(int i) => sites[i] is { Why: PlaceSiting.Found, Rough: true } && refusals[i] == PlaceRefusal.None;
        for (int i = 0; i < sites.Count; i++)
            if (Open(i) && InitiativeRule.Clears(Score(i), LineOf(asked[i].Kind)) && (best < 0 || Score(i) > Score(best))
                && TownPurses.ShortBy(town, OpenPlaceWorker.ChoiceOf(asked[i].Kind)!.cost) == 0) best = i;
        if (best < 0) return -1;
        for (int i = 0; i < sites.Count; i++)
        {
            if (!Open(i)) continue;
            PlaceSite site = sites[i];
            if (i == best && PlaceGround.Of(new PlanetTile(site.Tile, surface)) is { } known)
            {
                if (book.TakesOver(asked[i].Kind, town, new PlanetTile(site.Tile, surface)) is { } left) known = IndustryPlaceRule.WithLeft(known, PlaceTrade.LeftNow(left), f);
                int steps = land.Find(one => one.Tile == site.Tile).Steps;
                PlaceSite sure = IndustryPlaceRule.Site(asked[i].Kind.Figures, new[] { new PlaceTile(site.Tile, steps, known) }, f, Shares(asked[i].Lacks));
                if (sure.Why == PlaceSiting.Found && sure.Score >= site.Score * NearEnough)
                {
                    sites[i] = sure;
                    settled = i;
                    continue;
                }
            }
            sites[i] = site with { Why = PlaceSiting.NotKnownYet, Tile = -1 };
        }
        return settled;
    }

    /// <summary>Every surface tile with something on it: gathered once for all the towns that look in the same tick.</summary>
    static void Gather(int now)
    {
        if (takenTick == now) return;
        takenTick = now;
        taken.Clear();
        PlanetLayer surface = Find.WorldGrid.Surface;
        foreach (WorldObject each in Find.WorldObjects.AllWorldObjects)
            if (each.Tile.Valid && each.Tile.Layer == surface) taken.Add(each.Tile.tileId);
        foreach (IndustryPlace place in GameComponent_PhobosIndustryPlaces.Current?.All ?? (IReadOnlyList<IndustryPlace>)Array.Empty<IndustryPlace>()) taken.Add(place.tile);
    }
}

/// <summary>
/// Opens a place of its choice's kind on the town's own land (D'thorga Industry 0.5.0; world industry IN24; piece 4 of
/// docs/development/world-industry-slice-4.md), where the ground holds what the town or a partner is short of. It is one of the town's works, as a hall is:
/// one at a time, at the same pace, from the same purse. The place itself is opened, moved on and kept by <see cref="GameComponent_PhobosIndustryPlaces"/>.
/// </summary>
public sealed class OpenPlaceWorker : InitiativeWorker, ITownWork
{
    /// <summary>How much of its wish a town still counts when no tile of its will do: enough to say so, and too little to hide what else it could do.</summary>
    const double NoTileCounts = 0.5;

    /// <summary>How far under its line a choice stands that only the world's number of places holds back.</summary>
    const double JustUnder = 0.001;

    PhobosPlaceKindDef? kind;

    PhobosPlaceKindDef? Kind => kind ??= def.GetModExtension<PhobosPlaceChoice>()?.kind;

    static Dictionary<PhobosPlaceKindDef, PhobosInitiativeDef>? choices;

    /// <summary>The choice that opens a kind of place, or null where no mod gives it one.</summary>
    public static PhobosInitiativeDef? ChoiceOf(PhobosPlaceKindDef kind)
    {
        if (choices == null)
        {
            choices = new Dictionary<PhobosPlaceKindDef, PhobosInitiativeDef>();
            foreach (PhobosInitiativeDef each in DefDatabase<PhobosInitiativeDef>.AllDefsListForReading)
                if (each.Usable && each.Worker is OpenPlaceWorker && each.GetModExtension<PhobosPlaceChoice>()?.kind is { } opens) choices.TryAdd(opens, each);
        }
        return choices.TryGetValue(kind, out PhobosInitiativeDef? choice) ? choice : null;
    }

    static bool MayAct(InitiativeActor actor) => PlaceScores.On && LivingEconomy.Counts(actor.Town) && !TownHolders.Occupied(actor.Town);

    PlaceAnswer? Answer(InitiativeActor actor) => Kind is { } opens ? PlaceScores.For(actor.Town, opens) : null;

    public override bool Ready(InitiativeActor actor) => !MayAct(actor) || PlaceScores.Ready;

    public override double Score(InitiativeActor actor)
    {
        if (!MayAct(actor) || Answer(actor) is not { } answer) return double.NaN;
        return answer.Site.Why switch
        {
            // Under its line with a tile found: nobody is short enough for what the ground gives, so there is nothing to say.
            PlaceSiting.Found when !InitiativeRule.Clears(answer.Score, def.line) => double.NaN,
            PlaceSiting.Found when answer.Refusal == PlaceRefusal.None => answer.Score,
            PlaceSiting.Found => def.line - JustUnder,
            PlaceSiting.NotKnownYet => def.line - JustUnder,
            PlaceSiting.NoGround or PlaceSiting.AllTaken => Math.Min(answer.Wanted, def.line) * NoTileCounts,
            _ => double.NaN,
        };
    }

    public override string Subject(InitiativeActor actor) => Answer(actor) is { Site.Tile: >= 0 and var tile } ? tile.ToString(CultureInfo.InvariantCulture) : "";

    public override string Why(InitiativeActor actor) => Answer(actor) is { } answer && answer.Site.Tile >= 0 && Kind is { } opens
        ? PlaceWords.Why(actor.Town, opens, answer, def.cost) : "";

    public override string WhyNot(InitiativeActor actor) => Answer(actor) is { } answer && Kind is { } opens ? PlaceWords.WhyNot(opens, answer) : "";

    static GameComponent_PhobosIndustryPlaces? Book => GameComponent_PhobosIndustryPlaces.Current;

    /// <summary>The place a work opens, while it is still being opened; null once it stands, or is gone.</summary>
    static IndustryPlace? Opening(PhobosInitiativeWork work) =>
        int.TryParse(work.subject, NumberStyles.Integer, CultureInfo.InvariantCulture, out int tile) && Book?.At(tile) is { stage.Length: > 0 } place ? place : null;

    public override bool StillHolds(InitiativeActor actor, PhobosInitiativeWork work) => Opening(work) is { } place && place.town == actor.Id && !TownHolders.Occupied(actor.Town);

    public override void Begin(InitiativeActor actor, PhobosInitiativeWork work)
    {
        if (Kind is not { } opens || Book is not { } book || Answer(actor) is not { } answer || answer.Site.Tile < 0) return;
        PlaceOpened opened = book.Open(opens, actor.Town, new PlanetTile(answer.Site.Tile, Find.WorldGrid.Surface), answer.Site, work.reason, work.stage, PlaceScores.LackNow);
        if (opened.Place != null) return;
        // Asked a moment ago, so this should not happen. The silver goes back, and the work ends at the next look.
        TownPurses.Put(actor.Town, def.cost);
        IndustryMod.Logger.Info(actor.Town.LabelCap + " could not open the place it had paid for: " + opened.Refusal);
    }

    public override void OnStage(InitiativeActor actor, PhobosInitiativeWork work, PhobosInitiativeStage stage)
    {
        if (Opening(work) is { } place) (place.stage, place.stageSince) = (stage.key, Find.TickManager.TicksGame);
    }

    public override void End(InitiativeActor? actor, PhobosInitiativeWork work, bool finished)
    {
        if (Opening(work) is not { } place || Book is not { } book) return;
        if (finished && actor != null) book.Finish(place);
        else book.Drop(place, "PhobosIndustry_PlaceWhyStopped".Translate().Resolve());
    }

    bool ITownWork.On => PlaceScores.On;

    string? ITownWork.Working(PhobosInitiativeWork work, string stage) =>
        Opening(work) is { } place ? "PhobosIndustry_WorkPlace".Translate(PlaceWords.What(place).Named("PLACE"), stage.Named("STAGE"), work.reason.Named("REASON")).Resolve() : null;
}

/// <summary>
/// Closes a place that has been of no use to its town for six quadrums running (D'thorga Industry 0.7.0; piece 6 of
/// docs/development/world-industry-slice-4.md): the town had nobody to spare for it, or hardly anybody wanted what it gave. Looked at before anything a town
/// might open, as closing a hall is, and not held to the pace. Places still close with the setting "Places on the world map" at 0.
/// </summary>
public sealed class ClosePlaceWorker : InitiativeWorker, ITownWork
{
    /// <summary>As closing a hall scores: above growing one, and above anything a town might build or open.</summary>
    const double CloseScore = 3.0;

    static bool MayAct(InitiativeActor actor) => WorldIndustry.Enabled && LivingEconomy.Counts(actor.Town) && !TownHolders.Occupied(actor.Town);

    static bool Useless(IndustryPlace place) => place.AtWork && place.idle >= PhobosPlaceKindDef.F.closeAfter;

    static IndustryPlace? Which(InitiativeActor actor) => GameComponent_PhobosIndustryPlaces.Current?.Of(actor.Id).FirstOrDefault(Useless);

    static IndustryPlace? Closing(PhobosInitiativeWork work) =>
        int.TryParse(work.subject, NumberStyles.Integer, CultureInfo.InvariantCulture, out int tile) ? GameComponent_PhobosIndustryPlaces.Current?.At(tile) : null;

    public override double Score(InitiativeActor actor) => MayAct(actor) && Which(actor) != null ? CloseScore : double.NaN;

    public override string Subject(InitiativeActor actor) => Which(actor)?.tile.ToString(CultureInfo.InvariantCulture) ?? "";

    public override string Why(InitiativeActor actor) => Which(actor) is not { } place ? ""
        : place.gave < place.could * PhobosPlaceKindDef.F.closeMoved ? "PhobosIndustry_PlaceWhyNoHands".Translate().Resolve()
        : "PhobosIndustry_WhyUnsold".Translate(WorldIndustry.FamilyLabel(place.family).Named("GOODS")).Resolve();

    // Work once begun goes on, as a hall's closing does, unless the place is gone or another town's by then.
    public override bool StillHolds(InitiativeActor actor, PhobosInitiativeWork work) => Closing(work) is { Abandoned: false } place && place.town == actor.Id;

    public override void End(InitiativeActor? actor, PhobosInitiativeWork work, bool finished)
    {
        if (finished && actor is { } town && Closing(work) is { Abandoned: false } place && place.town == town.Id)
            GameComponent_PhobosIndustryPlaces.Current?.Abandon(place, work.reason, "by itself");
    }

    bool ITownWork.On => WorldIndustry.Enabled;

    string? ITownWork.Working(PhobosInitiativeWork work, string stage) => Closing(work) is { } place
        ? "PhobosIndustry_WorkClose".Translate(PlaceWords.What(place).Named("HALL"), work.reason.Named("REASON")).Resolve() : null;
}
