using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Correspondence;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Letters that come to something long after (Radio 0.588.0; docs/development/research-letters-and-payback.md, slice rw-s4: RW39 to RW41). A letter's Def may name a <see cref="WorldFactDef"/>: when
/// nothing more comes of it by itself it is not over, but waits until that is so, however long it takes. <b>Nothing is drawn for</b>, and some never come true. What comes of it says which letter it
/// goes back to and when that came, and the old letter gains a dot that says what came of it. At most <see cref="LongAffairRule.Most"/> wait for one home.
/// <para>Cost: once a day one question for each that waits (at most 24 a home) and one for each researcher the colony has finished a project with; and the same at once for those that wait for
/// what has just happened. With none waiting, nothing.</para>
/// </summary>
public static class LongAffairs
{
    static long Now => Find.TickManager.TicksAbs;

    /// <summary>The day of the last look. Never saved: a look more after loading does no harm.</summary>
    static long lookedOn = -1;

    internal static void Clear() => lookedOn = -1;

    /// <summary>All that wait now, for a home or for every home.</summary>
    public static IEnumerable<WorldAffair> Waiting(MapParent? home = null) => WorldPost.Affairs.Where(affair => affair.stage == LongStage.Waits && (home == null || affair.home == home));

    static bool CanBe(WorldAffair affair) => affair.def is { waitsFor: { } fact } def && OthersCode.Ask(def, () => def.Worker.StillWaits(affair), false) && OthersCode.Ask(fact, () => fact.Worker.CanBe(affair), false);

    /// <summary>Nothing more comes of a matter by itself: whether it now waits for something to come true, where it would have been over.</summary>
    internal static bool Waits(WorldAffair affair)
    {
        if (affair.stage != LongStage.None || affair.def is not { waitsFor: not null } def || !OthersCode.Ask(def, () => def.Worker.MayWait(affair), false) || !MakesRoom(affair)) return false;
        (affair.stage, affair.waitsSince) = (LongStage.Waits, Now);
        // Where it came from, as the town may be gone by the time that matters.
        if (!affair.tile.Valid && affair.town is { } town) affair.tile = town.Tile;
        return true;
    }

    /// <summary>With as many waiting as may, the oldest that can't come true any more makes way; with none of those, the new one is let go.</summary>
    static bool MakesRoom(WorldAffair affair)
    {
        List<LongWait> waiting = Waiting(affair.home).Select(static each => new LongWait(each.id, each.waitsSince, CanBe(each))).ToList();
        if (LongAffairRule.MakesWay(waiting) is not { } goes) return true;
        if (WorldPost.WithId(goes) is not { } old) return false;
        Quiet(old);
        return true;
    }

    // ---- Once a day, and at once ----

    internal static void Daily()
    {
        long day = Now / GenDate.TicksPerDay;
        if (day == lookedOn) return;
        lookedOn = day;
        foreach (WorldAffair affair in Waiting().ToList()) Look(affair);
        SealedEnvelopes.Daily();
    }

    /// <summary>Something has happened: whatever waits for that is looked at now. Open to other mods, for a fact of their own.</summary>
    public static void Look(WorldFactDef fact)
    {
        foreach (WorldAffair affair in Waiting().Where(affair => affair.def!.waitsFor == fact).ToList()) Look(affair);
    }

    static void Look(WorldAffair affair)
    {
        // A Def that no longer says what it waits for: a mod has changed.
        if (affair.def is not { waitsFor: { } fact })
        {
            Quiet(affair);
            return;
        }
        if (OthersCode.Ask(affair.def, () => affair.def.Worker.StillWaits(affair), false) && OthersCode.Ask(fact, () => fact.Worker.Check(affair), false)) IsSo(affair);
        else if (!CanBe(affair)) Quiet(affair);
    }

    static void IsSo(WorldAffair affair)
    {
        (affair.stage, affair.trueAt) = (LongStage.True, Now);
        Comes(affair);
    }

    /// <summary>What it waited for is so: what comes of it is written, now or at a later hour.</summary>
    internal static void Comes(WorldAffair affair)
    {
        WorldLetterDef def = affair.def!;
        if (!OthersCode.Ask(def, () => def.Worker.ComesTrue(affair), false))
        {
            // Nobody could write it for a month.
            if (Now - affair.trueAt > WorldPost.LostDays * GenDate.TicksPerDay) Quiet(affair);
            return;
        }
        affair.stage = LongStage.Over;
        if (affair.came && !def.Worker.Keeps(affair)) WorldPost.Close(affair);
    }

    /// <summary>Nothing will ever come of it: that is said under its letter and in the radio log, and nowhere else.</summary>
    static void Quiet(WorldAffair affair)
    {
        if (affair.firstSubject.Length > 0)
        {
            string text = "PhobosRadioLong_Over".Translate(affair.firstSubject.Named("SUBJECT"), affair.writer.Named("WRITER")).Resolve();
            WorldPost.Note(affair, text);
            RadioLog.Add(RadioLogKind.Diplomacy, text);
        }
        if (Seen.Wants("radio.long-affair-over", null, affair.def?.defName)) Seen.Note("radio.long-affair-over", null, affair.writer + ", " + affair.townName, affair.def?.defName);
        WorldPost.Close(affair);
    }

    // ---- What comes of it ----

    /// <summary>
    /// Has another letter written because of this one: from a town, or from any that can. It knows what it came of (<see cref="WorldAffair.before"/>) and says so when it comes. Nobody here has asked
    /// for it, so it waits for room (RW28). False where there is none, or nothing takes it home now.
    /// </summary>
    public static bool Writes(WorldAffair affair, WorldLetterDef then, Settlement? from = null) =>
        SatelliteMail.HomeOf(affair.home) is { } home && MailBudget.Room(home.Parent) && WorldPost.WriteOf(then, home, null, affair.say.GetValueOrDefault("word", ""), null, null, from, affair);

    /// <summary>"This goes back to 'A matter of great confidence', which came on 5th of Aprimay, 5501."</summary>
    internal static string GoesBack(WorldAffair affair) =>
        affair.firstSubject.Length == 0 ? "" : "PhobosRadioLong_GoesBack".Translate(affair.firstSubject.Named("SUBJECT"), DayOf(affair.firstAt, affair.home).Named("DAY")).Resolve();

    internal static string DayOf(long at, WorldObject? where) => GenDate.DateFullStringAt(at, where is { Tile: { Valid: true } tile } ? Find.WorldGrid.LongLatOf(tile) : default);

    /// <summary>A letter has come: where it is what came of an older one, both say so.</summary>
    internal static void Told(WorldAffair affair, PhobosMessage message)
    {
        // Its own first letter, or one in the ordinary course of things; and what is written after the one that says it needn't say it again.
        bool own = affair.firstData.StartsWith(affair.id + ":");
        if (own ? affair.stage != LongStage.Over || affair.firstData == message.data : affair.letters > 1) return;
        string back = OthersCode.Ask(affair.def!, () => affair.def!.Worker.GoesBack(affair), "");
        if (back.Length > 0) message.note = message.note.Length == 0 ? back : message.note + "\n\n" + back;
        Dot(affair, message.subject + ", " + message.from);
        if (Seen.Wants("radio.long-affair", null, affair.def!.defName))
            Seen.Note("radio.long-affair", null, message.from + ", " + message.subject + ": " + back, affair.def.defName,
                new[] { new KeyValuePair<string, double>("days", (Now - affair.firstAt) / (double)GenDate.TicksPerDay) });
    }

    /// <summary>The first letter gains its dot, with what came of it.</summary>
    internal static void Dot(WorldAffair affair, string what)
    {
        if (WorldPost.LetterOf(affair.firstData) is { } first) PhobosMail.AddResult(first, new MailResult(LongDefOf.PhobosRadioResult_Later, 0f, what));
    }

    // ---- Testing ----

    /// <summary>What waits, in words, for the log.</summary>
    internal static string Report() => string.Join("\n", Waiting().Select(static affair =>
        $"  {affair.def!.defName}, {affair.writer} of {affair.townName}: waits for {affair.def.waitsFor!.label} since {affair.WaitedDays:0.#} days" + (CanBe(affair) ? "" : ", which can't be any more")));

    /// <summary>For testing: whatever waits comes true now. What it was, in words.</summary>
    internal static string ComeDue()
    {
        string was = Report();
        foreach (WorldAffair affair in Waiting().ToList())
        {
            affair.waitsSince = Math.Min(affair.waitsSince, Now - LongAffairRule.VictimLeastDays * GenDate.TicksPerDay);
            affair.def!.waitsFor!.Worker.Make(affair);
            IsSo(affair);
        }
        return was.Length == 0 ? "  nothing waits" : was;
    }
}

/// <summary>
/// The sealed envelope (Radio 0.588.0, RW43): a researcher whose town is having a hard time leaves one with the colony they have finished work with, "open it if we go quiet". Once for each, and only
/// where there is reason to fear for them. When their town really falls it tells where they would go and holds the work they had not finished; opened before, they know, and think less of the colony.
/// <para>After the sealed notes the Paris academy of sciences has kept for their writers since 1735 (S8 in the design record). [Every figure is authored.]</para>
/// </summary>
public static class SealedEnvelopes
{
    internal static void Daily()
    {
        if (!JointResearch.On) return;
        foreach (JointPartner partner in JointResearch.Partners)
        {
            if (partner is not { envelope: false, finished: > 0, town: { Destroyed: false } town } || partner.HomeMap is not { } home || !MailBudget.Room(home.Parent) || !WorldPost.FactsOf(town, home.Tile).Hard
                || !WorldPost.WriteFrom(LongDefOf.PhobosRadio_SealedEnvelope, home, town)) continue;
            partner.envelope = true;
            return;
        }
    }

    /// <summary>For testing: one of the colony's partners in research leaves one now, whatever times their town has. Which, in words.</summary>
    internal static string Now()
    {
        foreach (JointPartner partner in JointResearch.Partners)
        {
            if (partner is not { town: { Destroyed: false } town } || partner.HomeMap is not { } home) continue;
            partner.finished = System.Math.Max(1, partner.finished);
            if (WorldPost.WriteFrom(LongDefOf.PhobosRadio_SealedEnvelope, home, town)) return partner.researcher + " of " + partner.townName + " has sent an envelope";
        }
        return "no researcher the colony works with could send one";
    }

    /// <summary>A researcher's town has fallen: whoever has their envelope can open it now, and all that was between them and the colony is kept in it. What to tell of that, or "".</summary>
    internal static string Fell(JointPartner partner)
    {
        if (LongAffairs.Waiting().FirstOrDefault(affair => affair.def!.Worker is WorldLetterEnvelope && affair.about == partner.id) is not { } affair) return "";
        double least = partner.project is { } project ? JointResearch.LeastWork(project, JointResearch.UsualWay(partner.town)) : 0.0;
        partner.held = (float)LongAffairRule.Unfinished(partner.round is { stage: JointRoundStage.Away } round ? round.work : 0.0, least, JointWorkRule.Share(partner.Trust, JointResearch.Figures), partner.held);
        // Their town may be gone from the game, which could not find it again.
        (partner.round, partner.ask, partner.met, partner.lastWord, partner.town) = (null, null, null, null, null);
        affair.partner = partner;
        return " " + "PhobosRadioLong_EnvelopeNow".Translate(partner.researcher.Named("RESEARCHER")).Resolve();
    }
}

/// <summary>What is in it is written when it is sealed, and read when it is opened.</summary>
public class WorldLetterEnvelope : WorldLetterWorker
{
    /// <summary>What it costs with their people to have opened it before there was a reason to [authored].</summary>
    const int Opened = -8;

    public override bool Minds => false;

    public override bool Begin(WorldAffair affair)
    {
        if (affair.town is not { } town || JointResearch.PartnerOf(town) is not { finished: > 0 } partner || (partner.project ?? partner.lastAbout) is not { } work || Refuge(town.Tile, town, town.Faction) is not { } refuge) return false;
        (affair.other, affair.about, affair.writer) = (refuge, partner.id, partner.researcher);
        Say(affair, "refuge", refuge.Label);
        Say(affair, "work", work.label);
        affair.inside = WorldPost.Words(affair, "r_inside");
        return affair.inside.Length > 0;
    }

    /// <summary>Where they would go: the nearest town whose people work with the colony too.</summary>
    static Settlement? Refuge(PlanetTile from, Settlement? not = null, Faction? theirs = null) => Find.WorldObjects.Settlements.Where(other => other != not && Takes(other, theirs) && WorldPlaces.SameLayer(other.Tile, from))
        .OrderBy(other => WorldPlaces.TilesApart(other.Tile, from)).FirstOrDefault();

    static bool Takes(Settlement other, Faction? theirs) => other is { Destroyed: false, Faction: { IsPlayer: false } faction } && JointJourneys.Shares(faction) && (theirs == null || faction == theirs || !faction.HostileTo(theirs)) && MailPlaces.Passes(other);

    public override void Came(WorldAffair affair, PhobosMessage message, Map home)
    {
        message.pinned = true;
        message.note = "PhobosRadioLong_EnvelopeNote".Translate(affair.writer.Named("WRITER"), affair.townName.Named("TOWN")).Resolve();
    }

    // It is an envelope: it can be opened for as long as it is kept, whatever has happened, and is gone with its letter.
    public override bool Stands(WorldAffair affair) => affair.outcome.Length == 0;
    public override bool Keeps(WorldAffair affair) => affair is { outcome.Length: 0, stage: LongStage.Over } && WorldPost.LetterOf(affair) != null;
    public override bool StillWaits(WorldAffair affair) => WorldPost.LetterOf(affair) != null && (affair.partner != null || JointResearch.ById(affair.about) != null);

    public override bool ComesTrue(WorldAffair affair)
    {
        // Joint research finds within the hour that they are gone, and hands them over.
        if (affair.partner == null) return false;
        if (WorldPost.LetterOf(affair) is not { } letter) return true;
        string text = "PhobosRadioLong_EnvelopeOpenNow".Translate(affair.writer.Named("WRITER"), affair.townName.Named("TOWN"), LongAffairs.DayOf(affair.firstAt, affair.home).Named("DAY")).Resolve();
        WorldPost.Note(affair, text);
        LongAffairs.Dot(affair, "PhobosRadioLong_WentQuiet".Translate(affair.townName.Named("TOWN")).Resolve());
        Tell(text, affair.home is { } home ? home : LookTargets.Invalid, MessageTypeDefOf.NegativeEvent);
        if (Seen.Wants("radio.sealed-envelope", null, "due"))
            Seen.Note("radio.sealed-envelope", null, text, "due", new[] { new KeyValuePair<string, double>("days", affair.WaitedDays), new KeyValuePair<string, double>("points", affair.partner.held) });
        PhobosMail.SetRead(letter, false);
        return true;
    }

    public override IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home)
    {
        bool time = affair.stage == LongStage.Over;
        string tip = (time ? "PhobosRadioLong_OpenTip".Translate(affair.writer.Named("WRITER")) : "PhobosRadioLong_OpenEarlyTip".Translate(affair.writer.Named("WRITER"), Opened.ToStringWithSign().Named("GOODWILL"))).Resolve();
        yield return new MailAction("PhobosRadioLong_Open".Translate().Resolve(), () =>
        {
            if (time) Open(affair, message);
            else Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosRadioLong_OpenSure".Translate(affair.writer.Named("WRITER"), affair.townName.Named("TOWN")), () => Open(affair, message), destructive: true));
        }, null, tip);
    }

    void Open(WorldAffair affair, PhobosMessage message)
    {
        // The town may have fallen while the question was on the screen.
        if (affair.outcome.Length > 0 || affair.stage == LongStage.True) return;
        bool time = affair.stage == LongStage.Over;
        affair.outcome = time ? "opened" : "early";
        message.words += "\n\n" + affair.inside;
        string text = "", how = affair.outcome;
        WorldPost.Under(affair, () => text = time ? Found(affair, out how) : Early(affair));
        WorldPost.Note(affair, text);
        Tell(text, affair.other is { Destroyed: false } refuge && time ? refuge : LookTargets.Invalid, time ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NegativeEvent);
        if (Seen.Wants("radio.sealed-envelope", null, how))
            Seen.Note("radio.sealed-envelope", null, text, how, new[] { new KeyValuePair<string, double>("points", affair.partner?.held ?? 0), new KeyValuePair<string, double>("trust", (affair.partner ?? JointResearch.ById(affair.about))?.Trust ?? 0) });
        WorldPost.Close(affair);
    }

    static string Early(WorldAffair affair)
    {
        if (JointResearch.ById(affair.about) is { } partner) partner.sent = (float)LongAffairRule.AfterOpened(partner.sent, JointResearch.Figures.trustProjects);
        WorldPost.Goodwill(affair.town?.Faction, Opened);
        return "PhobosRadioLong_OpenedEarly".Translate(affair.writer.Named("WRITER"), affair.townName.Named("TOWN")).Resolve();
    }

    /// <summary>They are found: at the town they named, or another near it where that is gone too; with nobody anywhere, what they left is all there is.</summary>
    static string Found(WorldAffair affair, out string how)
    {
        how = "opened";
        JointPartner partner = affair.partner!;
        NamedArgument who = partner.researcher.Named("RESEARCHER"), points = partner.held.ToString("N0").Named("POINTS");
        if ((affair.other is { } named && Takes(named, null) ? named : affair.home is { } home ? Refuge(home.Tile) : null) is { } refuge)
        {
            JointPartner there = JointResearch.Return(partner, refuge);
            NamedArgument town = refuge.LabelCap.Named("TOWN");
            return there == partner ? "PhobosRadioLong_Found".Translate(who, town, points).Resolve() : "PhobosRadioLong_FoundWith".Translate(who, town, points, there.researcher.Named("OTHER")).Resolve();
        }
        how = "alone";
        return JointResearch.LastWork(partner) is { } project ? "PhobosRadioLong_FoundWork".Translate(who, project.label.Named("PROJECT"), points).Resolve() : "PhobosRadioLong_FoundNobody".Translate(who).Resolve();
    }
}

/// <summary>
/// The next one the swindler wrote to (Radio 0.588.0, RW48): a town near where the letters are posted, that was doing well and had as much put by, has really paid. They found the colony's name on a list, and
/// know where the letters come from. After the Spanish Prisoner letters, whose writers kept such lists (S10 in the design record).
/// </summary>
public class WorldLetterFellow : WorldLetterWorker
{
    public override bool Minds => false;
    public override bool Asks(WorldAffair affair) => base.Asks(affair) && affair.outcome.Length == 0;

    public override bool Begin(WorldAffair affair)
    {
        if (affair.before is not { paid: > 0 } swindle) return false;
        // Where the letters were posted, and what the colony lost: that is what is looked for.
        (affair.other, affair.silver, affair.topic) = (swindle.town, swindle.paid, swindle.topic);
        Say(affair, "swindler", swindle.writer);
        Say(affair, "silver", swindle.paid.ToString());
        Say(affair, "post", swindle.townName);
        return true;
    }

    /// <summary>Why nobody at the town where the letters are posted could take them, or null.</summary>
    static string? WatchRefusal(WorldAffair affair, Map home)
    {
        if (affair.other is not { Destroyed: false, Faction: { } faction } post) return "PhobosRadioLong_PostGone".Translate((affair.say.GetValueOrDefault("post") ?? "?").Named("TOWN")).Resolve();
        if (!JointJourneys.Shares(faction)) return "PhobosRadioLong_PostHostile".Translate(post.LabelCap.Named("TOWN")).Resolve();
        return Watch(post, home) ? null : "PhobosRadioLong_NoWatch".Translate(post.LabelCap.Named("TOWN")).Resolve();
    }

    static bool Watch(Settlement post, Map home)
    {
        TownFacts facts = WorldPost.FactsOf(post, home.Tile);
        return LongAffairRule.HasWatch(facts.Size, facts.Hard);
    }

    public override IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home)
    {
        string post = affair.say.GetValueOrDefault("post") ?? "?";
        MailAction taken = Choice(affair, home, "PhobosRadioLong_Watch".Translate(post.Named("TOWN")).Resolve(), "watch",
            "PhobosRadioLong_WatchTip".Translate(post.Named("TOWN"), LongAffairRule.Found(affair.silver).Named("SILVER"), Def.goodwill.ToStringWithSign().Named("GOODWILL"), (affair.town?.Faction?.Name ?? "?").Named("FACTION")).Resolve(), affair.other ?? affair.town);
        yield return WatchRefusal(affair, home) is { } refusal ? taken with { Refusal = refusal } : taken;
        yield return Choice(affair, home, "PhobosRadioLong_Where".Translate().Resolve(), "where", "PhobosRadioLong_WhereTip".Translate(affair.writer.Named("WRITER")).Resolve());
    }

    public override void Answered(WorldAffair affair, string answer)
    {
        affair.outcome = answer == "where" ? "where" : affair.HomeMap is { } home && WatchRefusal(affair, home) == null ? "taken" : "away";
        if (affair.outcome == "taken") WorldPost.Goodwill(affair.town?.Faction, Def.goodwill);
        Then(affair);
    }

    public override void Due(WorldAffair affair)
    {
        switch (affair.outcome)
        {
            case "taken": WorldPost.WriteAgain(affair, "r_takensubject", "r_taken"); break;
            case "where": WorldPost.WriteAgain(affair, "r_wheresubject", "r_where"); break;
            default: WorldPost.WriteAgain(affair, "r_awaysubject", "r_away"); break;
        }
    }

    public override void Came(WorldAffair affair, PhobosMessage message, Map home)
    {
        switch (affair.outcome)
        {
            case "taken":
                int silver = LongAffairRule.Found(affair.silver);
                message.thing = WorldPost.Bring(home, ThingDefOf.Silver, silver);
                message.note = "PhobosRadioLong_Taken".Translate(silver.Named("SILVER"), affair.silver.Named("PAID")).Resolve();
                WorldPost.Everybody(home, Def.gladThought);
                if (Seen.Wants("radio.swindler", null, "taken")) Seen.Note("radio.swindler", null, affair.say.GetValueOrDefault("swindler") + ", " + affair.other?.LabelCap, "taken", new[] { new KeyValuePair<string, double>("silver", silver), new KeyValuePair<string, double>("lost", affair.silver) });
                break;
            case "where":
                string from = "PhobosRadioLong_CampFrom".Translate(affair.townName.Named("TOWN")).Resolve();
                if (affair.town is { } town && TownLeads.MakeOf(Def.leads, home, town, from) is { } quest)
                {
                    message.note = "PhobosRadioWorldPost_MapTrue".Translate(quest.name.Named("QUEST")).Resolve();
                    if (!quest.hidden && quest.root is { sendAvailableLetter: true }) QuestUtility.SendLetterQuestAvailable(quest, from);
                    if (Seen.Wants("radio.swindler", null, "camp")) Seen.Note("radio.swindler", null, quest.root?.defName + ", " + affair.townName, "camp");
                }
                else message.note = "PhobosRadioLong_CampGone".Translate().Resolve();
                break;
        }
    }
}

[DefOf]
public static class LongDefOf
{
    public static WorldFactDef PhobosRadio_FactTownFell = null!;
    public static WorldFactDef PhobosRadio_FactLeads = null!;
    public static WorldLetterDef PhobosRadio_SealedEnvelope = null!;
    public static WorldLetterDef PhobosRadio_FriendLeads = null!;
    public static PhobosMailResultDef PhobosRadioResult_Later = null!;

    static LongDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(LongDefOf));
}
