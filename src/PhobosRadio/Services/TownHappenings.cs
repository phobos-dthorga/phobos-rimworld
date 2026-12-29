using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Skills;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

[DefOf]
public static class TownHappeningDefOf
{
    public static PhobosTownEventDef PhobosRadio_PastPlayBought = null!;
    public static PhobosTownEventDef PhobosRadio_PastPlayWithYourHelp = null!;
    public static PhobosTownEventDef PhobosRadio_PastPlayGiven = null!;
    public static PhobosTownEventDef PhobosRadio_PastPlayNewOwners = null!;
    public static PhobosTownEventDef PhobosRadio_PastPlaySetTaken = null!;
    public static PhobosTownEventDef PhobosRadio_PastPlayPulse = null!;
    public static PhobosTownEventDef PhobosRadio_PastPlayPulseSeen = null!;

    static TownHappeningDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(TownHappeningDefOf));
}

/// <summary>
/// What happens to towns' radios by itself, and how it is put right (Radio 0.208.0; docs/development/living-region.md, LR3 and LR4; the owner, 4 Dec 2026: "Yes, as events, and by what you do as well").
/// A storm takes a mast, raiders silence a town, and weeks later a weak signal is back. The colony notices a town it has heard, and can shorten the wait: with a gift, by talking them through it, or
/// with its own hands.
/// <para><b>Nothing is lost for good, and what is in use is spared</b> (LR5) [A]: a town with research or mail under way is never struck, one the colony works with is silent for a week at most, and a
/// faction's main station never falls.</para>
/// <para>Cost: once a day, one pass over the towns, to count those something could happen to and to mend what is due. Where something happens, a look at that one town.</para>
/// </summary>
public static class TownHappenings
{
    static PhobosTownRadioRulesDef Rules => PhobosTownRadioRulesDef.Only;

    internal static void Daily(Dictionary<int, TownRadio> towns)
    {
        var may = new List<Settlement>();
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (TownRadios.MayChange(town)) may.Add(town);
            if (!towns.TryGetValue(town.ID, out TownRadio? held) || held.down.Count == 0) continue;
            Notice(town, held);
            Back(town, held);
        }
        for (int left = TownChangeRule.Today(may.Count, RadioMod.Settings.townChanges, Rand.Value); left > 0; left--) Happen(may.RandomElement());
    }

    /// <summary>Something happens in a town, if anything can: one of those that fit it, or the one named. Null when nothing did.</summary>
    internal static TownEvent? Happen(Settlement town, PhobosTownEventDef? only = null)
    {
        List<PhobosTownRadioPartDef> sends = TownRadios.PartsOf(town).Where(static part => part.bands.Count > 0).ToList();
        TownRadio held = TownRadios.Held(town);
        bool spared = sends.Count == 0 || JointResearch.Partners.Any(partner => partner.town == town) || SatelliteMail.Items.Any(item => item.town == town);
        var fit = PhobosTownEventDef.All.Where(def => def.time == TownEventTime.InPlay && (only == null ? def.commonality > 0f : def == only) && (def.breaks == TownBreaks.None || !spared)
            && (!def.needsEnemy || EnemyNear(town)) && (def.savings.max <= 0f || TownSavings.Next(town, held) != null)).ToList();
        if (fit.Count == 0) return null;
        PhobosTownEventDef what = only ?? fit.RandomElementByWeight(static def => def.commonality);
        // What was told of its past so far stays as it was told.
        TownPast.Keep(town, held);
        PhobosTownRadioPartDef? about = null;
        if (what.breaks != TownBreaks.None)
        {
            TownRadios.ToChange(town);
            if (what.breaks == TownBreaks.One) sends = new List<PhobosTownRadioPartDef> { (about = sends.RandomElement())! };
            int most = TownRadios.Worked().Contains(town.ID) ? Rules.worstDaysInUse : int.MaxValue, today = TownRadios.Today;
            int days = TownChangeRule.MendDays(Rules.mendDaysByPeople.Evaluate(TownKinds.Of(town)!.People), what.mendFactor, Rand.Value, most);
            // One after the other: the first is back when it would be alone, and each other a quarter later.
            for (int i = 0; i < sends.Count; i++)
                held.down.Add(new TownDown { part = sends[i], from = today, until = today + System.Math.Min(most, days + i * System.Math.Max(1, days / 4)) });
            TownRadios.Changed(held);
        }
        if (what.savings != FloatRange.Zero)
        {
            float share = what.savings.RandomInRange;
            if (share < 0f)
            {
                held.helped *= 1f + share;
                TownSavings.Put(town, held, TownSavings.Now(town, held) * share, ours: false);
            }
            else if (TownSavings.Next(town, held) is { } next) TownSavings.Put(town, held, next.price * share, ours: false);
        }
        TownEvent happened = TownPast.Add(town, held, what, about?.defName, told: false);
        // Radio 0.610.0 (RE9): a real blow is what a town calls its friends about, on what still works.
        if (what.breaks != TownBreaks.None || what.savings.max < 0f) Traffic.TrafficLedger.AskedForHelp(town);
        return happened;
    }

    /// <summary>
    /// A nuclear burst's pulse silenced every radio the town sends on, for <paramref name="days"/> (Radio 0.300.0; docs/development/
    /// nuclear-pulse-and-radio.md, PU12): mended as any other silence, by time, a gift, talking them through or the colony's own hands. Unlike
    /// <see cref="Happen"/>, a town LR5 spares is silenced too, as the owner chose (card 4, 7 Dec 2026): the caller gives it fewer days. A part
    /// already silent is left as it was. Null when it had nothing on the air.
    /// </summary>
    internal static TownEvent? Pulse(Settlement town, int days)
    {
        List<PhobosTownRadioPartDef> sends = TownRadios.PartsOf(town).Where(static part => part.bands.Count > 0).ToList();
        if (sends.Count == 0) return null;
        TownRadio held = TownRadios.Held(town);
        TownPast.Keep(town, held);
        TownRadios.ToChange(town);
        int today = TownRadios.Today, most = TownRadios.Worked().Contains(town.ID) ? Rules.worstDaysInUse : int.MaxValue, added = 0;
        foreach (PhobosTownRadioPartDef part in sends)
        {
            if (held.down.Exists(each => each.part == part)) continue;
            held.down.Add(new TownDown { part = part, from = today, until = today + System.Math.Max(1, System.Math.Min(most, days)) });
            added++;
        }
        // The same burst told twice (on its map, then to the region) is remembered once.
        if (added == 0) return null;
        TownRadios.Changed(held);
        return TownPast.Add(town, held, TownHappeningDefOf.PhobosRadio_PastPlayPulse, null, told: false);
    }

    /// <summary>A town far enough from a large burst to keep its radios saw the flash, and remembers it (Radio 0.300.0, PU13). Null when its
    /// past already holds that night from today.</summary>
    internal static TownEvent? SawFlash(Settlement town)
    {
        TownRadio held = TownRadios.Held(town);
        List<TownEvent> past = TownPast.Keep(town, held);
        if (past.Exists(static each => each.def == TownHappeningDefOf.PhobosRadio_PastPlayPulseSeen && each.year == TownPast.YearNow)) return null;
        return TownPast.Add(town, held, TownHappeningDefOf.PhobosRadio_PastPlayPulseSeen, null, told: false);
    }

    static bool EnemyNear(Settlement town) => Find.WorldObjects.Settlements.Any(other => other.Faction is { IsPlayer: false } enemy && enemy != town.Faction && enemy.HostileTo(town.Faction)
        && WorldPlaces.SameLayer(other.Tile, town.Tile) && WorldPlaces.TilesApart(other.Tile, town.Tile) <= Rules.enemyTiles);

    // ---- Noticed, and back ----

    static string NamesOf(IEnumerable<TownDown> down) => TownRadios.NamesOf(down.Select(static each => each.part).ToList());

    static string DateOf(Settlement town, int day) => GenDate.DateShortStringAt(GenDate.TickGameToAbs(day * GenDate.TicksPerDay), Find.WorldGrid.LongLatOf(town.Tile));

    static string Days(int days) => (System.Math.Max(1, days) * GenDate.TicksPerDay).ToStringTicksToPeriod();

    /// <summary>A day or two on, whoever keeps a station misses what it has heard from a town before.</summary>
    static void Notice(Settlement town, TownRadio held)
    {
        int today = TownRadios.Today;
        List<TownDown> missed = held.down.Where(each => !each.known && held.heard.Contains(each.part) && today > each.from + town.ID % 2).ToList();
        if (missed.Count == 0 || !Find.Maps.Any(static map => map.IsPlayerHome && RadioNet.For(map).Stations.Count > 0)) return;
        foreach (TownDown each in missed) each.known = true;
        string why = "PhobosRadioTown_NobodySaysWhy".Translate().Resolve();
        if (!town.Faction.HostileTo(Faction.OfPlayer) && Cause(held) is { } cause)
        {
            cause.told = true;
            why = cause.Words(town);
        }
        TownRadios.Changed();
        TownRadios.Say("PhobosRadioTown_Silent".Translate(town.LabelCap.Named("TOWN"), NamesOf(missed).Named("PARTS"), DateOf(town, missed.Min(static each => each.from)).Named("DATE"), why.Named("WHY")).Resolve(),
            town, MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.town-silent", null, "noticed")) Seen.Note("radio.town-silent", null, town.LabelCap + ": " + NamesOf(missed), "noticed", NearestHome(town));
    }

    /// <summary>For test row 1734: how far a town is from the nearest home, in tiles; null with no home on the ground.</summary>
    static KeyValuePair<string, double>[]? NearestHome(Settlement town) => SkyPlans.Homes() is { Count: > 0 } homes && WorldPlaces.OnSurface(town.Tile)
        ? new[] { new KeyValuePair<string, double>("homeTiles", homes.Min(home => WorldPlaces.TilesApart(home, town.Tile))) } : null;

    static TownEvent? Cause(TownRadio held) => held.past?.FindLast(static each => each.def.breaks != TownBreaks.None);

    /// <summary>What is due works again, and whoever knew it was silent hears so.</summary>
    static void Back(Settlement town, TownRadio held)
    {
        List<TownDown> back = held.down.Where(static each => each.until <= TownRadios.Today).ToList();
        if (back.Count == 0) return;
        held.down.RemoveAll(back.Contains);
        TownYears.Over(held, back);
        TownRadios.Changed(held);
        if (Seen.Wants("radio.town-silent", null, "back")) Seen.Note("radio.town-silent", null, town.LabelCap + ": " + NamesOf(back), "back");
        if (back.Exists(static each => each.known))
            TownRadios.Say("PhobosRadioTown_Back".Translate(town.LabelCap.Named("TOWN"), NamesOf(back).Named("PARTS")).Resolve(), town, MessageTypeDefOf.PositiveEvent);
    }

    /// <summary>What the colony knows to be silent in a town, since when, and when they hope to be back; null with nothing.</summary>
    internal static string? CardLine(Settlement town)
    {
        if (TownRadios.HeldOf(town)?.down.Where(static each => each.known).ToList() is not { Count: > 0 } known) return null;
        NamedArgument parts = NamesOf(known).Named("PARTS"), since = DateOf(town, known.Min(static each => each.from)).Named("DATE");
        return (town.Faction.HostileTo(Faction.OfPlayer) ? "PhobosRadioTown_SilentSince".Translate(parts, since)
            : "PhobosRadioTown_SilentUntil".Translate(parts, since, Days(known.Min(static each => each.until) - TownRadios.Today).Named("TIME"))).Resolve();
    }

    // ---- Put right by the colony ----

    /// <summary>A gift pays for the mending first: what is left of it comes back in <paramref name="value"/>. Says so, or null with nothing to mend.</summary>
    internal static string? PaidFor(Settlement town, TownRadio held, ref double value)
    {
        if (held.down.Count == 0) return null;
        double cost = held.down.Sum(static each => each.part.price * Rules.mendCostShare), paid = System.Math.Min(value, cost);
        int today = TownRadios.Today;
        foreach (TownDown each in held.down) (each.until, each.known) = (today + TownChangeRule.DaysLeft(each.until - today, paid, cost), true);
        value -= paid;
        TownRadios.Changed();
        if (Seen.Wants("radio.town-mended", null, "a gift")) Seen.Note("radio.town-mended", null, town.LabelCap, "a gift", new[] { new KeyValuePair<string, double>("silver", paid) });
        return "PhobosRadioTown_GiftMends".Translate(NamesOf(held.down).Named("PARTS"), Days(held.down.Min(static each => each.until) - today).Named("TIME")).Resolve();
    }

    /// <summary>The nearest town of a faction with something silent, as its people would ask about it on a call from here; null with none.</summary>
    public static Settlement? Broken(Faction faction, PlanetTile from) =>
        Find.WorldObjects.Settlements.Where(town => town.Faction == faction && TownRadios.HeldOf(town) is { down.Count: > 0 })
            .OrderBy(town => SpacePath.Apart(from, town.Tile)).FirstOrDefault();

    /// <summary>What a faction's people say on a call of a town that is silent. From then on the colony knows.</summary>
    public static string AskedAbout(Settlement town)
    {
        if (TownRadios.HeldOf(town) is not { down.Count: > 0 } held) return "";
        foreach (TownDown each in held.down) each.known = true;
        if (Cause(held) is { } cause) cause.told = true;
        TownRadios.Changed();
        return "PhobosRadioTown_AskedAbout".Translate(town.LabelCap.Named("TOWN"), NamesOf(held.down).Named("PARTS")).Resolve();
    }

    /// <summary>What a call with a faction could mend: its nearest silent town, what is silent, and who would talk them through it or why nobody can. Null with nothing silent.</summary>
    public static (Settlement Town, string Parts, Pawn? Helper, string? Refused)? CallOffer(Faction faction, PlanetTile from, Pawn negotiator)
    {
        if (Broken(faction, from) is not { } town) return null;
        (Pawn? helper, string? refused) = RadioRunners.ByRadio(faction, SkillDefOf.Construction, RadioRulesDef.Current.neighbourMinSkill, negotiator);
        return (town, NamesOf(TownRadios.HeldOf(town)!.down), helper, refused);
    }

    /// <summary>The player chose it: an hour on the radio, as a neighbour's call is. Its end comes to <see cref="TalkedThrough"/>. Why nobody can, in the player's words, or null.</summary>
    public static string? TalkThrough(Settlement town, Pawn? negotiator)
    {
        (Pawn? helper, string? refused) = RadioRunners.ByRadio(town.Faction, SkillDefOf.Construction, RadioRulesDef.Current.neighbourMinSkill, negotiator);
        if (helper == null) return refused;
        if (helper == negotiator) RadioRunners.StayOn(helper);
        RadioNeighbours.Accept(town.Faction, town, helper, SkillDefOf.Construction);
        return null;
    }

    /// <summary>An hour's talk of building with a faction is done: whichever of its towns was silent, the nearest to the colony, is back within the day.</summary>
    internal static void TalkedThrough(Faction faction, Pawn colonist)
    {
        if (colonist.MapHeld is not { } map || Broken(faction, map.Tile) is not { } town || TownRadios.HeldOf(town) is not { } held) return;
        int tomorrow = TownRadios.Today + 1;
        foreach (TownDown each in held.down) (each.until, each.known) = (System.Math.Min(each.until, tomorrow), true);
        TownYears.Note(held, TownDid.Mended, colonist.LabelShort);
        TownRadios.Changed();
        TownRadios.Say("PhobosRadioTown_TalkedThrough".Translate(colonist.LabelShort.Named("COLONIST"), town.LabelCap.Named("TOWN"), NamesOf(held.down).Named("PARTS")).Resolve(), town, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.town-mended", colonist, "by radio")) Seen.Note("radio.town-mended", colonist, town.LabelCap, "by radio");
    }

    /// <summary>The colonist in a town who would mend its radio, and their caravan; or why nobody can.</summary>
    public static (Caravan? Caravan, Pawn? Who, string? Refused) MendingIn(Settlement town)
    {
        int level = RadioRulesDef.Current.neighbourMinSkill;
        Caravan? caravan = Find.WorldObjects.Caravans.FirstOrDefault(each => each.IsPlayerControlled && CaravanVisitUtility.SettlementVisitedNow(each) == town);
        if (caravan == null) return (null, null, "PhobosRadioTown_MendNobodyThere".Translate(town.LabelCap.Named("TOWN")).Resolve());
        Pawn? who = caravan.PawnsListForReading.Where(each => each.IsColonist && !each.Dead && !each.Downed && SkillLifts.OwnLevel(each, SkillDefOf.Construction) >= level)
            .OrderByDescending(static each => SkillLifts.OwnLevel(each, SkillDefOf.Construction)).FirstOrDefault();
        if (who == null) return (caravan, null, "PhobosRadioTown_MendNoSkill".Translate(SkillDefOf.Construction.label.Named("SKILL"), level.Named("LEVEL")).Resolve());
        return Stacks.Count(Components(caravan)) < Rules.mendComponents
            ? (caravan, who, "PhobosRadioTown_MendShort".Translate(Rules.mendComponents.Named("COUNT"), ThingDefOf.ComponentIndustrial.label.Named("THING")).Resolve()) : (caravan, who, null);
    }

    static IEnumerable<Thing> Components(Caravan caravan) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(static thing => thing.def == ThingDefOf.ComponentIndustrial);

    /// <summary>Whether the colony knows of something to mend in a town that would let it.</summary>
    public static bool CanBeMended(Settlement town) => !town.Faction.HostileTo(Faction.OfPlayer) && TownRadios.HeldOf(town) is { } held && held.down.Exists(static each => each.known);

    /// <summary>A colonist on a visit mends all that is silent.</summary>
    public static void Mend(Settlement town)
    {
        (Caravan? caravan, Pawn? who, string? refused) = MendingIn(town);
        if (refused != null)
        {
            Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (caravan == null || who == null || TownRadios.HeldOf(town) is not { down.Count: > 0 }) return;
        Stacks.Spend(Components(caravan), Rules.mendComponents);
        who.skills?.Learn(SkillDefOf.Construction, WorldRule.RunnerSkillXp, direct: true);
        MendedBy(town, who);
        RadioFavours.Thank(town.Faction, Rules.mendGoodwill, WordOfMouthDefOf.PhobosRadio_HelpedInPerson);
    }

    /// <summary>Somebody of the colony's stands in a town and puts it right: also whoever came because they asked for a builder.</summary>
    internal static void MendedBy(Settlement town, Pawn who)
    {
        if (TownRadios.HeldOf(town) is not { down.Count: > 0 } held) return;
        string parts = NamesOf(held.down);
        foreach (TownDown each in held.down) each.known = true;
        TownYears.Over(held, held.down);
        TownYears.Note(held, TownDid.Mended, who.LabelShort);
        held.down.Clear();
        TownRadios.Changed(held);
        TownRadios.Say("PhobosRadioTown_MendedBy".Translate(who.LabelShort.Named("COLONIST"), town.LabelCap.Named("TOWN"), parts.Named("PARTS")).Resolve(), town, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.town-mended", who, "by hand")) Seen.Note("radio.town-mended", who, town.LabelCap, "by hand");
    }
}
