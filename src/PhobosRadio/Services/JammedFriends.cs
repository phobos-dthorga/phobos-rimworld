using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using BandPlace = Phobos.Radio.Physics.BandPlace;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Friends drowned out write to say so (Radio 0.312.0; docs/development/radio-mail-answers.md, MA28): when an allied or neutral faction is first warned of for our jamming
/// (slice 14's "Allies resent our jamming"), the drowned town writes to the colony's home nearest it, in its own words. Three answers:
/// <list type="bullet">
/// <item><b>We will stop</b>: a promise of quiet on their radios for <see cref="StopDays"/> days, checked every hour; drowned once in that time, it is broken. Kept, they think
/// better of the colony; broken, worse, besides the tie's own fall.</item>
/// <item><b>This is whom we jam, and why</b>: the colony's best talker explains, with a chance from <see cref="JammedFriendsRule.Chance"/>; accepted, the faction bears the
/// noise for <see cref="BearDays"/> days without losing goodwill.</item>
/// <item><b>Take this place in the band</b>: where a spot jammer leaves part of the band clear, the town is told the nearest clear place, and moves its radios there for good.</item>
/// </list>
/// The answer acts when it is sent, not when it arrives, a simplification [A].
/// <para>Cost: one letter when a faction is first warned of; once an in-game hour, a look over the promises of quiet (a handful at most). The gap is looked for only when the
/// letter is open: the town's few bands, across the band's places, against the colony's sending jammers.</para>
/// </summary>
public static class JammedFriends
{
    /// <summary>Days of quiet promised, the goodwill a kept and a broken promise bring, days a town bears the noise once persuaded, and goodwill for a place in the band [A].</summary>
    public const float StopDays = 5f, BearDays = 15f;
    public const int KeptGoodwill = 4, BrokenGoodwill = 4, MovedGoodwill = 2;

    /// <summary>The letter's data: which town wrote. A promise's: drowned since it was made, and its goodwill already given.</summary>
    const string FactTown = "jamTown", FactDrowned = "drowned", FactSettled = "settled";
    const string DoneExplained = "jamwhy", DoneMoved = "jammove";

    /// <summary>A faction has just been warned of: its drowned town writes to the colony's home nearest it, if it talks by radio.</summary>
    internal static void Write(Settlement town, int hours, IReadOnlyList<BandDef> bands)
    {
        if (town.Faction is not { IsPlayer: false } faction || !FactionDoctors.Talks(faction)) return;
        MapParent? home = Find.Maps.Where(static map => map.IsPlayerHome && map.Parent != null && SatelliteMail.OwnHome(map.Parent))
            .OrderBy(map => WorldPlaces.TilesApart(map.Tile, town.Tile)).FirstOrDefault()?.Parent;
        if (home == null) return;
        string bandList = bands.Select(static band => band.label).ToCommaList(useAnd: true);
        var letter = new PhobosMessage(JammedFriendsDefOf.PhobosRadio_JammedFriends, MailGrade.Priority,
            "PhobosRadioJammedFriends_Subject".Translate(town.LabelCap.Named("TOWN")).Resolve(),
            "PhobosRadioJammedFriends_Words".Translate(hours.Named("HOURS"), bandList.Named("BANDS"), faction.Name.Named("FACTION")).Resolve()) { signed = town.LabelCap }
            .From(town).To(home);
        letter.data = MailFactsRule.Set(letter.data, FactTown, new[] { town.ID.ToString(System.Globalization.CultureInfo.InvariantCulture) });
        // It has a raid's clock on it, so it goes whether there is room or not, and the rest wait the longer (Radio 0.582.0, RW28).
        MailBudget.Deliver(letter);
        // Radio 0.314.0 (MA52): counted in the jammer's week.
        MachineMail.Wrote(home);
        if (Seen.Wants("radio.jammed-friends", null, "wrote")) Seen.Note("radio.jammed-friends", null, town.LabelCap + ", " + hours + " h, " + bandList, "wrote");
    }

    /// <summary>The town a letter of this kind came from, while it stands, is not hostile and still talks.</summary>
    public static Settlement? TownOf(PhobosMessage letter)
    {
        if (letter.kind != JammedFriendsDefOf.PhobosRadio_JammedFriends) return null;
        int id = MailFactsRule.Numbers(letter.data, FactTown).FirstOrDefault();
        return Find.WorldObjects.Settlements.Find(town => town.ID == id) is { Destroyed: false, Faction: { IsPlayer: false } faction } found
            && !faction.HostileTo(Faction.OfPlayer) && FactionDoctors.Talks(faction) ? found : null;
    }

    // ---- We will stop ----

    /// <summary>Why the colony cannot promise quiet to this faction now (one promise of quiet is open already), or null.</summary>
    public static string? StopRefusal(Faction faction) =>
        MailPromises.All.Any(promise => promise.Open && promise.def == JammedFriendsDefOf.PhobosRadio_PromiseQuiet && promise.to is Settlement { Faction: var f } && f == faction)
            ? "PhobosRadioJammedFriends_StopOpen".Translate(faction.Name.Named("FACTION")).Resolve() : null;

    /// <summary>The promise's words in the list of promises.</summary>
    public static string StopWhat(Faction faction) => "PhobosRadioJammedFriends_StopWhat".Translate(faction.Name.Named("FACTION")).Resolve();

    /// <summary>
    /// Once an in-game hour, after the drowned towns are counted: an open promise of quiet whose faction was drowned is marked broken in spirit (its day then breaks it); one
    /// that has ended is settled once with the faction's goodwill.
    /// </summary>
    internal static void Hourly(HashSet<Faction> drownedNow)
    {
        foreach (MailPromise promise in MailPromises.All)
        {
            if (promise.def != JammedFriendsDefOf.PhobosRadio_PromiseQuiet || promise.to is not Settlement { Faction: { IsPlayer: false } faction } town) continue;
            if (promise.Open)
            {
                if (drownedNow.Contains(faction) && MailFactsRule.Get(promise.data, FactDrowned).Count == 0)
                {
                    promise.data = MailFactsRule.Set(promise.data, FactDrowned, new[] { "yes" });
                    if (Seen.Wants("radio.jammed-friends", null, "drowned-again")) Seen.Note("radio.jammed-friends", null, town.LabelCap, "drowned-again");
                }
                continue;
            }
            if (MailFactsRule.Get(promise.data, FactSettled).Count > 0) continue;
            promise.data = MailFactsRule.Set(promise.data, FactSettled, new[] { "yes" });
            int goodwill = promise.state == MailPromiseState.Kept ? KeptGoodwill : promise.state == MailPromiseState.Broken ? -BrokenGoodwill : 0;
            if (goodwill == 0 || faction.HostileTo(Faction.OfPlayer)) continue;
            faction.TryAffectGoodwillWith(Faction.OfPlayer, goodwill, canSendMessage: true, canSendHostilityLetter: true);
            if (promise.letter > 0 && PhobosMail.WithId(promise.letter) is { } letter)
                PhobosMail.AddResult(letter, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Goodwill, goodwill, faction.Name, town));
            string variant = promise.state == MailPromiseState.Kept ? "stop-kept" : "stop-broken";
            if (Seen.Wants("radio.jammed-friends", null, variant)) Seen.Note("radio.jammed-friends", null, town.LabelCap, variant);
        }
    }

    /// <summary>Whether a promise of quiet has held: its days are over and the faction's towns were never drowned in them.</summary>
    public static bool Held(MailPromise promise) => promise.DaysLeft <= 0f && MailFactsRule.Get(promise.data, FactDrowned).Count == 0;

    // ---- This is whom we jam, and why ----

    /// <summary>Whoever at the home talks best, or null where nobody can.</summary>
    public static Pawn? Talker(Map home) => MailAnswers.BestAt(home, SkillDefOf.Social);

    public static double ChanceFor(Pawn talker, Faction faction) =>
        JammedFriendsRule.Chance(talker.skills?.GetSkill(SkillDefOf.Social).Level ?? 0, faction.PlayerRelationKind == FactionRelationKind.Ally);

    public static string? ExplainRefusal(PhobosMessage letter, Map home) =>
        MailAnswers.Done(letter, DoneExplained) ? "PhobosRadioReply_AlreadySent".Translate().Resolve()
        : Talker(home) == null ? "PhobosRadioJammedFriends_NoTalker".Translate(home.Parent.LabelCap.Named("HOME")).Resolve() : null;

    /// <summary>The best talker explains: accepted, the faction bears the noise for <see cref="BearDays"/> days; not, the letter says so.</summary>
    public static void Explain(PhobosMessage letter, Map home, Settlement town)
    {
        if (ExplainRefusal(letter, home) != null || Talker(home) is not { } talker) return;
        MailAnswers.MarkDone(letter, DoneExplained);
        Faction faction = town.Faction;
        bool accepted = Rand.Chance((float)ChanceFor(talker, faction));
        if (accepted) GameComponent_PhobosJammedAllies.Current?.Bear(faction, BearDays);
        PhobosMail.AddResult(letter, new MailResult(accepted ? JammedFriendsDefOf.PhobosRadioResult_Bears : JammedFriendsDefOf.PhobosRadioResult_NotPersuaded, 0f,
            "PhobosRadioJammedFriends_ExplainedBy".Translate(faction.Name.Named("FACTION"), talker.LabelShort.Named("TALKER")).Resolve(), town, 0, accepted ? BearDays : 0f));
        TownPost.Exchanged(town, letter);
        string variant = accepted ? "accepted" : "not-persuaded";
        if (Seen.Wants("radio.jammed-friends", talker, variant)) Seen.Note("radio.jammed-friends", talker, town.LabelCap, variant);
    }

    // ---- Take this place in the band ----

    /// <summary>
    /// The place nearest the town's own that none of the colony's sending jammers drowns on any band they drown it on, or -1: a barrage or band jammer leaves no gap on its
    /// bands; a spot jammer leaves the places its slice does not reach.
    /// </summary>
    public static int Gap(Settlement town)
    {
        // An open letter asks each frame: the answer is kept for a town for GapKeptTicks.
        int now = Find.TickManager.TicksGame;
        if (gapTown == town.ID && now - gapAt < GapKeptTicks && gapVersion == Jammers.Version) return gapStep;
        gapTown = town.ID;
        gapAt = now;
        gapVersion = Jammers.Version;
        return gapStep = FindGap(town);
    }

    const int GapKeptTicks = GenTicks.TickRareInterval;
    static int gapTown = -1, gapAt, gapVersion, gapStep = -1;

    static int FindGap(Settlement town)
    {
        List<CompJammer> sending = Jammers.All.Where(static jammer => jammer.Live && jammer.parent.Faction == Faction.OfPlayer).ToList();
        if (sending.Count == 0 || GameComponent_PhobosJammedAllies.Drowned(sending).FirstOrDefault(drowned => drowned.Town == town) is not { Town: not null } found) return -1;
        foreach (BandDef band in found.Bands)
            if (sending.Any(jammer => !jammer.Spot && Jammers.Covered(jammer).Contains(band))) return -1;
        int count = BandPlaces.Count;
        return JammedFriendsRule.NearestClear(BandPlaces.StepOfTown(town), count, step =>
        {
            BandPlace place = BandPlace.At(BandPlace.FractionOf(step, count), 1);
            return !found.Bands.Any(band => sending.Any(jammer => Jammers.SpotReaches(jammer, band, place)));
        });
    }

    public static string? MoveRefusal(PhobosMessage letter, Settlement town) =>
        MailAnswers.Done(letter, DoneMoved) ? "PhobosRadioReply_AlreadySent".Translate().Resolve()
        : Gap(town) < 0 ? "PhobosRadioJammedFriends_NoGap".Translate(town.LabelCap.Named("TOWN")).Resolve() : null;

    /// <summary>Where a place sits, in words: each band the town is drowned on, at that place.</summary>
    public static string PlaceText(Settlement town, int step) =>
        (SettlementRadios.EndOf(town)?.End.Bands ?? Enumerable.Empty<BandDef>()).Select(band => BandPlaces.FrequencyText(BandPlaces.MHzAt(band, step)) + " (" + band.label + ")")
        .ToCommaList(useAnd: true);

    /// <summary>The town moves its radios to the clear place, for good, and thinks better of the colony for the help.</summary>
    public static void Move(PhobosMessage letter, Settlement town)
    {
        if (MoveRefusal(letter, town) != null) return;
        int step = Gap(town);
        MailAnswers.MarkDone(letter, DoneMoved);
        gapTown = -1;
        GameComponent_PhobosJammedAllies.Current?.MoveTown(town, step);
        town.Faction.TryAffectGoodwillWith(Faction.OfPlayer, MovedGoodwill, canSendMessage: false, canSendHostilityLetter: false);
        PhobosMail.AddResult(letter, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Goodwill, MovedGoodwill, town.Faction.Name, town));
        TownPost.Exchanged(town, letter);
        if (Seen.Wants("radio.jammed-friends", null, "moved")) Seen.Note("radio.jammed-friends", null, town.LabelCap + " to place " + step, "moved");
    }
}

/// <summary>A promise of quiet on a faction's radios: kept once its days are over without a drowned hour.</summary>
public sealed class RadioPromiseQuiet : PhobosMailPromiseWorker
{
    public override bool Kept(MailPromise promise) => JammedFriends.Held(promise);
}

[DefOf]
public static class JammedFriendsDefOf
{
    public static PhobosMailKindDef PhobosRadio_JammedFriends = null!;
    public static PhobosMailPromiseDef PhobosRadio_PromiseQuiet = null!;
    public static PhobosMailResultDef PhobosRadioResult_Bears = null!;
    public static PhobosMailResultDef PhobosRadioResult_NotPersuaded = null!;

    static JammedFriendsDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(JammedFriendsDefOf));
}
