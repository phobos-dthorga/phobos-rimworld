using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>One piece of satellite mail: what it is, from which colony to which town, which satellite carries it, and how far it has come. Saved.</summary>
public sealed class SatelliteMailItem : IExposable, IMailPiece, ILoadReferenceable
{
    public int id;
    public SatelliteMailDef? def;
    public MapParent? home;
    public Settlement? town;
    /// <summary>The town's name when it was sent, for when the town is no more.</summary>
    public string townName = "?";
    /// <summary>The satellite it goes by; null while it waits on the ground for one that serves both places.</summary>
    public WorldObject_PhobosSatellite? satellite;
    public double answerTicks;
    public long sentAt;
    MailStage stage;
    double done, at;
    /// <summary>When its satellite was last chosen, in ticks: one not yet on its way up looks again now and then.</summary>
    public int chosenTick = -99999;

    public double RequestBits => def?.RequestBits ?? 0;
    public double ReplyBits => def?.ReplyBits ?? 0;
    public double AnswerTicks => answerTicks;
    public MailStage Stage { get => stage; set => stage = value; }
    public double Done { get => done; set => done = value; }
    public double At { get => at; set => at = value; }

    /// <summary>The colony it belongs to, while it stands; a home that has moved on (a gravship) leaves its mail to any other with a station.</summary>
    public Map? HomeMap
    {
        get
        {
            if (home is { HasMap: true }) return home.Map;
            Map? other = null;
            foreach (Map map in Find.Maps)
                if (map.IsPlayerHome && WorldPlaces.OnSurface(map.Tile) && (other == null || RadioNet.For(map).Stations.Count > 0)) other = map;
            return other;
        }
    }

    public string GetUniqueLoadID() => "PhobosRadioMail_" + id;

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosMailId");
        Scribe_Defs.Look(ref def, "PhobosMailKind");
        Scribe_References.Look(ref home, "PhobosMailHome");
        Scribe_References.Look(ref town, "PhobosMailTown");
        Scribe_Values.Look(ref townName, "PhobosMailTownName", "?");
        Scribe_References.Look(ref satellite, "PhobosMailSatellite");
        Scribe_Values.Look(ref answerTicks, "PhobosMailAnswerTicks");
        Scribe_Values.Look(ref sentAt, "PhobosMailSentAt");
        Scribe_Values.Look(ref stage, "PhobosMailStage");
        Scribe_Values.Look(ref done, "PhobosMailDone");
        Scribe_Values.Look(ref at, "PhobosMailAt");
    }
}

/// <summary>When a faction was last sent a kind of mail. Saved.</summary>
public sealed class SatelliteMailTurn : IExposable
{
    public SatelliteMailDef? def;
    public Faction? faction;
    public int tick;

    public void ExposeData()
    {
        Scribe_Defs.Look(ref def, "PhobosMailKind");
        Scribe_References.Look(ref faction, "PhobosMailFaction");
        Scribe_Values.Look(ref tick, "PhobosMailTick");
    }
}

/// <summary>What a piece of mail waits for, for the player's words.</summary>
public enum MailWait { Moving, NoStation, NoModem, NoSatellite, Silent, Pass, Memory, Turn, Writing, Channels }

/// <summary>A home and a satellite, in the room that home's calls leave (Radio 0.150.0): asked once, when a piece is first there in a look.</summary>
sealed class HomeMailLink(WorldObject_PhobosSatellite satellite, Map home) : MailLink
{
    bool asked;
    SkyFigures? sky;
    DataRoom room;
    Thing? station;
    bool noted;

    public override SkyFigures? Sky
    {
        get
        {
            if (asked) return sky;
            asked = true;
            (sky, station, room) = SatelliteSky.Now(satellite, home);
            return sky;
        }
    }

    /// <summary>Once something has crossed it in this look, its channels are held until the next.</summary>
    public void NoteIfUsed()
    {
        if (noted || BusyUntil <= 0 || sky == null || station == null || !room.Any) return;
        noted = true;
        double width = sky.Link.WidthAt(sky.Track, BusyUntil - satellite.LaunchedTick, sky.Choice);
        DataChannels.Note(station, width, room, "PhobosRadioMail_Crossing".Translate(satellite.Label.Named("CALL")).Resolve());
    }
}

/// <summary>
/// Mail by satellite (Radio 0.144.0; docs/development/radio-data-links.md, DL2, DL3, DL13 and DL17; the owner's "Go" of 3 Dec 2026, and "I think
/// satellites in particular will be key here"). A station sends something to a town; a satellite with a memory takes it up as it passes over home, gives it
/// to the town as it passes over there, and brings the answer back the same way. What is across stays across: a satellite that sets half-way goes on at
/// its next pass. What is aboard a satellite when it dies is lost (the owner's answer: data can be carried as a thing, and lost).
/// <para>Cost: nothing while no mail is under way. With mail, every 250 ticks and for each piece (at most <see cref="MostUnderWay"/> a home): a lookup
/// of two places' figures and, only while its satellite is up, a few dozen sums. Choosing a satellite, when a piece is sent and once a game hour while it
/// waits on the ground: a few hundred sums for each satellite that serves both places.</para>
/// </summary>
public static class SatelliteMail
{
    public const int LookTicks = WorldObject_PhobosSatellite.LookTicks;
    /// <summary>The most pieces one home may have under way (authored): enough to keep every friend written to, few enough to read.</summary>
    public const int MostUnderWay = 8;
    const int ChooseAgainTicks = 2500;

    static List<SatelliteMailItem> items = new();
    static List<SatelliteMailTurn> turns = new();
    static int nextId = 1;
    static List<SatelliteMailDef>? kinds;

    public static IReadOnlyList<SatelliteMailItem> Items => items;

    /// <summary>The kinds of mail there are, in their own order.</summary>
    public static IReadOnlyList<SatelliteMailDef> Kinds => kinds ??= DefDatabase<SatelliteMailDef>.AllDefsListForReading.OrderBy(kind => kind.order).ToList();

    public static void Clear()
    {
        items = new List<SatelliteMailItem>();
        turns = new List<SatelliteMailTurn>();
        nextId = 1;
        DataChannels.Begin();
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref items, "PhobosRadioMailItems", LookMode.Deep);
        Scribe_Collections.Look(ref turns, "PhobosRadioMailTurns", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosRadioMailNextId", 1);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        items ??= new List<SatelliteMailItem>();
        turns ??= new List<SatelliteMailTurn>();
        items.RemoveAll(item => item?.def == null);
        turns.RemoveAll(turn => turn?.def == null || turn.faction == null);
    }

    // ---- Satellites ----

    /// <summary>Every satellite of the player's that carries mail, silent or not.</summary>
    public static IEnumerable<WorldObject_PhobosSatellite> Carriers()
    {
        foreach (WorldObject thing in Find.WorldObjects.AllWorldObjects)
            if (thing is WorldObject_PhobosSatellite { Payload.CarriesMail: true } satellite) yield return satellite;
    }

    /// <summary>Whether a station offers its mail button: a satellite that carries mail is up, or could be built.</summary>
    public static bool Offered => RadioSatelliteDefOf.PhobosRadio_Satellites.IsFinished || Carriers().Any();

    /// <summary>The bits in a satellite's memory: whole pieces on their way down, and whole pieces that have begun to go up (their room is kept).</summary>
    public static double Held(WorldObject_PhobosSatellite satellite, SatelliteMailItem? besides = null)
    {
        double held = 0;
        foreach (SatelliteMailItem item in items)
            if (item != besides && item.satellite == satellite && MailRule.Aboard(item)) held += MailRule.Bits(item, item.Stage);
        return held;
    }

    /// <summary>The satellite that would have the answer home first, with when (a tick since the year nought), or null when none serves both places.</summary>
    static (WorldObject_PhobosSatellite Satellite, double Finish)? Best(SatelliteMailItem item, Map home, Settlement town)
    {
        (WorldObject_PhobosSatellite, double)? best = null;
        foreach (WorldObject_PhobosSatellite satellite in Carriers())
        {
            if (satellite.Dead || satellite.Payload.MemoryBits < System.Math.Max(item.RequestBits, item.ReplyBits)) continue;
            if (MailRule.Finish(item, satellite.LaunchedTick, SatelliteSky.Over(satellite, home), SatelliteSky.Over(satellite, town)) is not { } finish) continue;
            if (best == null || finish < best.Value.Item2) best = (satellite, finish);
        }
        return best;
    }

    // ---- Sending ----

    /// <summary>The towns a home's mail could go to now: those that talk and that some mail satellite also passes over, by the town's name.</summary>
    public static List<Settlement> Towns(Map home)
    {
        var found = new List<Settlement>();
        List<WorldObject_PhobosSatellite> serving = Carriers().Where(satellite => !satellite.Dead && SatelliteSky.Over(satellite, home) is { DownBits: > 0, UpBits: > 0 }).ToList();
        if (serving.Count == 0) return found;
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (town.Faction is { } faction && FactionDoctors.Talks(faction) && serving.Any(satellite => SatelliteSky.Track(satellite, town.Tile) != null))
                found.Add(town);
        return found.OrderBy(town => town.Label).ToList();
    }

    /// <summary>When a kind's answer would be home were it sent now, in ticks from now, counting how long such a town takes on average; null when never.</summary>
    public static int? Estimate(SatelliteMailDef def, Map home, Settlement town) =>
        Best(Draft(def, home, town, def.answerHours.Average), home, town) is { } best ? Mathf.Max(0, (int)(best.Finish - Find.TickManager.TicksAbs)) : null;

    static SatelliteMailItem Draft(SatelliteMailDef def, Map home, Settlement town, float answerHours) => new()
    {
        def = def, home = home.Parent, town = town, townName = town.Label, answerTicks = answerHours * GenDate.TicksPerHour, sentAt = Find.TickManager.TicksAbs, At = Find.TickManager.TicksAbs,
    };

    /// <summary>Why a home cannot send anything now, or null.</summary>
    public static string? HomeRefusal(Map home)
    {
        if (!WorldPlaces.OnSurface(home.Tile)) return "PhobosRadioMail_NotOnGround".Translate().Resolve();
        if (FactionDoctors.StationEnds(home).Count == 0) return "PhobosRadioMail_NoStation".Translate().Resolve();
        if (!Carriers().Any(satellite => !satellite.Dead)) return "PhobosRadioMail_NoSatellite".Translate().Resolve();
        if (!Carriers().Any(satellite => !satellite.Dead && SatelliteSky.Over(satellite, home) is { DownBits: > 0, UpBits: > 0 }))
            return "PhobosRadioMail_NonePasses".Translate().Resolve();
        return items.Count(item => item.HomeMap == home) >= MostUnderWay ? "PhobosRadioMail_TooMany".Translate(MostUnderWay.Named("MOST")).Resolve() : null;
    }

    /// <summary>Why this kind cannot go to this town now, or null.</summary>
    public static string? Refusal(SatelliteMailDef def, Map home, Settlement town)
    {
        if (HomeRefusal(home) is { } why) return why;
        if (town.Destroyed || town.Faction is not { } faction || !FactionDoctors.Talks(faction)) return "PhobosRadioMail_WillNotTalk".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (def.goodwillCost > 0 && faction.PlayerGoodwill - def.goodwillCost < RadioRulesDef.Current.factionGoodwillFloor)
            return "PhobosRadioMail_GoodwillLow".Translate(faction.Name.Named("FACTION"), def.goodwillCost.Named("COST")).Resolve();
        int wait = WaitTicks(def, faction);
        if (wait > 0) return "PhobosRadioMail_TooSoon".Translate(faction.Name.Named("FACTION"), wait.ToStringTicksToPeriod().Named("TIME")).Resolve();
        return Estimate(def, home, town) == null ? "PhobosRadioMail_NoneServesBoth".Translate(town.LabelCap.Named("TOWN")).Resolve() : def.Worker.Refusal(home, town);
    }

    static int WaitTicks(SatelliteMailDef def, Faction faction) =>
        turns.FirstOrDefault(turn => turn.def == def && turn.faction == faction) is { } last
            ? last.tick + (int)(def.everyDays * GenDate.TicksPerDay) - Find.TickManager.TicksGame : 0;

    /// <summary>Hands a piece to the station: it goes up at the next pass, with nobody at the desk.</summary>
    public static void Send(SatelliteMailDef def, Map home, Settlement town)
    {
        if (Refusal(def, home, town) is { } why)
        {
            Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Faction faction = town.Faction;
        SatelliteMailItem item = Draft(def, home, town, def.answerHours.RandomInRange);
        item.id = nextId++;
        items.Add(item);
        turns.RemoveAll(turn => turn.def == def && turn.faction == faction);
        turns.Add(new SatelliteMailTurn { def = def, faction = faction, tick = Find.TickManager.TicksGame });
        if (def.goodwillCost > 0)
            faction.TryAffectGoodwillWith(Faction.OfPlayer, -def.goodwillCost, canSendMessage: true, canSendHostilityLetter: false,
                reason: SatelliteMailDefOf.PhobosRadio_MailBySatellite);
        Choose(item, home, town);
        def.Worker.Sent(home, town);
        string text = "PhobosRadioMail_Sent".Translate(def.label.Named("KIND"), town.LabelCap.Named("TOWN"), (item.satellite?.Label ?? "?").Named("CALL")).Resolve();
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        Messages.Message(text, new GlobalTargetInfo(town), MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.mail-sent", null, def.defName)) Seen.Note("radio.mail-sent", null, town.LabelCap + " by " + (item.satellite?.Label ?? "none"), def.defName);
    }

    static void Choose(SatelliteMailItem item, Map home, Settlement town)
    {
        item.chosenTick = Find.TickManager.TicksGame;
        // With no power at home for the moment nothing serves both places: the one chosen before still stands.
        item.satellite = Best(item, home, town)?.Satellite ?? item.satellite;
    }

    /// <summary>Lets a piece go that has not left the ground yet; what is aboard or with the town cannot be called back.</summary>
    public static bool CanCancel(SatelliteMailItem item) => item.Stage == MailStage.UpFromHome;

    public static void Cancel(SatelliteMailItem item)
    {
        if (!CanCancel(item)) return;
        items.Remove(item);
        // Nothing was asked of them, so nothing is owed: the goodwill comes back and they may be written to at once.
        if (item.def is { } def && item.town?.Faction is { } faction)
        {
            turns.RemoveAll(turn => turn.def == def && turn.faction == faction);
            if (def.goodwillCost > 0)
                faction.TryAffectGoodwillWith(Faction.OfPlayer, def.goodwillCost, canSendMessage: false, canSendHostilityLetter: false,
                    reason: SatelliteMailDefOf.PhobosRadio_MailBySatellite);
        }
        Messages.Message("PhobosRadioMail_Cancelled".Translate().Resolve(), MessageTypeDefOf.TaskCompletion, historical: false);
    }

    // ---- Moving ----

    static readonly Dictionary<(int Satellite, PlanetTile Tile), MailLink> links = new();
    static readonly List<SatelliteMailItem> finished = new();
    static readonly MailLink NoLink = new();

    /// <summary>Moves every piece on to now. Called every <see cref="LookTicks"/>.</summary>
    public static void Look()
    {
        if (items.Count == 0) return;
        double now = Find.TickManager.TicksAbs;
        links.Clear();
        DataChannels.Begin();
        Lose();
        for (int i = items.Count - 1; i >= 0; i--)
        {
            SatelliteMailItem item = items[i];
            // While the answer is not aboard, the town must still be there and still talk.
            if (item.town != null && (item.Stage >= MailStage.DownToHome || item.town is { Destroyed: false, Faction: { } faction } && FactionDoctors.Talks(faction))) continue;
            items.RemoveAt(i);
            string text = "PhobosRadioMail_TownGone".Translate((item.def?.label ?? "?").Named("KIND"), item.townName.Named("TOWN")).Resolve();
            RadioLog.Add(RadioLogKind.Diplomacy, text);
            Messages.Message(text, MessageTypeDefOf.NegativeEvent, historical: false);
        }
        foreach (SatelliteMailItem item in items)
        {
            Map? home = item.HomeMap;
            if (home != null && item.town != null && OnGround(item)
                && (item.satellite == null || Find.TickManager.TicksGame - item.chosenTick >= ChooseAgainTicks)) Choose(item, home, item.town);
            // With no satellite, or a silent one, only the town's writing goes on.
            WorldObject_PhobosSatellite? satellite = item.satellite is { Silent: false } working ? working : null;
            MailLink up = NoLink, town = NoLink;
            if (satellite != null)
            {
                if (home != null) up = HomeLinkOf(satellite, home);
                if (item.town is { Destroyed: false } there) town = LinkOf(satellite, there.Tile, SatelliteSky.Over(satellite, there));
            }
            MailRule.Advance(item, now, satellite?.LaunchedTick ?? 0, up, town, bits => satellite != null && Held(satellite, item) + bits <= satellite.Payload.MemoryBits);
            (up as HomeMailLink)?.NoteIfUsed();
            if (item.Stage == MailStage.Home) finished.Add(item);
        }
        foreach (SatelliteMailItem item in finished)
        {
            items.Remove(item);
            Arrived(item);
        }
        finished.Clear();
    }

    static bool OnGround(SatelliteMailItem item) => MailRule.GoesUp(item.Stage) && item.Done <= 0;

    static MailLink LinkOf(WorldObject_PhobosSatellite satellite, PlanetTile tile, SkyFigures? sky)
    {
        if (!links.TryGetValue((satellite.ID, tile), out MailLink? link)) links[(satellite.ID, tile)] = link = new MailLink { Sky = sky };
        return link;
    }

    static MailLink HomeLinkOf(WorldObject_PhobosSatellite satellite, Map home)
    {
        if (!links.TryGetValue((satellite.ID, home.Tile), out MailLink? link)) links[(satellite.ID, home.Tile)] = link = new HomeMailLink(satellite, home);
        return link;
    }

    /// <summary>What was aboard a satellite that has died is lost with it; a piece still being sent up starts again by another.</summary>
    static void Lose()
    {
        Dictionary<WorldObject_PhobosSatellite, List<SatelliteMailItem>>? lost = null;
        foreach (SatelliteMailItem item in items)
        {
            if (item.satellite == null && item.Stage is MailStage.DownToTown or MailStage.DownToHome)
            {
                // Saved in the moment between its satellite's end and this look, so nothing says what carried it: it is sent up afresh, never left waiting.
                item.Stage--;
                item.Done = 0;
            }
            if (item.satellite is not { } satellite || !satellite.Dead && !satellite.Destroyed) continue;
            if (item.Stage is MailStage.DownToTown or MailStage.DownToHome)
            {
                lost ??= new Dictionary<WorldObject_PhobosSatellite, List<SatelliteMailItem>>();
                if (!lost.TryGetValue(satellite, out List<SatelliteMailItem>? with)) lost[satellite] = with = new List<SatelliteMailItem>();
                with.Add(item);
                continue;
            }
            item.satellite = null;
            item.chosenTick = -99999;
            if (item.Stage != MailStage.Answering) item.Done = 0;
        }
        if (lost == null) return;
        foreach ((WorldObject_PhobosSatellite satellite, List<SatelliteMailItem> with) in lost)
        {
            foreach (SatelliteMailItem item in with)
            {
                items.Remove(item);
                // They may be written to again at once: it was not their doing.
                turns.RemoveAll(turn => turn.def == item.def && turn.faction == item.town?.Faction);
            }
            string list = with.Select(item => "PhobosRadioMail_LostOne".Translate((item.def?.LabelCap ?? "?").Named("KIND"), item.townName.Named("TOWN")).Resolve()).ToLineList("  - ");
            Find.LetterStack.ReceiveLetter("PhobosRadioMail_LostLabel".Translate(), "PhobosRadioMail_Lost".Translate(satellite.Label.Named("CALL"), list.Named("LIST")),
                LetterDefOf.NegativeEvent);
            RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioMail_LostLog".Translate(satellite.Label.Named("CALL"), with.Count.Named("COUNT")).Resolve());
            if (Seen.Wants("radio.mail-lost")) Seen.Note("radio.mail-lost", null, satellite.Label + ", " + with.Count + " piece(s)");
        }
    }

    static void Arrived(SatelliteMailItem item)
    {
        if (item.def is not { } def || item.HomeMap is not { } home || item.town is not { } town) return;
        if (def.goodwillGain > 0 && town.Faction is { } faction && FactionDoctors.Talks(faction))
            faction.TryAffectGoodwillWith(Faction.OfPlayer, def.goodwillGain, canSendMessage: false, canSendHostilityLetter: false,
                reason: SatelliteMailDefOf.PhobosRadio_MailBySatellite);
        def.Worker.Answered(home, town);
        if (item.satellite is not { } satellite) return;
        double hours = (item.At - item.sentAt) / GenDate.TicksPerHour;
        if (Seen.Wants("radio.mail-home", null, def.defName))
            Seen.Note("radio.mail-home", null, town.Label + " by " + satellite.Label, def.defName, new[] { new KeyValuePair<string, double>("hours", hours) });
        if (satellite.Geostationary && Seen.Wants("radio.mail-geostationary"))
            Seen.Note("radio.mail-geostationary", null, def.label + ", " + town.Label, null, new[] { new KeyValuePair<string, double>("hours", hours) });
    }

    // ---- Words ----

    /// <summary>What a piece is doing or waiting for now, and for a pass, how many ticks off it is.</summary>
    public static (MailWait Wait, int Ticks) WaitOf(SatelliteMailItem item)
    {
        if (item.Stage == MailStage.Answering) return (MailWait.Writing, 0);
        if (item.HomeMap is not { } home || FactionDoctors.StationEnds(home).Count == 0 && MailRule.AtHome(item.Stage)) return (MailWait.NoStation, 0);
        if (item.satellite is not { } satellite) return (MailWait.NoSatellite, 0);
        if (satellite.Silent) return (MailWait.Silent, 0);
        bool atHome = MailRule.AtHome(item.Stage);
        SkyFigures? sky = atHome ? SatelliteSky.Over(satellite, home) : item.town is { } town ? SatelliteSky.Over(satellite, town) : null;
        if (sky == null || sky.PassBits(down: !MailRule.GoesUp(item.Stage)) <= 0) return (MailWait.NoModem, 0);
        if (OnGround(item) && Held(satellite, item) + MailRule.Bits(item, item.Stage) > satellite.Payload.MemoryBits) return (MailWait.Memory, 0);
        double clock = SatelliteSky.Clock(satellite);
        double rises = sky.Track.PassAt(clock).Rises;
        if (rises > clock) return (MailWait.Pass, (int)(rises - clock));
        if (atHome && !SatelliteSky.Now(satellite, home, besidesData: true).Room.Any) return (MailWait.Channels, 0);
        foreach (SatelliteMailItem before in items)
        {
            if (before == item) break;
            if (before.satellite == satellite && MailRule.AtHome(before.Stage) == atHome && before.Stage != MailStage.Answering
                && (atHome ? before.HomeMap == home : before.town == item.town)) return (MailWait.Turn, 0);
        }
        return (MailWait.Moving, 0);
    }

    /// <summary>The same in words, one line.</summary>
    public static string WaitText(SatelliteMailItem item)
    {
        (MailWait wait, int ticks) = WaitOf(item);
        NamedArgument call = (item.satellite?.Label ?? "?").Named("CALL"), place = PlaceOf(item).Named("PLACE");
        string text = wait switch
        {
            MailWait.Writing => "PhobosRadioMail_WaitWriting".Translate((item.town?.Label ?? "?").Named("TOWN")).Resolve(),
            MailWait.NoStation => "PhobosRadioMail_WaitStation".Translate().Resolve(),
            MailWait.NoSatellite => "PhobosRadioMail_WaitSatellite".Translate().Resolve(),
            MailWait.Silent => "PhobosRadioMail_WaitSilent".Translate(call).Resolve(),
            MailWait.NoModem => "PhobosRadioMail_WaitModem".Translate(call, place).Resolve(),
            MailWait.Memory => "PhobosRadioMail_WaitMemory".Translate(call).Resolve(),
            MailWait.Pass => "PhobosRadioMail_WaitPass".Translate(call, place, ticks.ToStringTicksToPeriod().Named("TIME")).Resolve(),
            MailWait.Turn => "PhobosRadioMail_WaitTurn".Translate().Resolve(),
            MailWait.Channels => "PhobosRadioMail_WaitChannels".Translate().Resolve(),
            _ when MailRule.GoesUp(item.Stage) => "PhobosRadioMail_GoingUp".Translate(place, call).Resolve(),
            _ => "PhobosRadioMail_ComingDown".Translate(call, place).Resolve(),
        };
        if (wait == MailWait.Moving && MailRule.AtHome(item.Stage) && item.HomeMap is { } home && item.satellite is { } by
            && SatelliteSky.Now(by, home, besidesData: true).Room.Pauses) text += " " + "PhobosRadioMail_InPauses".Translate().Resolve();
        if (wait is MailWait.Pass or MailWait.Memory or MailWait.Channels or MailWait.Silent or MailWait.NoStation && Seen.Wants("radio.mail-waits", null, wait.ToString()))
            Seen.Note("radio.mail-waits", null, text, wait.ToString());
        return text;
    }

    static string PlaceOf(SatelliteMailItem item) =>
        MailRule.AtHome(item.Stage) ? (item.HomeMap?.Parent.Label ?? "?") : item.town?.Label ?? "?";

    /// <summary>How long until a piece is home if nothing gets in its way, in ticks, or null when that cannot be said now.</summary>
    public static int? LeftTicks(SatelliteMailItem item) =>
        item is { satellite: { } satellite, town: { } town } && item.HomeMap is { } home
        && MailRule.Finish(item, satellite.LaunchedTick, SatelliteSky.Over(satellite, home), SatelliteSky.Over(satellite, town)) is { } finish
            ? Mathf.Max(0, (int)(finish - Find.TickManager.TicksAbs)) : null;

    /// <summary>How far through its leg a piece is, from 0 to 1.</summary>
    public static float LegShare(SatelliteMailItem item)
    {
        double whole = item.Stage == MailStage.Answering ? item.answerTicks : MailRule.Bits(item, item.Stage);
        return whole <= 0 ? 0f : Mathf.Clamp01((float)(item.Done / whole));
    }

    /// <summary>The station's line while its home has mail under way: how many, and what the first of them is doing; or null.</summary>
    public static string? StationText(Map home) => items.Count == 0 ? null : stationTexts.Get(home, static map => StationTextNow(map));

    // Read every frame while a station is selected; its wait is worked out once a second of play.
    static readonly Phobos.Framework.Persistence.TickCache<Map, string?> stationTexts = new(60, 16);

    static string? StationTextNow(Map home)
    {
        SatelliteMailItem? first = null;
        int count = 0;
        foreach (SatelliteMailItem item in items)
        {
            if (item.HomeMap != home) continue;
            first ??= item;
            count++;
        }
        return first == null ? null : "PhobosRadioMail_StationLine".Translate(count.Named("COUNT"), WaitText(first).Named("DOING")).Resolve();
    }

    /// <summary>The satellite's panel: what its memory holds.</summary>
    public static string MemoryText(WorldObject_PhobosSatellite satellite) =>
        "PhobosRadioMail_Memory".Translate(RadioData.Size(Held(satellite)).Named("HELD"), RadioData.Size(satellite.Payload.MemoryBits).Named("ALL")).Resolve();

    // ---- Testing ----

    /// <summary>For testing: finishes the leg every piece is on.</summary>
    internal static int FinishLegs()
    {
        for (int i = items.Count - 1; i >= 0; i--)
        {
            SatelliteMailItem item = items[i];
            if (item.satellite == null && item.Stage != MailStage.Answering) continue;
            item.Stage++;
            item.Done = 0;
            if (item.Stage != MailStage.Home) continue;
            items.RemoveAt(i);
            Arrived(item);
        }
        return items.Count;
    }
}

/// <summary>Moves the satellite mail on and saves it (Radio 0.144.0): a modulo a tick.</summary>
public class GameComponent_PhobosSatelliteMail : GameComponent
{
    // Made once for each game, new or loaded: nothing of another game's mail stays, even in a save from before this existed.
    public GameComponent_PhobosSatelliteMail(Game game) => SatelliteMail.Clear();

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % SatelliteMail.LookTicks == 131) SatelliteMail.Look();
    }

    public override void ExposeData() => SatelliteMail.ExposeData();
}
