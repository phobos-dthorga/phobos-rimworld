using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What a letter of the world's means (Radio 0.196.0; docs/development/radio-mail.md, slice 5): what its words are told, what can be answered, and what comes of it. On its own,
/// one that says something and asks nothing. One object for each Def, so what is under way is in the <see cref="WorldAffair"/>, never here.
/// <para>Cost: run when a letter is written, comes or is answered; <see cref="Hour"/> once a game hour for each matter that is open.</para>
/// </summary>
public class WorldLetterWorker
{
    public WorldLetterDef Def { get; internal set; } = null!;

    protected static long Now => Find.TickManager.TicksAbs;

    /// <summary>Whether its last letter waits for something from the colony.</summary>
    public virtual bool Asks(WorldAffair affair) => Def.answerDays > 0f;
    /// <summary>Whether its town remembers that it was never answered.</summary>
    public virtual bool Minds => Def.from != WorldWriter.Stranger;

    /// <summary>Whether something can still be done about it while an answer is under way (Radio 0.197.0).</summary>
    public virtual bool Stands(WorldAffair affair) => false;
    /// <summary>Where its letters are really handed in: where they say they are from, for all but a false one.</summary>
    public virtual Settlement? HandedInAt(WorldAffair affair) => affair.town;

    /// <summary>Settles what it is about, and tells its words. False where there is no reason to write it.</summary>
    public virtual bool Begin(WorldAffair affair) => true;
    /// <summary>Changes how its letter looks: whom it is from.</summary>
    public virtual void Dress(WorldAffair affair, PhobosMessage message) { }
    /// <summary>One of its letters has come, and is about to be read.</summary>
    public virtual void Came(WorldAffair affair, PhobosMessage message, Map home) { }
    public virtual void Hour(WorldAffair affair) { }
    /// <summary>What its town wrote besides (<see cref="WorldPost.Aside"/>) has come, and is about to be read.</summary>
    public virtual void AsideCame(WorldAffair affair, PhobosMessage message) { }
    public virtual IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home) => Enumerable.Empty<MailAction>();
    /// <summary>Nothing more comes of it, or its letter was thrown away unread: whatever it put on the map goes.</summary>
    public virtual void Over(WorldAffair affair) { }
    /// <summary>The colony's answer is there.</summary>
    public virtual void Answered(WorldAffair affair, string answer) { }
    /// <summary>The time has come for what was to come of it.</summary>
    public virtual void Due(WorldAffair affair) { }
    /// <summary>Nobody has answered in time.</summary>
    public virtual void Lapsed(WorldAffair affair) { }

    // ---- What waits for something to come true (Radio 0.588.0, RW39), for a Def with a waitsFor ----

    /// <summary>Nothing comes by itself any more, but it is not over: something of its own can still be done about its letter.</summary>
    public virtual bool Keeps(WorldAffair affair) => false;
    /// <summary>Whether it now begins to wait. Asked once, when nothing more comes of it by itself.</summary>
    public virtual bool MayWait(WorldAffair affair) => true;
    /// <summary>Whether there is still a reason to, whatever the fact's own worker says. Asked once a day.</summary>
    public virtual bool StillWaits(WorldAffair affair) => true;
    /// <summary>Who writes what comes of it: a town, or null for any that can.</summary>
    public virtual Settlement? WritesFrom(WorldAffair affair) => affair.town is { Destroyed: false } town ? town : null;
    /// <summary>
    /// What it waited for is so. On its own it has the Def's thenWrites written, or else its own words from r_latersubject and r_later, and where there is no room or no way for it now it is asked again
    /// an hour later. True once it is done.
    /// </summary>
    public virtual bool ComesTrue(WorldAffair affair) => Def.thenWrites is { } then ? LongAffairs.Writes(affair, then, WritesFrom(affair)) : WorldPost.WriteAgain(affair, "r_latersubject", "r_later");
    /// <summary>What a letter says of the one it goes back to.</summary>
    public virtual string GoesBack(WorldAffair affair) => LongAffairs.GoesBack(affair);

    protected static void Say(WorldAffair affair, string name, string? text)
    {
        if (!text.NullOrEmpty()) affair.say[name] = text!;
    }

    /// <summary>Something comes of it after a while.</summary>
    protected void Then(WorldAffair affair) => affair.dueAt = Now + (long)(Def.thenDays.RandomInRange * GenDate.TicksPerDay);

    protected static MailAction Choice(WorldAffair affair, Map home, string label, string answer, string tip, Settlement? to = null, int silver = 0) =>
        new(label, () => WorldPost.Answer(affair, answer, to, silver), WorldPost.AnswerRefusal(home, to ?? affair.town) ?? (silver > 0 ? RadioParley.Silver(home, silver) : null), tip);

    protected static void Tell(string text, LookTargets look, MessageTypeDef type)
    {
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        Messages.Message(text, look, type, historical: false);
    }

    protected static string GoodwillText(WorldAffair affair, int goodwill) =>
        "PhobosRadioWorldPost_GoodwillTip".Translate((affair.town?.Faction?.Name ?? "?").Named("FACTION"), goodwill.ToStringWithSign().Named("GOODWILL")).Resolve();
}

// ---- Towns (ML29) ----

/// <summary>Everyday news from a town: a wedding, a birth, a harvest. [Authored: towns have no days of their own in the game.]</summary>
public class WorldLetterNews : WorldLetterWorker
{
    public override bool Begin(WorldAffair affair)
    {
        Say(affair, "who", WorldPost.NameFor(affair.town!.Faction));
        Say(affair, "whom", WorldPost.NameFor(affair.town.Faction));
        return true;
    }

    public override IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home)
    {
        yield return Choice(affair, home, "PhobosRadioWorldPost_Wishes".Translate().Resolve(), "wishes", GoodwillText(affair, Def.goodwill));
    }

    public override void Answered(WorldAffair affair, string answer) => WorldPost.Goodwill(affair.town?.Faction, Def.goodwill);
}

/// <summary>
/// Everyday news that is so (Radio 0.590.0, RW30): of what is true of their town now (<see cref="TownTruths"/>), the newest that the Def has lines for and that they have not just written about. With
/// nothing to tell, small talk: a topic no truth is about, which claims nothing.
/// </summary>
public class WorldLetterTrueNews : WorldLetterNews
{
    public override bool Begin(WorldAffair affair)
    {
        if (!base.Begin(affair)) return false;
        Settlement town = affair.town!;
        List<string> told = WorldPost.TopicsFrom(Def, town);
        List<string> small = Def.topics.Where(static topic => !TownTruths.Topics.Contains(topic)).ToList();
        TownTruth? news = new TownTruths().Of(town).FirstOrDefault(truth => Def.topics.Contains(truth.Topic) && !told.Contains(truth.Topic));
        if (news == null && small.Count == 0) return false;
        affair.topic = news?.Topic ?? small.Where(topic => !told.Contains(topic)).RandomElementWithFallback(small[0]);
        string? Of(string name) => news?.Say.GetValueOrDefault(name);
        Say(affair, "count", Of("count"));
        Say(affair, "other", Of("other"));
        Say(affair, "silver", Of("silver"));
        Say(affair, "share", Of("share"));
        Say(affair, "goods", Of("goods"));
        Say(affair, "weight", Of("weight"));
        Say(affair, "holder", Of("holder"));
        Say(affair, "story", Of("story"));
        if (Seen.Wants("radio.town-news", null, affair.topic))
            Seen.Note("radio.town-news", null, town.LabelCap + ": " + affair.topic, affair.topic,
                new[] { new KeyValuePair<string, double>("true", news != null ? 1 : 0), new KeyValuePair<string, double>("days", news?.Days ?? 0) });
        return true;
    }
}

/// <summary>Thanks for a favour the colony has really done their faction.</summary>
public class WorldLetterThanks : WorldLetterWorker { }

/// <summary>A home of the colony's has been raided, and a town asks whether anybody is left.</summary>
public class WorldLetterAlive : WorldLetterNews
{
    public override bool Begin(WorldAffair affair)
    {
        Say(affair, "enemy", affair.say.GetValueOrDefault("word"));
        return affair.say.ContainsKey("enemy");
    }

    public override IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home)
    {
        yield return Choice(affair, home, "PhobosRadioWorldPost_WeLive".Translate().Resolve(), "alive", GoodwillText(affair, Def.goodwill));
    }
}

/// <summary>Their faction really has another leader: the old one is dead, or gone.</summary>
public class WorldLetterLeader : WorldLetterNews
{
    public override bool Begin(WorldAffair affair)
    {
        Say(affair, "old", affair.say.GetValueOrDefault("word"));
        Say(affair, "leader", affair.town!.Faction?.leader?.LabelShort);
        return affair.say.ContainsKey("old") && affair.say.ContainsKey("leader");
    }
}

/// <summary>Somebody at a town asks for goods, which are handed over there by a caravan or reach it as a gift.</summary>
public abstract class WorldLetterAsks : WorldLetterWorker
{
    public override bool Asks(WorldAffair affair) => base.Asks(affair) && affair.outcome.Length == 0;

    /// <summary>Whether it still waits for them, whatever has been written since.</summary>
    public bool Wants(WorldAffair affair) => affair.came && affair.outcome.Length == 0 && affair.answer != "no" && (affair.until > Now || affair.answer.Length > 0);

    /// <summary>How many are still wanted (Radio 0.340.0: an order counts what came already).</summary>
    public virtual int Remaining(WorldAffair affair) => affair.count;
    /// <summary>Whether a caravan may hand over part of them (MD3's orders pay a part in part).</summary>
    public virtual bool TakesPart => false;

    /// <summary>A caravan offers them: whether anybody takes them.</summary>
    public virtual bool Takes(WorldAffair affair, Caravan caravan) => true;
    /// <summary>They are there; by no caravan for a gift.</summary>
    public abstract void Brought(WorldAffair affair, Caravan? caravan);

    public override bool Begin(WorldAffair affair)
    {
        if (affair.thing == null) return false;
        Say(affair, "goods", WorldPost.Amount(affair.thing, affair.count));
        Say(affair, "days", ((int)Def.answerDays).ToString());
        return true;
    }

    protected static MailAction Load(WorldAffair affair, Map home)
    {
        ThingDef thing = affair.thing!;
        int have = HomeReports.InStore(home, thing);
        return new MailAction("PhobosRadioWorldPost_Load".Translate().Resolve(), () => HomeReports.Load(home, affair.town!, thing, affair.count),
            have == 0 ? "PhobosRadioWorldPost_LoadNone".Translate(thing.label.Named("THING")).Resolve() : null,
            "PhobosRadioWorldPost_LoadTip".Translate(WorldPost.Amount(thing, affair.count).Named("GOODS"), affair.townName.Named("TOWN"), have.Named("HAVE")).Resolve());
    }

    protected static string LeftText(WorldAffair affair) => Math.Max(0, (int)(affair.until - Now)).ToStringTicksToPeriod();
}

/// <summary>A town needs something, and pays a little over its worth.</summary>
public class WorldLetterRequest : WorldLetterAsks
{
    /// <summary>What they pay a caravan, for the goods' worth [authored].</summary>
    const float Pays = 1.2f;

    static int PriceOf(WorldAffair affair) => WorldPostRule.Round(affair.thing!.BaseMarketValue * affair.count * Pays);

    public override bool Begin(WorldAffair affair)
    {
        if (affair.town!.Faction is not { } faction) return false;
        // Nobody asks for what their own people are far past, or have never seen.
        List<ThingDefCountRangeClass> fits = Def.things.Where(each => each.thingDef.techLevel == TechLevel.Undefined || each.thingDef.techLevel <= faction.def.techLevel).ToList();
        if (fits.Count == 0) return false;
        // Two in three ask for something the home has, as they have heard it has.
        List<ThingDefCountRangeClass> had = affair.HomeMap is { } home ? fits.Where(each => HomeReports.InStore(home, each.thingDef) > 0).ToList() : fits;
        ThingDefCountRangeClass thing = (had.Count > 0 && Rand.Chance(0.67f) ? had : fits).RandomElement();
        (affair.thing, affair.count) = (thing.thingDef, thing.countRange.RandomInRange);
        Say(affair, "price", PriceOf(affair).ToString());
        return base.Begin(affair);
    }

    public override void Came(WorldAffair affair, PhobosMessage message, Map home)
    {
        if (affair.outcome.Length == 0)
            message.note = "PhobosRadioWorldPost_RequestNote".Translate(affair.townName.Named("TOWN"), WorldPost.Amount(affair.thing, affair.count).Named("GOODS"), PriceOf(affair).Named("SILVER"), LeftText(affair).Named("TIME"), Def.goodwill.Named("GOODWILL")).Resolve();
    }

    public override IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home)
    {
        yield return Load(affair, home);
        yield return Choice(affair, home, "PhobosRadioWorldPost_CannotHelp".Translate().Resolve(), "no", "PhobosRadioWorldPost_CannotHelpTip".Translate().Resolve());
    }

    public override void Brought(WorldAffair affair, Caravan? caravan)
    {
        (affair.outcome, affair.until) = ("brought", 0);
        WorldPost.Goodwill(affair.town?.Faction, Def.goodwill);
        int price = PriceOf(affair);
        if (caravan != null)
        {
            Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
            silver.stackCount = price;
            CaravanInventoryUtility.GiveThing(caravan, silver);
        }
        string text = (caravan != null ? "PhobosRadioWorldPost_BroughtPaid" : "PhobosRadioWorldPost_BroughtGift").Translate(affair.townName.Named("TOWN"), WorldPost.Amount(affair.thing, affair.count).Named("GOODS"), price.Named("SILVER")).Resolve();
        WorldPost.Note(affair, text);
        Tell(text, caravan != null ? caravan : new LookTargets(affair.town), MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.world-goods", null, caravan != null ? "caravan" : "gift")) Seen.Note("radio.world-goods", null, text, caravan != null ? "caravan" : "gift");
        Then(affair);
    }

    public override void Due(WorldAffair affair) => WorldPost.WriteAgain(affair, "r_endsubject", "r_end");
}

/// <summary>A town asks the colony to a feast on a day. Whoever of the colony's is there then is their guest.</summary>
public class WorldLetterInvites : WorldLetterWorker
{
    /// <summary>How far ahead they ask, in days, and what it costs to be expected and not come [authored].</summary>
    protected virtual IntRange Ahead => new(11, 16);
    const int NotComing = -3;

    public override bool Asks(WorldAffair affair) => affair.outcome.Length == 0;

    public override bool Begin(WorldAffair affair)
    {
        affair.day = Now / GenDate.TicksPerDay * GenDate.TicksPerDay + Ahead.RandomInRange * GenDate.TicksPerDay;
        Say(affair, "day", DayOf(affair));
        return true;
    }

    static string DayOf(WorldAffair affair) => GenDate.DateFullStringAt(affair.day, Find.WorldGrid.LongLatOf(affair.town!.Tile));

    public override void Came(WorldAffair affair, PhobosMessage message, Map home)
    {
        long left = affair.day - Now;
        affair.until = affair.day;
        affair.dueAt = affair.day + GenDate.TicksPerDay;
        message.note = left <= 0 ? "PhobosRadioWorldPost_FeastLate".Translate().Resolve() : Note(affair, DayOf(affair), ((int)left).ToStringTicksToPeriod());
    }

    /// <summary>What the letter's note says of the day ahead, what is told when a caravan was there, and when nobody came (Radio 0.319.0: a funeral says its own).</summary>
    protected virtual string Note(WorldAffair affair, string day, string time) =>
        "PhobosRadioWorldPost_FeastNote".Translate(affair.townName.Named("TOWN"), day.Named("DAY"), time.Named("TIME"), Def.goodwill.Named("GOODWILL")).Resolve();

    protected virtual string Went(Caravan caravan, WorldAffair affair) => "PhobosRadioWorldPost_Feast".Translate(caravan.LabelCap.Named("CARAVAN"), affair.townName.Named("TOWN")).Resolve();

    protected virtual string Missed(WorldAffair affair) => "PhobosRadioWorldPost_FeastMissed".Translate(affair.townName.Named("TOWN")).Resolve();

    public override IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home)
    {
        yield return Choice(affair, home, "PhobosRadioWorldPost_WeCome".Translate().Resolve(), "yes", "PhobosRadioWorldPost_WeComeTip".Translate(NotComing.ToStringWithSign().Named("GOODWILL")).Resolve());
        yield return Choice(affair, home, "PhobosRadioWorldPost_WeStay".Translate().Resolve(), "no", "PhobosRadioWorldPost_WeStayTip".Translate().Resolve());
    }

    public override void Answered(WorldAffair affair, string answer)
    {
        if (answer == "no") affair.dueAt = 0;
        // Radio 0.319.0 (radio-mail-answers.md, MA56): "we come" is a promise in MA13's ledger, kept when a caravan of ours is there on the day.
        else if (answer == "yes") Invitations.Promise(affair);
    }

    public override void Hour(WorldAffair affair)
    {
        // From the evening before to the end of the day after.
        if (affair.outcome.Length > 0 || affair.answer == "no" || affair.dueAt == 0 || Now < affair.day - GenDate.TicksPerDay / 2 || affair.town is not { Destroyed: false } town || JointJourneys.Visit(town) is not { } visit) return;
        (affair.outcome, affair.until, affair.dueAt, affair.answerSent) = ("came", 0, 0, true);
        int guests = 0;
        foreach (Pawn pawn in visit.Caravan.PawnsListForReading)
        {
            if (!pawn.IsColonist || pawn.needs == null) continue;
            if (Def.gladThought != null) pawn.needs.mood?.thoughts?.memories?.TryGainMemory(Def.gladThought);
            pawn.needs.joy?.GainJoy(0.6f, JoyKindDefOf.Social);
            guests++;
        }
        WorldPost.Goodwill(town.Faction, Def.goodwill);
        string text = Went(visit.Caravan, affair);
        WorldPost.Note(affair, text);
        Tell(text, visit.Caravan, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.world-feast")) Seen.Note("radio.world-feast", null, text, null, new[] { new KeyValuePair<string, double>("guests", guests) });
    }

    public override void Due(WorldAffair affair)
    {
        if (affair is not { answer: "yes", answerSent: true }) return;
        WorldPost.Goodwill(affair.town?.Faction, NotComing);
        WorldPost.Note(affair, Missed(affair));
    }
}

/// <summary>Two real towns near each other have fallen out, and one asks what the colony thinks.</summary>
public class WorldLetterQuarrel : WorldLetterWorker
{
    const float NearTiles = 45f;
    /// <summary>What it does to goodwill [authored]: with whoever is backed, whoever is not, both at peace, and both when the talk was for nothing.</summary>
    const int Backed = 6, Slighted = -5, Peace = 4, ForNothing = -1;

    public override bool Asks(WorldAffair affair) => base.Asks(affair) && affair.outcome.Length == 0;

    public override bool Begin(WorldAffair affair)
    {
        Settlement town = affair.town!;
        affair.other = Find.WorldObjects.Settlements.Where(other => other.Faction is { } faction && faction != town.Faction && FactionDoctors.Talks(faction) && WorldPlaces.SameLayer(other.Tile, town.Tile)
            && WorldPlaces.TilesApart(other.Tile, town.Tile) <= NearTiles).RandomElementWithFallback();
        if (affair.other == null) return false;
        Say(affair, "other", affair.other.Label);
        return true;
    }

    public override IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home)
    {
        if (affair.other is not { Destroyed: false, Faction: { } faction } other || affair.town?.Faction is not { } theirs) yield break;
        yield return Choice(affair, home, "PhobosRadioWorldPost_Back".Translate(affair.townName.Named("TOWN")).Resolve(), "back",
            "PhobosRadioWorldPost_BackTip".Translate(theirs.Name.Named("FACTION"), Backed.ToStringWithSign().Named("GOODWILL"), faction.Name.Named("OTHER"), Slighted.ToStringWithSign().Named("LOSS")).Resolve());
        Pawn? speaker = Speaker(home);
        yield return Choice(affair, home, "PhobosRadioWorldPost_Peace".Translate().Resolve(), "peace",
            "PhobosRadioWorldPost_PeaceTip".Translate((speaker?.LabelShort ?? "?").Named("SPEAKER"), WorldPostRule.PeaceChance(Social(speaker)).ToString("P0").Named("CHANCE"), Peace.ToStringWithSign().Named("GOODWILL"),
                ForNothing.ToStringWithSign().Named("LOSS"), other.LabelCap.Named("OTHER")).Resolve());
        yield return Choice(affair, home, "PhobosRadioWorldPost_StayOut".Translate().Resolve(), "out", "PhobosRadioWorldPost_StayOutTip".Translate().Resolve());
    }

    static Pawn? Speaker(Map? home) => home?.mapPawns.FreeColonistsSpawned.Where(static pawn => !pawn.WorkTagIsDisabled(WorkTags.Social)).MaxByWithFallback(static pawn => Social(pawn));
    static int Social(Pawn? pawn) => pawn?.skills?.GetSkill(SkillDefOf.Social).Level ?? 0;

    public override void Answered(WorldAffair affair, string answer)
    {
        Faction? theirs = affair.town?.Faction, others = affair.other?.Faction;
        QuarrelEnd end = answer == "back" ? QuarrelEnd.Backed : answer == "out" ? QuarrelEnd.Out
            : Rand.Chance((float)WorldPostRule.PeaceChance(Social(Speaker(affair.HomeMap)))) ? QuarrelEnd.Peace : QuarrelEnd.Failed;
        affair.outcome = end.ToString();
        (int first, int second) = end switch
        {
            QuarrelEnd.Backed => (Backed, Slighted),
            QuarrelEnd.Peace => (Peace, Peace),
            QuarrelEnd.Failed => (ForNothing, ForNothing),
            _ => (0, 0),
        };
        WorldPost.Goodwill(theirs, first);
        WorldPost.Goodwill(others, second);
        Then(affair);
    }

    public override void Due(WorldAffair affair) => WorldPost.WriteAgain(affair, "r_endsubject", "r_end");
}

// ---- People the colony has met (ML30) ----

/// <summary>Somebody who was here once writes to say what became of them, and thanks whoever was good to them.</summary>
public class WorldLetterMet : WorldLetterWorker
{
    public override bool Begin(WorldAffair affair)
    {
        if (affair.pawn is not { Dead: false }) return false;
        Say(affair, "helper", affair.dear is { Dead: false } helper && helper.IsColonist ? helper.LabelShort : null);
        if (affair.thing != null) Say(affair, "goods", WorldPost.Amount(affair.thing, affair.count));
        return true;
    }

    public override void Came(WorldAffair affair, PhobosMessage message, Map home)
    {
        Thanked(affair, message);
        if (affair.thing is not { } thing || WorldPost.Bring(home, thing, affair.count) is not { } present) return;
        message.thing = present;
        message.note += (message.note.Length > 0 ? " " : "") + "PhobosRadioWorldPost_Present".Translate(WorldPost.Amount(thing, affair.count).Named("GOODS")).Resolve();
    }

    protected void Thanked(WorldAffair affair, PhobosMessage message)
    {
        WorldPost.Goodwill(affair.town?.Faction, Def.goodwill);
        if (affair.dear is not { Dead: false, IsColonist: true } helper) return;
        helper.needs?.mood?.thoughts?.memories?.TryGainMemory(WorldDefOf.PhobosRadio_KindnessRemembered);
        message.note = "PhobosRadioWorldPost_Remembered".Translate(helper.LabelShortCap.Named("HELPER"), affair.writer.Named("WRITER")).Resolve();
        if (Seen.Wants("radio.world-met", helper, affair.topic)) Seen.Note("radio.world-met", helper, affair.writer, affair.topic);
    }
}

/// <summary>One of them asks to come and live here, and does if the colony says yes: the same person.</summary>
public class WorldLetterJoin : WorldLetterMet
{
    public override bool Asks(WorldAffair affair) => base.Asks(affair) && affair.outcome.Length == 0;

    public override bool Begin(WorldAffair affair) => ComesHere.MayStay(affair.pawn) && base.Begin(affair);

    public override void Came(WorldAffair affair, PhobosMessage message, Map home)
    {
        if (affair.pawn is not { } pawn) return;
        IEnumerable<string> best = pawn.skills?.skills.Where(static skill => !skill.TotallyDisabled).OrderByDescending(static skill => skill.Level).Take(3).Select(static skill => skill.def.label + " " + skill.Level) ?? Enumerable.Empty<string>();
        message.note = "PhobosRadioWorldPost_JoinNote".Translate(affair.writer.Named("WRITER"), pawn.ageTracker.AgeBiologicalYears.Named("AGE"), best.ToCommaList().Named("SKILLS"), ((int)Def.answerDays).Named("DAYS")).Resolve();
    }

    public override IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home)
    {
        yield return new MailAction("PhobosRadioWorldPost_LookAt".Translate(affair.writer.Named("WRITER")).Resolve(), () => Find.WindowStack.Add(new Dialog_InfoCard(affair.pawn)), affair.pawn == null ? "?" : null);
        yield return Choice(affair, home, "PhobosRadioWorldPost_JoinYes".Translate().Resolve(), "yes", "PhobosRadioWorldPost_JoinYesTip".Translate(affair.writer.Named("WRITER")).Resolve());
        yield return Choice(affair, home, "PhobosRadioWorldPost_JoinNo".Translate().Resolve(), "no", "PhobosRadioWorldPost_JoinNoTip".Translate().Resolve());
    }

    public override void Answered(WorldAffair affair, string answer)
    {
        affair.outcome = answer;
        if (answer == "yes") Then(affair);
    }

    public override void Due(WorldAffair affair)
    {
        if (affair.HomeMap is not { } home || affair.pawn is not { } pawn || !ComesHere.MayStay(pawn)) return;
        if (!ComesHere.ToStay(pawn, home))
        {
            affair.dueAt = Now + GenDate.TicksPerHour;
            return;
        }
        string text = "PhobosRadioWorldPost_Joined".Translate(affair.writer.Named("WRITER"), affair.townName.Named("TOWN")).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosRadioWorldPost_JoinedLabel".Translate(affair.writer.Named("WRITER")), text, LetterDefOf.PositiveEvent, new LookTargets(pawn));
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.world-joined", pawn)) Seen.Note("radio.world-joined", pawn, affair.townName);
    }
}

/// <summary>A colonist's own family, out in the world, writes to them.</summary>
public class WorldLetterKin : WorldLetterWorker
{
    public override bool Begin(WorldAffair affair)
    {
        if (affair.HomeMap is not { } home || affair.town!.Faction is not { } faction) return false;
        (Pawn Dear, Pawn Writer)? found = null;
        int seen = 0;
        foreach (Pawn colonist in home.mapPawns.FreeColonistsSpawned)
        {
            if (colonist.relations == null || colonist.DevelopmentalStage.Baby()) continue;
            foreach (Pawn kin in colonist.relations.RelatedPawns)
                if (kin is { Dead: false, Spawned: false, IsPrisoner: false } && kin.Faction == faction && kin.RaceProps.Humanlike && !kin.DevelopmentalStage.Baby() && Find.WorldPawns.Contains(kin) && !PawnUtility.IsKidnappedPawn(kin) && Rand.Chance(1f / ++seen))
                    found = (colonist, kin);
        }
        if (found is not { } pair || pair.Writer.GetMostImportantRelation(pair.Dear) is not { } relation) return false;
        (affair.dear, affair.pawn, affair.writer, affair.sender) = (pair.Dear, pair.Writer, pair.Writer.LabelShortCap, WorldPost.KeyOf(pair.Writer));
        affair.topic = LovePartnerRelationUtility.IsLovePartnerRelation(relation) || LovePartnerRelationUtility.IsExLovePartnerRelation(relation) ? "partner" : "family";
        Say(affair, "reader", pair.Dear.LabelShort);
        // What the writer is to the reader: "your sister".
        Say(affair, "kin", (pair.Dear.GetMostImportantRelation(pair.Writer) ?? relation).GetGenderSpecificLabel(pair.Writer));
        return true;
    }

    public override void Came(WorldAffair affair, PhobosMessage message, Map home)
    {
        if (affair.dear is not { Dead: false } dear) return;
        dear.needs?.mood?.thoughts?.memories?.TryGainMemory((Thought_Memory)ThoughtMaker.MakeThought(RoadDefOf.PhobosRadio_LetterFromAway, 2));
        message.note = "PhobosRadioAway_GladOne".Translate(dear.LabelShortCap.Named("READER")).Resolve();
        if (Seen.Wants("radio.world-met", dear, "kin")) Seen.Note("radio.world-met", dear, affair.writer, "kin");
    }
}

// ---- Strangers (ML31 and ML33) ----

/// <summary>Somebody who wants silver first. Whether anything comes of it is settled when they write, and the letter reads the same either way.</summary>
public abstract class WorldLetterPays : WorldLetterWorker
{
    public override bool Asks(WorldAffair affair) => base.Asks(affair) && affair.outcome.Length == 0;

    public override bool Begin(WorldAffair affair)
    {
        Price(affair, affair.silver);
        return affair.silver > 0;
    }

    protected static void Price(WorldAffair affair, int silver)
    {
        affair.silver = silver;
        Say(affair, "silver", silver.ToString());
    }

    public override IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home)
    {
        yield return Choice(affair, home, "PhobosRadioWorldPost_Pay".Translate(affair.silver.Named("SILVER")).Resolve(), "pay",
            "PhobosRadioWorldPost_PayTip".Translate(affair.silver.Named("SILVER"), affair.writer.Named("WRITER")).Resolve(), silver: affair.silver);
    }

    public override void Answered(WorldAffair affair, string answer) => Then(affair);

    /// <summary>It was all nonsense, and everybody who saw the letter says so.</summary>
    protected void Fooled(WorldAffair affair)
    {
        WorldPost.Everybody(affair.HomeMap, Def.sorryThought);
        if (Seen.Wants("radio.world-stranger", null, Def.defName + " false")) Seen.Note("radio.world-stranger", null, affair.writer + ", " + affair.paid + " silver", Def.defName + " false");
    }

    protected void Right(WorldAffair affair)
    {
        WorldPost.Everybody(affair.HomeMap, Def.gladThought);
        if (Seen.Wants("radio.world-stranger", null, Def.defName + " true")) Seen.Note("radio.world-stranger", null, affair.writer + ", " + affair.paid + " silver", Def.defName + " true");
    }
}

/// <summary>A prince with silver to move. He asks again, for more; unless he is a prince, and has silver to move.</summary>
public class WorldLetterPrince : WorldLetterPays
{
    public override void Due(WorldAffair affair)
    {
        if (affair.honest)
        {
            affair.outcome = "true";
            WorldPost.WriteAgain(affair, "r_truesubject", "r_true");
        }
        else if (affair.letters < WorldPostRule.MostAsks)
        {
            int asked = affair.silver;
            Price(affair, WorldPostRule.NextPrice(asked));
            // Nothing took it: the next try is at the same price.
            if (!WorldPost.WriteAgain(affair, "r_againsubject", "r_again")) Price(affair, asked);
        }
        else Ends(affair);
    }

    public override void Came(WorldAffair affair, PhobosMessage message, Map home)
    {
        if (affair.outcome != "true") return;
        int silver = WorldPostRule.Returned(affair.paid, Def.returns);
        message.thing = WorldPost.Bring(home, ThingDefOf.Silver, silver);
        message.note = "PhobosRadioWorldPost_SilverBack".Translate(silver.Named("SILVER"), affair.paid.Named("PAID")).Resolve();
        Right(affair);
    }

    public override void Lapsed(WorldAffair affair) => Ends(affair);

    // Radio 0.588.0 (RW48): whoever took the colony's silver goes on to somebody else, and they write.
    public override bool MayWait(WorldAffair affair) => affair is { honest: false, paid: > 0 };
    public override Settlement? WritesFrom(WorldAffair affair) => affair.other;

    public override bool ComesTrue(WorldAffair affair)
    {
        if (affair.other is not { Destroyed: false } victim) return true;
        if (!base.ComesTrue(affair)) return false;
        // What they paid is gone from what their town has put by.
        Framework.Initiatives.TownPurses.Pay(victim, affair.paid);
        return true;
    }

    void Ends(WorldAffair affair)
    {
        if (affair.paid == 0) return;
        string text = "PhobosRadioWorldPost_NeverAgain".Translate(affair.writer.Named("WRITER"), affair.paid.Named("SILVER")).Resolve() + WorldPost.Postmark(affair);
        WorldPost.Note(affair, text);
        Tell(text, LookTargets.Invalid, MessageTypeDefOf.NegativeEvent);
        Fooled(affair);
    }
}

/// <summary>Something for sale by mail. It does come; what it is, is another matter.</summary>
public class WorldLetterSale : WorldLetterPays
{
    public override void Due(WorldAffair affair)
    {
        affair.outcome = affair.honest ? "true" : "false";
        WorldPost.WriteAgain(affair, "r_sentsubject", "r_sent");
    }

    public override void Came(WorldAffair affair, PhobosMessage message, Map home)
    {
        if (affair.outcome.Length == 0) return;
        if (affair.honest && Def.trueThings.Count > 0)
        {
            ThingDefCountRangeClass thing = Def.trueThings.RandomElement();
            (affair.thing, affair.count) = (thing.thingDef, thing.countRange.RandomInRange);
        }
        if (affair.thing is not { } goods) return;
        message.thing = WorldPost.Bring(home, goods, affair.count);
        message.note = (affair.honest ? "PhobosRadioWorldPost_SaleTrue" : "PhobosRadioWorldPost_SaleFalse").Translate(WorldPost.Amount(goods, affair.count).Named("GOODS")).Resolve();
        if (affair.honest)
        {
            Right(affair);
            return;
        }
        message.note += WorldPost.Postmark(affair);
        Fooled(affair);
    }
}

/// <summary>A map to something, for silver. One in some leads there: it is one of the game's own quests.</summary>
public class WorldLetterMap : WorldLetterPays
{
    public override void Due(WorldAffair affair)
    {
        affair.outcome = affair.honest ? "true" : "false";
        WorldPost.WriteAgain(affair, "r_sentsubject", "r_sent");
    }

    public override void Came(WorldAffair affair, PhobosMessage message, Map home)
    {
        if (affair.outcome.Length == 0 || affair.town is not { } town) return;
        if (!affair.honest)
        {
            message.note = "PhobosRadioWorldPost_MapFalse".Translate().Resolve() + WorldPost.Postmark(affair);
            Fooled(affair);
            return;
        }
        if (TownLeads.Make(Def.leads, home, town, "PhobosRadioWorldPost_MapFrom".Translate(affair.writer.Named("WRITER")).Resolve()) is { } quest)
        {
            message.note = "PhobosRadioWorldPost_MapTrue".Translate(quest.name.Named("QUEST")).Resolve();
            Right(affair);
            return;
        }
        // There is no such place to be had now, and somebody honest gives the silver back.
        message.thing = WorldPost.Bring(home, ThingDefOf.Silver, affair.paid);
        message.note = "PhobosRadioWorldPost_MapNone".Translate(affair.paid.Named("SILVER")).Resolve();
    }
}

/// <summary>A newsletter nobody asked for. It comes again until it is cancelled, or tires.</summary>
public class WorldLetterNewsletter : WorldLetterWorker
{
    const int MostIssues = 6;

    public override bool Asks(WorldAffair affair) => base.Asks(affair) && affair.outcome.Length == 0;

    public override bool Begin(WorldAffair affair)
    {
        Say(affair, "who", WorldPost.NameFor(affair.town!.Faction));
        return true;
    }

    public override IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home)
    {
        yield return Choice(affair, home, "PhobosRadioWorldPost_Cancel".Translate().Resolve(), "cancel", "PhobosRadioWorldPost_CancelTip".Translate().Resolve());
    }

    public override void Answered(WorldAffair affair, string answer)
    {
        affair.outcome = "cancelled";
        Then(affair);
    }

    public override void Lapsed(WorldAffair affair)
    {
        if (affair.letters < MostIssues) Then(affair);
    }

    public override void Due(WorldAffair affair)
    {
        if (affair.outcome.Length > 0)
        {
            WorldPost.WriteAgain(affair, "r_endsubject", "r_end");
            return;
        }
        affair.topic = Def.topics.Where(topic => topic != affair.topic).RandomElementWithFallback(affair.topic);
        WorldPost.WriteAgain(affair, "r_subject", "r_letter");
    }
}

/// <summary>A letter that wants to be sent on to everybody. It makes people here smile, and the neighbours sigh.</summary>
public class WorldLetterChain : WorldLetterWorker
{
    const int Neighbours = 4;

    static List<Settlement> To(Map home) => Find.WorldObjects.Settlements.Where(town => town.Faction is { IsPlayer: false } && SpacePath.InView(town.Tile, home.Tile) && MailPlaces.Passes(town))
        .OrderBy(town => SpacePath.Apart(home.Tile, town.Tile)).Take(Neighbours).ToList();

    public override IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home)
    {
        yield return Choice(affair, home, "PhobosRadioWorldPost_PassOn".Translate().Resolve(), "on",
            "PhobosRadioWorldPost_PassOnTip".Translate(To(home).Select(static town => town.Label).ToCommaList(useAnd: true).Named("TOWNS"), Def.goodwill.ToStringWithSign().Named("GOODWILL")).Resolve());
    }

    public override void Answered(WorldAffair affair, string answer)
    {
        if (affair.HomeMap is not { } home) return;
        foreach (Faction faction in To(home).Select(static town => town.Faction).Distinct().ToList()) WorldPost.Goodwill(faction, Def.goodwill);
        WorldPost.Everybody(home, Def.gladThought);
        if (Seen.Wants("radio.world-stranger", null, Def.defName)) Seen.Note("radio.world-stranger", null, affair.writer, Def.defName);
    }
}

/// <summary>A child is ill, and somebody asks for medicine, or for a doctor's word. There is not always a child; but there is sometimes.</summary>
public class WorldLetterChild : WorldLetterAsks
{
    /// <summary>The goodwill with their faction for a child that lives [authored] is the Def's; what it is to have come for nobody is only the way.</summary>
    const int StillDays = 6;

    public override bool Begin(WorldAffair affair)
    {
        Say(affair, "child", WorldPost.NameFor(affair.town!.Faction).Split(' ')[0]);
        return base.Begin(affair);
    }

    static Pawn? Doctor(Map home) => home.mapPawns.FreeColonistsSpawned.Where(static pawn => !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Doctor)).MaxByWithFallback(static pawn => Skill(pawn));
    static int Skill(Pawn? doctor) => doctor?.skills?.GetSkill(SkillDefOf.Medicine).Level ?? 0;

    public override void Came(WorldAffair affair, PhobosMessage message, Map home)
    {
        switch (affair.outcome)
        {
            case "":
                message.note = "PhobosRadioWorldPost_ChildNote".Translate(WorldPost.Amount(affair.thing, affair.count).Named("GOODS"), affair.townName.Named("TOWN"), LeftText(affair).Named("TIME")).Resolve();
                break;
            case "well":
                WorldPost.Everybody(home, Def.gladThought);
                break;
            case "gone":
                WorldPost.Everybody(home, Def.sorryThought);
                break;
        }
    }

    public override IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home)
    {
        yield return Load(affair, home);
        Pawn? doctor = Doctor(home);
        MailAction advice = Choice(affair, home, "PhobosRadioWorldPost_Advice".Translate().Resolve(), "advice",
            "PhobosRadioWorldPost_AdviceTip".Translate((doctor?.LabelShort ?? "?").Named("DOCTOR"), WorldPostRule.AdviceChance(Skill(doctor)).ToString("P0").Named("CHANCE")).Resolve());
        yield return doctor != null ? advice : advice with { Refusal = "PhobosRadioWorldPost_NoDoctor".Translate().Resolve() };
    }

    public override void Answered(WorldAffair affair, string answer)
    {
        // Whoever was brought medicine while the letter was on its way needs no advice.
        if (affair.outcome.Length > 0) return;
        if (!affair.honest)
        {
            affair.outcome = "none";
            return;
        }
        Pawn? doctor = affair.HomeMap is { } home ? Doctor(home) : null;
        if (Rand.Chance((float)WorldPostRule.AdviceChance(Skill(doctor))))
        {
            Well(affair, doctor?.LabelShort);
            return;
        }
        // It did not do: the medicine is needed after all, and nobody can be told so again.
        (affair.answer, affair.answerSent, affair.until) = ("", false, Now + StillDays * GenDate.TicksPerDay);
        WorldPost.Note(affair, "PhobosRadioWorldPost_AdviceFew".Translate(affair.say.GetValueOrDefault("child", "?").Named("CHILD"), LeftText(affair).Named("TIME")).Resolve());
    }

    void Well(WorldAffair affair, string? doctor)
    {
        (affair.outcome, affair.until) = ("well", 0);
        Say(affair, "helper", doctor);
        WorldPost.Goodwill(affair.town?.Faction, Def.goodwill);
        if (Seen.Wants("radio.world-child", null, doctor != null ? "advice" : "medicine")) Seen.Note("radio.world-child", null, affair.writer + ", " + affair.townName, doctor != null ? "advice" : "medicine");
        Then(affair);
    }

    public override bool Takes(WorldAffair affair, Caravan caravan)
    {
        if (affair.honest) return true;
        (affair.outcome, affair.until) = ("none", 0);
        string text = "PhobosRadioWorldPost_NoChild".Translate(affair.townName.Named("TOWN"), affair.writer.Named("WRITER"), affair.say.GetValueOrDefault("child", "?").Named("CHILD")).Resolve();
        WorldPost.Note(affair, text);
        Tell(text, caravan, MessageTypeDefOf.NegativeEvent);
        if (Seen.Wants("radio.world-child", null, "nobody")) Seen.Note("radio.world-child", null, text, "nobody");
        return false;
    }

    public override void Brought(WorldAffair affair, Caravan? caravan)
    {
        if (!affair.honest)
        {
            (affair.outcome, affair.until) = ("none", 0);
            return;
        }
        Well(affair, null);
        string text = "PhobosRadioWorldPost_ChildHelped".Translate(WorldPost.Amount(affair.thing, affair.count).Named("GOODS"), affair.writer.Named("WRITER"), affair.townName.Named("TOWN")).Resolve();
        WorldPost.Note(affair, text);
        Tell(text, caravan != null ? caravan : new LookTargets(affair.town), MessageTypeDefOf.PositiveEvent);
    }

    public override void Lapsed(WorldAffair affair)
    {
        if (!affair.honest) return;
        affair.outcome = "gone";
        Then(affair);
    }

    public override void Due(WorldAffair affair)
    {
        if (affair.outcome == "well") WorldPost.WriteAgain(affair, "r_wellsubject", "r_well");
        else WorldPost.WriteAgain(affair, "r_gonesubject", "r_gone");
    }
}

// ---- Not for you (ML32) ----

/// <summary>A letter from one real town to another has come here by mistake. Sent on, both are glad; opened, it tells something that is so.</summary>
public class WorldLetterAstray : WorldLetterWorker
{
    const float NearTiles = 60f;
    /// <summary>What it costs with both when they notice it was opened [authored].</summary>
    const int Noticed = -4;

    public override bool Minds => false;

    public override bool Begin(WorldAffair affair)
    {
        Settlement town = affair.town!;
        affair.other = Find.WorldObjects.Settlements.Where(other => other != town && other.Faction is { } faction && FactionDoctors.Talks(faction) && WorldPlaces.SameLayer(other.Tile, town.Tile)
            && WorldPlaces.TilesApart(other.Tile, town.Tile) <= NearTiles).RandomElementWithFallback();
        if (affair.other == null) return false;
        if (affair.topic == "prices" && TownPrices.Refusal(town) != null) affair.topic = "lead";
        Say(affair, "other", affair.other.Label);
        Say(affair, "who", JointResearchers.Of(affair.other).Name);
        return true;
    }

    public override void Dress(WorldAffair affair, PhobosMessage message) => message.signed = "";

    public override void Came(WorldAffair affair, PhobosMessage message, Map home) => message.note = "PhobosRadioWorldPost_AstrayNote".Translate((affair.other?.LabelCap ?? "?").Named("OTHER"), affair.townName.Named("TOWN")).Resolve();

    public override IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home)
    {
        bool opened = affair.outcome == "opened";
        yield return Choice(affair, home, "PhobosRadioWorldPost_SendOn".Translate((affair.other?.LabelCap ?? "?").Named("OTHER")).Resolve(), "on",
            (opened ? "PhobosRadioWorldPost_SendOnOpenedTip" : "PhobosRadioWorldPost_SendOnTip").Translate(Def.goodwill.ToStringWithSign().Named("GOODWILL"), Noticed.ToStringWithSign().Named("LOSS"), WorldPostRule.NoticedChance.ToString("P0").Named("CHANCE")).Resolve(), affair.other);
        if (!opened) yield return new MailAction("PhobosRadioWorldPost_OpenIt".Translate().Resolve(), () => Opened(affair, message, home), null, "PhobosRadioWorldPost_OpenItTip".Translate().Resolve());
    }

    static void Opened(WorldAffair affair, PhobosMessage message, Map home)
    {
        if (affair.outcome.Length > 0 || affair.town is not { } town) return;
        affair.outcome = "opened";
        if (affair.topic == "prices" && TownPrices.Learn(home, town)) WorldPost.Note(affair, "PhobosRadioWorldPost_OpenedPrices".Translate(affair.townName.Named("TOWN")).Resolve());
        else
        {
            affair.topic = "lead";
            if (TownLeads.Make(affair.def!.leads, home, town, "PhobosRadioWorldPost_OpenedFrom".Translate(affair.townName.Named("TOWN")).Resolve()) is { } quest) WorldPost.Note(affair, "PhobosRadioWorldPost_MapTrue".Translate(quest.name.Named("QUEST")).Resolve());
            else affair.topic = "nothing";
        }
        message.words = message.words + "\n\n" + WorldPost.Words(affair, "r_inside");
        message.signed = affair.writer;
        if (Seen.Wants("radio.world-astray", null, "opened")) Seen.Note("radio.world-astray", null, affair.topic + ", " + affair.townName, "opened");
    }

    public override void Answered(WorldAffair affair, string answer)
    {
        bool noticed = affair.outcome == "opened" && Rand.Chance((float)WorldPostRule.NoticedChance);
        foreach (Faction faction in new[] { affair.town?.Faction, affair.other?.Faction }.OfType<Faction>().Distinct().ToList()) WorldPost.Goodwill(faction, noticed ? Noticed : Def.goodwill);
        string text = (noticed ? "PhobosRadioWorldPost_SentOnNoticed" : "PhobosRadioWorldPost_SentOn").Translate((affair.other?.LabelCap ?? "?").Named("OTHER"), affair.townName.Named("TOWN")).Resolve();
        WorldPost.Note(affair, text);
        Tell(text, new LookTargets(affair.other), noticed ? MessageTypeDefOf.NegativeEvent : MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.world-astray", null, noticed ? "noticed" : "sent on")) Seen.Note("radio.world-astray", null, text, noticed ? "noticed" : "sent on");
    }
}

// ---- The last letter (ML35) ----

/// <summary>A letter from a town that is no more, written before and carried since.</summary>
public class WorldLetterLast : WorldLetterWorker
{
    public override bool Begin(WorldAffair affair) => affair.say.ContainsKey("town");

    public override void Dress(WorldAffair affair, PhobosMessage message) => LastLetters.Dress(affair, message);

    public override void Came(WorldAffair affair, PhobosMessage message, Map home)
    {
        message.note = "PhobosRadioWorldPost_LastNote".Translate(affair.say["town"].Named("TOWN")).Resolve();
        WorldPost.Everybody(home, Def.sorryThought);
        if (Seen.Wants("radio.world-last")) Seen.Note("radio.world-last", null, affair.say["town"] + ": " + MailRoutes.Text(message.marks));
    }
}
