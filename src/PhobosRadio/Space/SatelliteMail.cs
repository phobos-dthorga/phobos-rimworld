using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Identity;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// One piece of mail: what it is, from which home to which town or other home of the colony's (Radio 0.153.0), what carries it, and how far it has come.
/// Saved.
/// </summary>
public sealed class SatelliteMailItem : IExposable, IMailPiece, ILoadReferenceable
{
    public int id;
    public SatelliteMailDef? def;
    public MapParent? home;
    public Settlement? town;
    /// <summary>The colony's other home it goes to (Radio 0.153.0), instead of a town.</summary>
    public MapParent? otherHome;
    /// <summary>What it brings to the other home, made when it was sent: a copy of a book, a lesson, a set of drawings. Null for words and pictures.</summary>
    public Thing? content;
    /// <summary>What carries it now (Radio 0.583.0; before, three ticks): null is a satellite, or none yet.</summary>
    public MailRouteDef? route;
    public MailRouteDef Route => route ?? MailRouteDefOf.PhobosRadio_RouteSatellite;
    /// <summary>Whether it crosses the colony's microwave links now, with no satellite.</summary>
    public bool byMicrowave => route == MailRouteDefOf.PhobosRadio_RouteMicrowave;
    /// <summary>Whether it crosses by data radio (Radio 0.174.0 between two homes, 0.175.0 to a town), with no satellite.</summary>
    public bool byRadio => route == MailRouteDefOf.PhobosRadio_RouteDataRadio;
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

    /// <summary>A size of its own each way, in kilobytes (Radio 0.160.0: a round of joint research is as big as its work); nought for its kind's.</summary>
    public float kilobytes;
    /// <summary>A size of its own for the answer alone, set as it is written (Radio 0.222.0: a counsellor sends a letter, a voice or a video); nought for <see cref="kilobytes"/> or its kind's.</summary>
    public float replyKilobytes;
    /// <summary>How good a copy it is (Radio 0.635.0; docs/development/mail-and-data/files-and-sizes.md, DF6), as it was chosen when it was sent.</summary>
    public MailQuality quality;
    /// <summary>How good what it brings is beside the usual: 1 for normal.</summary>
    public float Worth => def?.LevelOf(quality)?.worth ?? 1f;
    /// <summary>What goes with it on the way there only, in kilobytes (Radio 0.165.0: a log or a picture a town asked for).</summary>
    public float attached;
    /// <summary>
    /// Goodwill its kind's own worker took when it was sent (Radio 0.220.0), beside what the kind's Def costs: a patient's readings to a neutral doctor. Kept with the
    /// piece so that exactly this comes back when it is called back before it has left (<see cref="SatelliteMail.Forgive(SatelliteMailItem)"/>).
    /// </summary>
    public int goodwillSpent;

    /// <summary>How urgent it is (Radio 0.184.0): the higher goes first on the air, and its answer is as urgent.</summary>
    public MailGrade grade;
    /// <summary>Where the way it is on has led so far: there, and from the answer on, back (Radio 0.184.0). Kept by <see cref="MailRoutes"/>.</summary>
    public List<MailPostmark> marks = new();
    /// <summary>The way it took there, in words (Radio 0.188.0): what an echo brings home.</summary>
    public string wayThere = "";

    // Radio 0.188.0 (docs/development/radio-mail.md, ML7 to ML11): by steps across the planet, which MailSteps moves on.
    /// <summary>Whether it goes by steps, held at places on the way.</summary>
    public bool bySteps => route == MailRouteDefOf.PhobosRadio_RouteSteps;
    /// <summary>The place that holds it now, with its name for when it is no more; null where its leg begins, and while nothing has held it.</summary>
    public WorldObject? held;
    public string heldName = "";
    /// <summary>How many places have held it on this leg.</summary>
    public int stops;
    /// <summary>The step it is on now; null while it waits.</summary>
    public MailStep? step;
    /// <summary>What comes next, as last thought about: never saved.</summary>
    internal List<MailStep>? plan;
    internal bool thinking;
    internal int nextLook;

    /// <summary>What one of the colony's own has written and this piece carries (Radio 0.189.0; docs/development/radio-mail.md, slice 3), whole. Null for every other kind, and once it has been read.</summary>
    public PhobosMessage? letter;
    /// <summary>Who or what it is about and what stays at home: the patient whose readings went.</summary>
    public Thing? about;
    /// <summary>Whatever else its kind needs to know it by (Radio 0.196.0): which letter it answers, and how.</summary>
    public string data = "";
    /// <summary>The letter in the colony's mail this piece answers, by its number; nought for none (Radio 0.266.0; docs/development/radio-mail-answers.md, MA41). Sent keeps it.</summary>
    public int answers;
    /// <summary>What came of it while it was opened (Radio 0.266.0, MA11): the letter it brings takes them, and Sent keeps them. Never saved: gathered and handed on in one go.</summary>
    internal readonly List<MailResult> results = new();

    public double RequestBits => (kilobytes > 0f ? kilobytes * 8000.0 : def?.RequestBits ?? 0) + attached * 8000.0;
    public double ReplyBits => replyKilobytes > 0f ? replyKilobytes * 8000.0 : kilobytes > 0f ? kilobytes * 8000.0 : def?.ReplyBits ?? 0;
    public double AnswerTicks => answerTicks;
    public bool OneWay => def is { oneWay: true };
    public MailStage Stage { get => stage; set => stage = value; }
    public double Done { get => done; set => done = value; }
    public double At { get => at; set => at = value; }
    public void Crossed(MailStage leg) => MailRoutes.Crossed(this, leg);

    /// <summary>Where it goes: the town, or the other home.</summary>
    public MapParent? Far => otherHome ?? town;

    /// <summary>The other home's map while it stands, for a piece between two homes.</summary>
    public Map? FarMap => otherHome is { HasMap: true } there && WorldPlaces.PlayersPlace(there.Map) ? there.Map : null;

    /// <summary>The colony it belongs to, while it stands; a home that has moved on (a gravship) leaves its mail to any other with a station.</summary>
    public Map? HomeMap => SatelliteMail.HomeOf(home, otherHome);

    public string GetUniqueLoadID() => "PhobosRadioMail_" + id;

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosMailId");
        Scribe_Defs.Look(ref def, "PhobosMailKind");
        Scribe_References.Look(ref home, "PhobosMailHome");
        Scribe_References.Look(ref town, "PhobosMailTown");
        Scribe_References.Look(ref otherHome, "PhobosMailOtherHome");
        Scribe_Deep.Look(ref content, "PhobosMailContent");
        Scribe_Defs.Look(ref route, "PhobosMailRoute");
        if (Scribe.mode == LoadSaveMode.LoadingVars && route == null)
        {
            // From before Radio 0.583.0.
            bool microwave = false, dataRadio = false, steps = false;
            Scribe_Values.Look(ref microwave, "PhobosMailByMicrowave");
            Scribe_Values.Look(ref dataRadio, "PhobosMailByRadio");
            Scribe_Values.Look(ref steps, "PhobosMailBySteps");
            if (microwave || dataRadio || steps) route = OldKinds.Route(microwave, dataRadio, steps);
        }
        Scribe_Values.Look(ref townName, "PhobosMailTownName", "?");
        Scribe_References.Look(ref satellite, "PhobosMailSatellite");
        Scribe_Values.Look(ref answerTicks, "PhobosMailAnswerTicks");
        Scribe_Values.Look(ref sentAt, "PhobosMailSentAt");
        Scribe_Values.Look(ref kilobytes, "PhobosMailKilobytes");
        Scribe_Values.Look(ref replyKilobytes, "PhobosMailReplyKilobytes");
        Scribe_Values.Look(ref attached, "PhobosMailAttached");
        Scribe_Values.Look(ref quality, "PhobosMailQuality");
        Scribe_Values.Look(ref goodwillSpent, "PhobosMailGoodwillSpent");
        Scribe_Values.Look(ref stage, "PhobosMailStage");
        Scribe_Values.Look(ref done, "PhobosMailDone");
        Scribe_Values.Look(ref at, "PhobosMailAt");
        Scribe_Values.Look(ref grade, "PhobosMailGrade");
        Scribe_Collections.Look(ref marks, "PhobosMailMarks", LookMode.Deep);
        marks ??= new List<MailPostmark>();
        Scribe_Values.Look(ref wayThere, "PhobosMailWayThere", "");
        Scribe_References.Look(ref held, "PhobosMailHeldAt");
        Scribe_Values.Look(ref heldName, "PhobosMailHeldName", "");
        Scribe_Values.Look(ref stops, "PhobosMailStops");
        Scribe_Deep.Look(ref step, "PhobosMailStep");
        Scribe_Deep.Look(ref letter, "PhobosMailLetter");
        if (Scribe.mode == LoadSaveMode.Saving && about is { Discarded: true }) about = null;
        Scribe_References.Look(ref about, "PhobosMailIsAbout", saveDestroyedThings: true);
        Scribe_Values.Look(ref data, "PhobosMailData", "");
        Scribe_Values.Look(ref answers, "PhobosMailAnswers");
    }
}

/// <summary>When a faction, or another home of the colony's, was last sent a kind of mail. Saved.</summary>
public sealed class SatelliteMailTurn : IExposable
{
    public SatelliteMailDef? def;
    public Faction? faction;
    public MapParent? home;
    public int tick;

    public void ExposeData()
    {
        Scribe_Defs.Look(ref def, "PhobosMailKind");
        Scribe_References.Look(ref faction, "PhobosMailFaction");
        Scribe_References.Look(ref home, "PhobosMailHome");
        Scribe_Values.Look(ref tick, "PhobosMailTick");
    }
}

/// <summary>What a piece of mail waits for, for the player's words.</summary>
public enum MailWait { Moving, NoStation, NoModem, NoSatellite, Silent, Pass, Memory, Turn, Writing, Channels, Microwave, Radio, NoRadio, Steps }

/// <summary>A home and a satellite, in the room that home's calls leave (Radio 0.150.0): asked once, when a piece is first there in a look.</summary>
sealed class HomeMailLink(WorldObject_PhobosSatellite satellite, Map home) : MailLink
{
    bool asked;
    SkyFigures? sky;
    DataRoom room;
    Thing? station;
    SkyGround? far;
    bool noted;

    public override SkyFigures? Sky
    {
        get
        {
            if (asked) return sky;
            asked = true;
            (sky, station, room, far) = SatelliteSky.Now(satellite, home);
            return sky;
        }
    }

    /// <summary>The far ground station it goes by in this look; null for the home's own antennas.</summary>
    public SkyGround? Far => far;

    /// <summary>Once something has crossed it in this look, its channels are held until the next.</summary>
    public void NoteIfUsed()
    {
        if (noted || BusyUntil <= 0 || sky == null || !room.Any) return;
        noted = true;
        int until = Find.TickManager.TicksGame + SatelliteMail.LookTicks * 2;
        SatelliteSky.Carry(satellite, far?.Site is WorldObject site ? site.Tile : home.Tile, until);
        // Test row 2010: a satellite carries for a home in orbit, by crosslink (Radio 0.258.0, OH3).
        if (far == null && SpacePath.InSpace(home.Tile) && Seen.Wants("radio.satellite-crosslink", null, satellite.Geostationary ? "geostationary" : "low"))
            Seen.Note("radio.satellite-crosslink", null, satellite.Label + " for " + home.Parent.Label, satellite.Geostationary ? "geostationary" : "low");
        // Radio 0.179.0: by a far ground station it goes on by microwave, and takes no channel at home.
        if (far is { Way: { } way })
        {
            Backbone.Carry(way, until);
            if (Seen.Wants("radio.ground-station-mail"))
                Seen.Note("radio.ground-station-mail", null, satellite.Label + " by " + far.Label + " for " + home.Parent.Label, null, new[] { new KeyValuePair<string, double>("links", way.Hops) });
            return;
        }
        if (station == null) return;
        double width = sky.Link.WidthAt(sky.Track, BusyUntil - satellite.LaunchedTick, sky.Choice);
        DataChannels.Note(station, width, room, "PhobosRadioMail_Crossing".Translate(satellite.Label.Named("CALL")).Resolve());
    }
}

/// <summary>
/// Mail by satellite (Radio 0.144.0; docs/development/radio-data-links.md, DL2, DL3, DL13 and DL17; the owner's "Go" of 3 Dec 2026, and "I think
/// satellites in particular will be key here"). A station sends something to a town; a satellite with a memory takes it up as it passes over home, gives it
/// to the town as it passes over there, and brings the answer back the same way. What is across stays across: a satellite that sets half-way goes on at
/// its next pass. What is aboard a satellite when it dies is lost (the owner's answer: data can be carried as a thing, and lost).
/// <para>Between the colony's own homes (Radio 0.153.0, the record's "What your own colonies send each other") the same satellites carry books, lessons,
/// drawings, letters and pictures; where microwave links join the two, those carry them at once instead. Since Radio 0.174.0 the two homes' own stations
/// carry them too, straight or through relays that carry data (<see cref="DataWays"/>), whenever that is sooner than a satellite or there is none. Since
/// Radio 0.175.0 a town's mail, and research together with one, go the same way (the owner's answer of 3 Dec 2026, "Yes, all of it").</para>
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
    /// <summary>How each kind was last chosen to be sent (Radio 0.635.0, DF6); one not in it goes as usual. Saved.</summary>
    static Dictionary<SatelliteMailDef, MailQuality> qualities = new();

    /// <summary>Goes up whenever a piece starts, moves on to its next leg or is gone, for whoever shows them (Radio 0.184.0).</summary>
    public static int Version { get; private set; }

    public static IReadOnlyList<SatelliteMailItem> Items => items;

    /// <summary>The kinds of mail there are, in their own order.</summary>
    public static IReadOnlyList<SatelliteMailDef> Kinds => kinds ??= DefDatabase<SatelliteMailDef>.AllDefsListForReading.OrderBy(kind => kind.order).ToList();

    public static void Clear()
    {
        items = new List<SatelliteMailItem>();
        turns = new List<SatelliteMailTurn>();
        qualities = new Dictionary<SatelliteMailDef, MailQuality>();
        nextId = 1;
        SatelliteSky.Clear();
        DataChannels.Begin();
        DataWays.Clear();
        PictureHolds.Clear();
        MailSteps.Clear();
        MailOrders.Clear();
        TownPrices.Clear();
        WorldPost.Clear();
        MailEyes.Clear();
        CodeBooks.Clear();
        Mailbags.Clear();
        MailTowns.Clear();
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref items, "PhobosRadioMailItems", LookMode.Deep);
        Scribe_Collections.Look(ref turns, "PhobosRadioMailTurns", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosRadioMailNextId", 1);
        Scribe_Collections.Look(ref qualities, "PhobosRadioMailQualities", LookMode.Def, LookMode.Value);
        MailSteps.ExposeData();
        MailOrders.ExposeData();
        TownPrices.ExposeData();
        WorldPost.ExposeData();
        MailEyes.ExposeData();
        CodeBooks.ExposeData();
        Mailbags.ExposeData();
        MailTowns.ExposeData();
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        items ??= new List<SatelliteMailItem>();
        turns ??= new List<SatelliteMailTurn>();
        qualities ??= new Dictionary<SatelliteMailDef, MailQuality>();
        items.RemoveAll(item => item?.def == null);
        turns.RemoveAll(turn => turn?.def == null || turn.faction == null && turn.home == null);
    }

    /// <summary>The map of a home while it stands; one that has moved on (a gravship) leaves what it had under way to any other with a station.</summary>
    public static Map? HomeOf(MapParent? home, MapParent? besides = null)
    {
        if (home is { HasMap: true }) return home.Map;
        Map? other = null;
        foreach (Map map in Find.Maps)
            if (WorldPlaces.PlayersPlace(map) && map.Parent != besides && (other == null || RadioNet.For(map).Stations.Count > 0)) other = map;
        return other;
    }

    // ---- Satellites ----

    /// <summary>Every satellite of the player's that carries mail, silent or not.</summary>
    public static IEnumerable<WorldObject_PhobosSatellite> Carriers()
    {
        foreach (WorldObject_PhobosSatellite satellite in Satellites.InOrbit())
            if (satellite.Payload.CarriesMail) yield return satellite;
    }

    /// <summary>Whether a station offers its mail button: a satellite that carries mail is up or could be built, a microwave link is aimed, or a home has a data modem, HF's, or a power line.</summary>
    public static bool Offered => BySatellite || Backbone.All.Count > 0 || DataWays.AnyHomeSends || WireWays.AnyHomeSends || HfMail.AnyHomeSends;

    /// <summary>Whether a satellite that carries mail is up, or could be built.</summary>
    public static bool BySatellite => RadioSatelliteDefOf.PhobosRadio_Satellites.IsFinished || Carriers().Any();

    /// <summary>The bits in a satellite's memory: whole pieces on their way down, and whole pieces that have begun to go up (their room is kept).</summary>
    public static double Held(WorldObject_PhobosSatellite satellite, SatelliteMailItem? besides = null)
    {
        double held = 0;
        foreach (SatelliteMailItem item in items)
            if (item != besides && (item.step?.satellite == satellite || item.satellite == satellite && MailRule.Aboard(item))) held += MailRule.Bits(item, item.Stage);
        return held;
    }

    /// <summary>The satellite that would have the answer home first, with when (a tick since the year nought), or null when none serves both places.</summary>
    static (WorldObject_PhobosSatellite Satellite, double Finish)? Best(SatelliteMailItem item, Map home, MapParent far)
    {
        (WorldObject_PhobosSatellite, double)? best = null;
        foreach (WorldObject_PhobosSatellite satellite in Carriers())
        {
            if (satellite.Dead || satellite.Payload.MemoryBits < System.Math.Max(item.RequestBits, item.ReplyBits)) continue;
            if (MailRule.Finish(item, satellite.LaunchedTick, Skies(satellite, home), Skies(satellite, far)) is not { } finish) continue;
            if (best == null || finish < best.Value.Item2) best = (satellite, finish);
        }
        return best;
    }

    /// <summary>What a satellite can carry for a home, by each of its grounds (Radio 0.179.0).</summary>
    internal static List<SkyFigures> Skies(WorldObject_PhobosSatellite satellite, Map home) => SatelliteSky.Grounds(satellite, home).ConvertAll(static ground => ground.Sky);

    /// <summary>What it can carry over a town, or for another home of the colony's.</summary>
    internal static List<SkyFigures> Skies(WorldObject_PhobosSatellite satellite, WorldObject? far) =>
        far is MapParent home && OwnHome(home) ? Skies(satellite, home.Map)
            : (far is Settlement { Destroyed: false } town ? SatelliteSky.Over(satellite, town) : far is { Destroyed: false } and IGroundSite site ? SatelliteSky.Over(satellite, site) : null) is { } sky
                ? new List<SkyFigures> { sky } : new List<SkyFigures>();

    /// <summary>Whether a home passes data to and from a satellite at all: by its own station, or by a far ground station.</summary>
    public static bool Serves(WorldObject_PhobosSatellite satellite, Map home) => SatelliteSky.Grounds(satellite, home).Count > 0;

    // ---- Microwave, between homes (Radio 0.153.0) ----

    /// <summary>The fastest way by microwave between two homes that both have a station with power, or null.</summary>
    public static BackboneWay? Way(Map home, MapParent? far) =>
        far != null && OwnHome(far) && Backbone.Fastest(home.Parent, far) is { Worth: > 0 } way && HasStation(home) && HasStation(far.Map) ? way : null;

    /// <summary>The way by data radio from a home to another that also has a station with power (Radio 0.174.0), or to a town that talks (Radio 0.175.0); or null.</summary>
    public static DataRadioWay? RadioWay(Map home, MapParent? far)
    {
        if (far == null || far == home.Parent || !HasStation(home)) return null;
        if (OwnHome(far)) return HasStation(far.Map) ? DataWays.Between(home, far) : null;
        // No farther than a call by VHF, UHF and relays is ever looked for.
        return far is Settlement { Destroyed: false, Faction: { } faction } town && FactionDoctors.Talks(faction)
            && SpacePath.GroundTilesApart(home.Tile, town.Tile, RadioRulesDef.Current) <= RadioRulesDef.Current.factionSearchTiles ? DataWays.Between(home, town) : null;
    }

    /// <summary>Whether a home is joined to a place with no satellite: by microwave, or by data radio.</summary>
    public static bool Joined(Map home, MapParent? far) => Way(home, far) != null || RadioWay(home, far) != null;

    /// <summary>Whether a map has a desk to work the mail at: a station with power, or (Radio 0.364.0) a colonist with a laptop and a radio (<see cref="LaptopDesks"/>).</summary>
    public static bool HasStation(Map map) => StationWorks(map) || LaptopDesks.At(map) != null;

    /// <summary>Whether a map has a station with power.</summary>
    public static bool StationWorks(Map map)
    {
        foreach (CompRadio station in RadioNet.For(map).Stations)
            if (RadioFlare.Works(station.parent)) return true;
        return false;
    }

    /// <summary>The bits such a way moves in a tick: its slowest link's slower way.</summary>
    internal static double BitsPerTick(BackboneWay way) => way.Worth * SkyFigures.SecondsPerTick;

    static double BitsPerTick(DataRadioWay way) => way.Slower * SkyFigures.SecondsPerTick;

    // ---- Sending ----

    /// <summary>Whether a place is a home of the colony's that stands now.</summary>
    public static bool OwnHome(MapParent far) => far is { HasMap: true } && WorldPlaces.PlayersPlace(far.Map);

    /// <summary>The colony's other homes, on the ground or in orbit (Radio 0.249.0), by name: whether anything can reach them is for <see cref="Refusal"/> to say.</summary>
    public static List<MapParent> Homes(Map home) =>
        Find.Maps.Where(map => map != home && WorldPlaces.PlayersPlace(map) && map.Parent != null).Select(map => map.Parent).OrderBy(there => there.Label).ToList();

    /// <summary>The kinds that can go to such a place: a town has its own, another home has its own.</summary>
    public static IEnumerable<SatelliteMailDef> KindsFor(MapParent far)
    {
        bool ours = OwnHome(far);
        return Kinds.Where(kind => kind.betweenHomes == ours && !kind.fromItsOwnWindow && !kind.asked);
    }

    /// <summary>What a town can be asked for (Radio 0.191.0).</summary>
    public static IEnumerable<SatelliteMailDef> Asked => Kinds.Where(static kind => kind.asked);

    /// <summary>
    /// The towns a home's mail could go to now: those that talk and that some mail satellite also passes over, or that data radio reaches; by the town's name.
    /// <paramref name="small"/>: what is small enough for HF, or may be held on the way (Radio 0.188.0): every town with an HF set too, or that a place with the colony's mail could pass it to.
    /// </summary>
    public static List<Settlement> Towns(Map home, bool small = false)
    {
        var found = new List<Settlement>();
        List<WorldObject_PhobosSatellite> serving = Carriers().Where(satellite => !satellite.Dead && Serves(satellite, home)).ToList();
        bool hf = small && (HfMail.Has(home.Parent) || MailPlaces.Holders.Count > 0);
        if (serving.Count == 0 && !DataWays.AnyHomeSends && !WireWays.AnyHomeSends && !hf) return found;
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (town.Faction is { } faction && FactionDoctors.Talks(faction)
                && (hf && HfMail.Has(town) || SettlementRadios.WorksSatellites(town) && serving.Any(satellite => SatelliteSky.Track(satellite, town.Tile) != null) || RadioWay(home, town) != null || WireWays.Joins(home, town)))
                found.Add(town);
        return found.OrderBy(town => town.Label).ToList();
    }

    // ---- How good a copy (Radio 0.635.0; docs/development/mail-and-data/files-and-sizes.md, DF6) ----

    /// <summary>How a kind is sent, as last chosen.</summary>
    public static MailQuality QualityOf(SatelliteMailDef def) => qualities.TryGetValue(def, out MailQuality quality) && def.LevelOf(quality) != null ? quality : MailQuality.Normal;

    public static void ChooseQuality(SatelliteMailDef def, MailQuality quality)
    {
        if (quality == MailQuality.Normal) qualities.Remove(def);
        else qualities[def] = quality;
        Version++;
    }

    /// <summary>How many times its usual size a kind is, as it would be sent now.</summary>
    static float SizeTimes(SatelliteMailDef def, MailQuality quality) => def.LevelOf(quality)?.size ?? 1f;

    /// <summary>What goes there and what comes back, in bits, as a kind would be sent now.</summary>
    public static double ThereBits(SatelliteMailDef def) => def.RequestBits * SizeTimes(def, QualityOf(def));
    public static double BackBits(SatelliteMailDef def) => def.oneWay ? 0 : def.ReplyBits * SizeTimes(def, QualityOf(def));

    /// <summary>The same in words: one size where nothing comes back.</summary>
    public static string SizesText(double there, double back) => back <= 0 ? RadioData.Size(there)
        : "PhobosRadioMail_PillSize".Translate(RadioData.Size(there).Named("THERE"), RadioData.Size(back).Named("BACK")).Resolve();

    /// <summary>A quality in a word.</summary>
    public static string QualityWord(MailQuality quality) => quality switch
    {
        MailQuality.Small => "PhobosRadioQuality_Small".Translate().Resolve(),
        MailQuality.Full => "PhobosRadioQuality_Full".Translate().Resolve(),
        _ => "PhobosRadioQuality_Normal".Translate().Resolve(),
    };

    /// <summary>What is different about a kind sent in a quality, in words.</summary>
    public static string QualityDoes(SatelliteMailDef def, MailQuality quality) => def.LevelOf(quality)?.does ?? "PhobosRadioQuality_AsUsual".Translate().Resolve();

    /// <summary>The qualities a kind may be sent in, the smallest first.</summary>
    public static IEnumerable<MailQuality> QualitiesOf(SatelliteMailDef def)
    {
        if (def.LevelOf(MailQuality.Small) != null) yield return MailQuality.Small;
        yield return MailQuality.Normal;
        if (def.LevelOf(MailQuality.Full) != null) yield return MailQuality.Full;
    }

    /// <summary>What sending a kind to a place in a quality comes to, in words: its size, when it would be done and by what, and what is different about it.</summary>
    public static string QualityText(SatelliteMailDef def, MailQuality quality, Map home, MapParent far)
    {
        float times = SizeTimes(def, quality);
        SatelliteMailItem draft = Draft(def, home, far, def.answerHours.Average * TownPost.AnswerShare(far), quality: quality);
        string sizes = SizesText(def.RequestBits * times, def.oneWay ? 0 : def.ReplyBits * times), does = QualityDoes(def, quality);
        return Soonest(draft, home, far, out MailRouteDef? route) is { } at && route != null
            ? "PhobosRadioQuality_Option".Translate(QualityWord(quality).CapitalizeFirst().Named("QUALITY"), sizes.Named("SIZE"), Mathf.Max(0, (int)(at - Find.TickManager.TicksAbs)).ToStringTicksToPeriod().Named("TIME"),
                route.label.Named("BY"), does.Named("DOES")).Resolve()
            : "PhobosRadioQuality_OptionNever".Translate(QualityWord(quality).CapitalizeFirst().Named("QUALITY"), sizes.Named("SIZE"), does.Named("DOES")).Resolve();
    }

    /// <summary>When a kind's answer would be home were it sent now, in ticks from now, counting how long such a town takes on average; null when never.</summary>
    public static int? Estimate(SatelliteMailDef def, Map home, MapParent far) => Estimate(Draft(def, home, far, def.answerHours.Average * TownPost.AnswerShare(far)), home, far);

    /// <summary>The same for a piece of a size of its own, with how long its town will take (Radio 0.160.0).</summary>
    public static int? Estimate(SatelliteMailDef def, Map home, MapParent far, float kilobytes, float answerHours) =>
        Estimate(Draft(def, home, far, answerHours, kilobytes), home, far);

    static int? Estimate(SatelliteMailItem draft, Map home, MapParent far)
    {
        return Soonest(draft, home, far) is { } at ? Mathf.Max(0, (int)(at - Find.TickManager.TicksAbs)) : null;
    }

    /// <summary>When a piece not yet on its way would be done, by whatever would carry it: the first route that always takes what it can, else the soonest of the rest.</summary>
    static double? Soonest(SatelliteMailItem draft, Map home, MapParent far) => Soonest(draft, home, far, out _);

    /// <summary>The same, and by which route.</summary>
    static double? Soonest(SatelliteMailItem draft, Map home, MapParent far, out MailRouteDef? by)
    {
        foreach (MailRouteDef route in MailRouteDef.InOrder)
            if (route.always && route.Worker.Finish(draft, home, far) is { } sure)
            {
                by = route;
                return sure;
            }
        double? best = null;
        by = null;
        foreach (MailRouteDef route in MailRouteDef.InOrder)
            if (!route.always && route.Worker.Finish(draft, home, far) is { } at && (best == null || at < best)) (best, by) = (at, route);
        return best;
    }

    /// <summary>When a piece's answer would be home were it this big and written now, in ticks from now; null when never, or while it cannot be said yet (Radio 0.222.0).</summary>
    public static int? EstimateBack(SatelliteMailItem item, float answerKilobytes)
    {
        if (item.def is not { } def || item.HomeMap is not { } home || item.Far is not { } far) return null;
        SatelliteMailItem draft = Draft(def, home, far, 0f);
        (draft.replyKilobytes, draft.Stage, draft.grade) = (answerKilobytes, MailStage.UpFromTown, item.grade);
        return Estimate(draft, home, far);
    }

    /// <summary>Gives an answer its size as it is written, and has what carries it chosen again: what would do for two kilobytes may not for twenty thousand.</summary>
    public static void SizeAnswer(SatelliteMailItem item, float answerKilobytes)
    {
        item.replyKilobytes = answerKilobytes;
        item.chosenTick = -99999;
    }

    internal static double? RadioFinish(SatelliteMailItem item, Map home, MapParent far) =>
        RadioWay(home, far) is { } way ? MailRule.FinishDirect(item, BitsPerTick(way)) : null;

    /// <summary>The same by a satellite, whichever would have it home first.</summary>
    internal static double? BestFinish(SatelliteMailItem item, Map home, MapParent far) => Best(item, home, far)?.Finish;

    /// <summary>When a piece would be done from its leg's start by data radio or a satellite, whichever is sooner: what going by steps has to better (Radio 0.188.0).</summary>
    internal static double? OtherFinish(SatelliteMailItem item, Map home, MapParent far)
    {
        double done = item.Done;
        item.Done = 0;
        double? finish = null;
        foreach (MailRouteDef route in MailRouteDef.InOrder)
            if (!route.always && route != MailRouteDefOf.PhobosRadio_RouteSteps) finish = Sooner(finish, route.Worker.Finish(item, home, far));
        item.Done = done;
        return finish;
    }

    static double? Sooner(double? a, double? b) => a is not { } first ? b : b is not { } second ? a : System.Math.Min(first, second);

    static SatelliteMailItem Draft(SatelliteMailDef def, Map home, MapParent far, float answerHours, float kilobytes = 0f, float attached = 0f, MailQuality? quality = null)
    {
        SatelliteMailItem draft = Drafted(def, home, far, answerHours, kilobytes, attached);
        // Radio 0.635.0 (DF6): a kind sent small or full is that much smaller or larger each way. One with a size of its own has been sized by whoever sends it.
        draft.quality = quality ?? QualityOf(def);
        if (kilobytes <= 0f && def.LevelOf(draft.quality) is { } level) (draft.kilobytes, draft.replyKilobytes) = (def.requestKilobytes * level.size, def.oneWay ? 0f : def.replyKilobytes * level.size);
        return draft;
    }

    static SatelliteMailItem Drafted(SatelliteMailDef def, Map home, MapParent far, float answerHours, float kilobytes, float attached) => new()
    {
        kilobytes = kilobytes, attached = attached, def = def, home = home.Parent, town = OwnHome(far) ? null : far as Settlement, otherHome = OwnHome(far) ? far : null, townName = far.Label, answerTicks = answerHours * GenDate.TicksPerHour, sentAt = Find.TickManager.TicksAbs, At = Find.TickManager.TicksAbs,
    };

    /// <summary>
    /// Why a home cannot send anything now, or null. What is asked for is counted by itself (Radio 0.191.0), so that a list of orders leaves room for a letter; a kind that
    /// keeps a limit of its own is not counted at all (Radio 0.222.0, <see cref="SatelliteMailDef.uncounted"/>).
    /// </summary>
    public static string? HomeRefusal(Map home, bool asking = false) => StationRefusal(home) ?? (items.Count(item => item.letter == null && item.def is { uncounted: false } def && def.asked == asking && item.HomeMap == home) >= MostUnderWay
        ? "PhobosRadioMail_TooMany".Translate(MostUnderWay.Named("MOST")).Resolve() : null);

    /// <summary>
    /// Why a home cannot send anything at all, however little is under way, or null. A home in orbit sends as one on the ground does since Radio 0.249.0
    /// (docs/development/radio-from-orbit.md, OH2): what reaches it is for the ways to say.
    /// </summary>
    static string? StationRefusal(Map home) => !HasStation(home) ? "PhobosRadioMail_NoStation".Translate().Resolve() : null;

    static string? HomeRefusal(Map home, SatelliteMailDef def) => def.uncounted ? StationRefusal(home) : HomeRefusal(home, def.asked);

    /// <summary>Why no satellite serves a home now, or null. Another home joined to it by microwave needs none.</summary>
    public static string? SatelliteRefusal(Map home)
    {
        // Radio 0.258.0 (radio-from-orbit.md, OH3): a home in orbit is served by crosslink, as a home on the ground by its passes.
        if (!Carriers().Any(satellite => !satellite.Dead)) return "PhobosRadioMail_NoSatellite".Translate().Resolve();
        List<WorldObject_PhobosSatellite> working = Carriers().Where(satellite => !satellite.Dead).ToList();
        if (working.Any(satellite => Serves(satellite, home))) return null;
        // Radio 0.153.1: what keeps the one nearest to working from it, and what helps.
        WorldObject_PhobosSatellite? nearest = null;
        SkyWhy? least = null;
        foreach (WorldObject_PhobosSatellite satellite in working)
            if (SatelliteSky.WhyNot(satellite, home) is { } why && (least == null || Order(why) < Order(least))) (nearest, least) = (satellite, why);
        return nearest == null || least == null ? "PhobosRadioMail_NonePasses".Translate().Resolve() : Advice(nearest, least);

        static double Order(SkyWhy why) => why.Station == null ? double.PositiveInfinity : why.ShortDb;
    }

    static string Db(double decibels) => System.Math.Max(1, System.Math.Ceiling(decibels)).ToString("0");

    /// <summary>Why a satellite cannot talk to a home, in one short line (Radio 0.153.1).</summary>
    public static string WhyText(WorldObject_PhobosSatellite satellite, Map home)
    {
        if (SatelliteSky.Track(satellite, home.Tile) == null) return "PhobosRadioMail_RowNever".Translate().Resolve();
        if (!HasStation(home)) return "PhobosRadioMail_NoStation".Translate().Resolve();
        if (SatelliteSky.WhyNot(satellite, home) is not { } why) return "PhobosRadioMail_RowNoLink".Translate().Resolve();
        NamedArgument db = Db(why.ShortDb).Named("DB");
        return why.Fault switch
        {
            SkyFault.NoAntenna => "PhobosRadioMail_RowNoAntenna".Translate(SatelliteSky.BandsText(satellite).Named("BANDS")).Resolve(),
            SkyFault.MachineNoise => "PhobosRadioMail_RowNoise".Translate(db).Resolve(),
            SkyFault.Jamming => "PhobosRadioMail_RowJammed".Translate(db).Resolve(),
            SkyFault.TooWeak => "PhobosRadioMail_RowWeak".Translate(db).Resolve(),
            _ => "PhobosRadioMail_RowNoLink".Translate().Resolve(),
        };
    }

    /// <summary>The same at length, with the station that comes nearest and what would help.</summary>
    static string Advice(WorldObject_PhobosSatellite satellite, SkyWhy why)
    {
        NamedArgument call = satellite.Label.Named("CALL"), station = (why.Station?.LabelCap ?? "?").Named("STATION"), db = Db(why.ShortDb).Named("DB");
        if (Seen.Wants("radio.sky-fault", why.Station, why.Fault.ToString()))
            Seen.Note("radio.sky-fault", why.Station, satellite.Label, why.Fault.ToString(),
                new[] { new KeyValuePair<string, double>("shortDb", why.ShortDb), new KeyValuePair<string, double>("noiseDb", why.NoiseDb) });
        switch (why.Fault)
        {
            case SkyFault.NoAntenna: return "PhobosRadioMail_WhyNoAntenna".Translate(call, SatelliteSky.BandsText(satellite).Named("BANDS")).Resolve();
            case SkyFault.MachineNoise: return "PhobosRadioMail_WhyNoise".Translate(call, station, db).Resolve()
                + (why.AlongGround ? " " + "PhobosRadioSky_LooksAlong".Translate().Resolve() : "");
            case SkyFault.Jamming: return "PhobosRadioMail_WhyJammed".Translate(call, station, db).Resolve();
            case SkyFault.TooWeak:
                string text = "PhobosRadioMail_WhyWeak".Translate(call, station, db).Resolve();
                if (why.AlongGround) text += " " + "PhobosRadioSky_LooksAlong".Translate().Resolve();
                return why.NoiseDb < 3 ? text : text + " " + "PhobosRadioMail_WhyWeakNoise".Translate(Db(why.NoiseDb).Named("DB")).Resolve();
            default: return "PhobosRadioMail_RowNoLink".Translate().Resolve();
        }
    }

    /// <summary>A reason of the kind's own why it cannot go, or null. One whose worker has a fault is not sent (Radio 0.227.0).</summary>
    internal static string? OwnRefusal(SatelliteMailDef def, Map home, MapParent far)
    {
        string? why = OthersCode.Ask(def, () => def.Worker.Refusal(home, far), null);
        return OthersCode.Rests(def) ? "PhobosRadioMail_Faulty".Translate().Resolve() : why;
    }

    /// <summary>Whoever waits for a piece is told that it will not come, and Sent keeps it. A fault in that holds up no other mail.</summary>
    static void TellLost(SatelliteMailItem item, MailSentState state = MailSentState.Lost)
    {
        if (item.def is { } def) OthersCode.Run(def, () => def.Worker.Lost(item));
        KeepSent(item, state);
    }

    /// <summary>
    /// Sent keeps a piece the colony sent, once it is let go (Radio 0.266.0; docs/development/radio-mail-answers.md, MA40): what, to whom, by which way, how it ended and what came of
    /// it. A letter one of the colony's own wrote to it is not the colony's sending, and is not kept. Cost: one small record, when a piece is let go.
    /// </summary>
    static void KeepSent(SatelliteMailItem item, MailSentState state)
    {
        if (item.letter != null || item.def is not { } def) return;
        PhobosMail.KeepSent(new MailSent
        {
            piece = item.id, what = item.content?.LabelNoCount.CapitalizeFirst() ?? def.LabelCap.ToString(), kindName = def.defName, to = item.townName, place = item.Far, home = item.home,
            sentAt = item.sentAt, endedAt = Find.TickManager.TicksAbs, way = item.marks.Count > 1 ? MailRoutes.Text(item.marks) : MailRoutes.WayOf(item).LabelCap.ToString(), state = state,
            answers = item.answers, results = item.results.ToList(),
            kilobytesThere = (float)(item.RequestBits / 8000.0), kilobytesBack = item.OneWay || state != MailSentState.Answered ? 0f : (float)(item.ReplyBits / 8000.0),
        });
    }

    /// <summary>Why this kind cannot go to this town, or this other home, now; or null.</summary>
    public static string? Refusal(SatelliteMailDef def, Map home, MapParent far) => Refusal(def, home, far, null, estimated: false);

    /// <summary>
    /// The same, for a caller that has just had <see cref="Estimate(SatelliteMailDef, Map, MapParent)"/> answer for this kind, home and place: it is not worked out a second
    /// time (Radio 0.480.1; the owner's recording of 15 Dec 2026, where the mail's list of kinds asked it twice for each kind).
    /// </summary>
    public static string? Refusal(SatelliteMailDef def, Map home, MapParent far, int? estimate) => Refusal(def, home, far, estimate, estimated: true);

    static string? Refusal(SatelliteMailDef def, Map home, MapParent far, int? estimate, bool estimated)
    {
        if (HomeRefusal(home, def) is { } why) return why;
        if (OwnHome(far)) return HomeToHomeRefusal(def, home, far);
        if (NoWayAtAll(home, far) is { } none) return none;
        if (far is not Settlement town) return "PhobosRadioMail_WillNotTalk".Translate(far.LabelCap.Named("TOWN")).Resolve();
        if (town.Destroyed || town.Faction is not { } faction || !FactionDoctors.Talks(faction)) return "PhobosRadioMail_WillNotTalk".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (TurnRefusal(def, town, faction) is { } turn) return turn;
        return (estimated ? estimate : Estimate(def, home, town)) == null ? NoEstimate(ThereBits(def), BackBits(def), home, town) ?? "PhobosRadioMail_NoneServesBoth".Translate(town.LabelCap.Named("TOWN")).Resolve() : OwnRefusal(def, home, town);
    }

    /// <summary>Why a town's faction would not be asked for this kind now, whatever carries it: their goodwill, or that it is too soon. Or null.</summary>
    internal static string? TurnRefusal(SatelliteMailDef def, Settlement town, Faction faction)
    {
        if (def.goodwillCost > 0 && faction.PlayerGoodwill - def.goodwillCost < RadioRulesDef.Current.factionGoodwillFloor)
            return "PhobosRadioMail_GoodwillLow".Translate(faction.Name.Named("FACTION"), def.goodwillCost.Named("COST")).Resolve();
        int wait = WaitTicks(def, town);
        return wait <= 0 ? null : (def.perTown ? "PhobosRadioAsk_TooSoon" : "PhobosRadioMail_TooSoon").Translate((def.perTown ? town.LabelCap : faction.Name).Named("FACTION"), wait.ToStringTicksToPeriod().Named("TIME")).Resolve();
    }

    /// <summary>What to say of a place the mail could go to by HF, where it has no time to give: that the hours are being worked out, or that this is too big for HF. Or null (Radio 0.188.0).</summary>
    static string? NoEstimate(double there, double back, Map home, MapParent far)
    {
        if (!HfMail.Has(home.Parent) || !HfMail.Has(far)) return null;
        if (!HfMail.Fits(System.Math.Max(there, back))) return "PhobosRadioSteps_TooBig".Translate(RadioData.Size(HfMail.LargestKilobytes * 8000.0).Named("MOST")).Resolve();
        return MailSteps.StillThinking ? "PhobosRadioSteps_ThinkingFirst".Translate().Resolve() : "PhobosRadioSteps_NeverOpen".Translate(far.LabelCap.Named("TOWN")).Resolve();
    }

    /// <summary>Whether mail between a home and a place may go by steps: by HF, along a power line, or by whoever holds it on the way. Whether it would ever get there is for <see cref="Estimate(SatelliteMailDef, Map, MapParent)"/>.</summary>
    public static bool MayStep(Map home, MapParent far) => MailPlaces.Holders.Count > 0 || WireWays.Joins(home, far) || HfMail.Has(home.Parent) && HfMail.Has(far);

    /// <summary>
    /// Why a home in orbit has no way for its mail (Radio 0.249.0; docs/development/radio-from-orbit.md, OH2): it goes down by data radio to what is in sight below, or by
    /// steps through a place chosen to hold it. No satellite serves a home in orbit before OH3, and HF's sky is beneath it.
    /// </summary>
    static string OrbitRefusal() => "PhobosRadioMail_FromOrbit".Translate().Resolve();

    /// <summary>Why nothing at all would take mail to a town: no satellite serves this home, and no data radio or HF reaches the town. Or null.</summary>
    internal static string? NoWayAtAll(Map home, MapParent far) =>
        RadioWay(home, far) != null || MayStep(home, far) || SatelliteRefusal(home) is null ? null
            : SpacePath.InSpace(home.Tile) ? OrbitRefusal() : SatelliteRefusal(home) + " " + "PhobosRadioMail_OrByRadio".Translate().Resolve();

    static string? HomeToHomeRefusal(SatelliteMailDef def, Map home, MapParent far)
    {
        if (!HasStation(far.Map)) return "PhobosRadioHomes_NoStationThere".Translate(far.LabelCap.Named("HOME")).Resolve();
        if (HomeTurnRefusal(def, far) is { } turn) return turn;
        return Estimate(def, home, far) == null ? NoEstimate(ThereBits(def), BackBits(def), home, far) ?? "PhobosRadioHomes_NoWay".Translate(far.LabelCap.Named("HOME")).Resolve() : OwnRefusal(def, home, far);
    }

    /// <summary>Why a kind cannot go to another home yet, whatever carries it, or null.</summary>
    internal static string? HomeTurnRefusal(SatelliteMailDef def, MapParent far) =>
        WaitTicks(def, far) is > 0 and var wait ? "PhobosRadioHomes_TooSoon".Translate(far.LabelCap.Named("HOME"), wait.ToStringTicksToPeriod().Named("TIME")).Resolve() : null;

    static bool SameTurn(SatelliteMailTurn turn, SatelliteMailDef? def, MapParent? far) =>
        turn.def == def && far != null && (OwnHome(far) || def is { perTown: true } ? turn.home == far : turn.faction != null && turn.faction == far.Faction);

    /// <summary>When a place was last sent a kind, in game ticks, or null.</summary>
    public static int? LastSent(SatelliteMailDef def, MapParent far) => turns.FirstOrDefault(turn => SameTurn(turn, def, far))?.tick;

    static int WaitTicks(SatelliteMailDef def, MapParent far) =>
        turns.FirstOrDefault(turn => SameTurn(turn, def, far)) is { } last
            ? last.tick + (int)(def.everyDays * GenDate.TicksPerDay) - Find.TickManager.TicksGame : 0;

    /// <summary>
    /// Hands a piece to the station: it goes up at the next pass, with nobody at the desk, or by microwave at once. <paramref name="chosen"/> is what is sent,
    /// for a kind that has a choice of things (<see cref="SatelliteMailWorker.Choices"/>).
    /// </summary>
    /// <param name="quiet">With no line at the top of the screen: one of several asked for together, or a standing order.</param>
    /// <param name="answers">The number of the letter it answers, from the reply sheet (Radio 0.267.0, MA8); nought for none.</param>
    /// <param name="data">What its kind's worker reads when it arrives, such as the reply it is (Radio 0.267.0).</param>
    /// <returns>The piece handed over, or null when nothing went.</returns>
    public static SatelliteMailItem? Send(SatelliteMailDef def, Map home, MapParent far, Thing? chosen = null, MailGrade grade = MailGrade.Routine, bool quiet = false, int answers = 0, string data = "")
    {
        if (Refusal(def, home, far) is { } why)
        {
            Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
            return null;
        }
        bool ours = OwnHome(far);
        // Radio 0.268.0 (MA14): a town that knows the colony answers a fifth sooner.
        SatelliteMailItem item = Draft(def, home, far, def.answerHours.RandomInRange * TownPost.AnswerShare(far));
        item.grade = grade;
        item.answers = answers;
        if (data.Length > 0) item.data = data;
        // What was chosen may have burned or left since the list was drawn: then there is nothing to send.
        // Somebody's own troubles are held against the body they live in, whichever they are awake in as they write.
        if (chosen != null && def.Worker.ChoiceStays) item.about = def.Worker is SatelliteMailTherapy && chosen is Pawn who ? Persons.Home(who) ?? who : chosen;
        else if (chosen != null && (item.content = def.Worker.Pack(chosen, home)) == null) return null;
        HandOver(item, home, far);
        TakeTurn(def, far);
        MailTowns.Wrote(far);
        if (ours) def.Worker.SentHome(item, home, far.Map);
        else if (far is Settlement town) def.Worker.Sent(item, home, town);
        string text = item.Route.Worker.SentText(item, far);
        RadioLog.Add(LogKind(item), text);
        if (!quiet) Messages.Message(text, new GlobalTargetInfo(far), MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.mail-sent", null, def.defName)) Seen.Note("radio.mail-sent", null, far.LabelCap + " by " + CarrierOf(item), def.defName);
        if (item.quality != MailQuality.Normal && Seen.Wants("radio.mail-quality", null, item.quality.ToString()))
            Seen.Note("radio.mail-quality", null, def.label + " to " + far.LabelCap + " by " + CarrierOf(item), item.quality.ToString(), new[] { new KeyValuePair<string, double>("kilobytes", item.RequestBits / 8000.0),
                new KeyValuePair<string, double>("times", item.RequestBits / def.RequestBits) });
        return item;
    }

    /// <summary>It is their turn now, and they are asked for what it costs.</summary>
    internal static void TakeTurn(SatelliteMailDef def, MapParent far)
    {
        bool ours = OwnHome(far);
        Faction? faction = ours ? null : far.Faction;
        turns.RemoveAll(turn => SameTurn(turn, def, far));
        if (def.everyDays > 0f) turns.Add(new SatelliteMailTurn { def = def, faction = faction, home = ours || def.perTown ? far : null, tick = Find.TickManager.TicksGame });
        if (def.goodwillCost > 0 && faction != null)
            faction.TryAffectGoodwillWith(Faction.OfPlayer, -def.goodwillCost, canSendMessage: true, canSendHostilityLetter: false,
                reason: SatelliteMailDefOf.PhobosRadio_MailBySatellite);
    }

    /// <summary>A piece that somebody's hands will carry (Radio 0.197.0, ML13): it is in no list of these, and nothing here moves it.</summary>
    internal static SatelliteMailItem ForBag(SatelliteMailDef def, Map home, MapParent far)
    {
        SatelliteMailItem item = Draft(def, home, far, 0f);
        item.id = nextId++;
        return item;
    }

    /// <summary>Puts a piece with the rest, and chooses what will carry it.</summary>
    static void HandOver(SatelliteMailItem item, Map home, MapParent far)
    {
        item.id = nextId++;
        // The order on the air (Radio 0.184.0): the more urgent before the less, and of one grade whoever came first.
        items.Insert(MailboxRule.PlaceOf(items.ConvertAll(static other => other.grade), item.grade), item);
        // Whoever the colony writes to may write back, and is no stranger.
        if (item.letter == null) RadioMail.Know(far);
        // Test row 1981: mail sent from a home in orbit, and by what (Radio 0.249.0).
        if (SpacePath.InSpace(home.Tile) && Seen.Wants("radio.mail-from-orbit", null, CarrierOf(item)))
            Seen.Note("radio.mail-from-orbit", null, home.Parent.LabelCap + " to " + far.LabelCap + " by " + CarrierOf(item), CarrierOf(item));
        Version++;
        // Radio 0.188.0: by steps where that is sooner; one that can set out at once does.
        Taken(item, home);
    }

    /// <summary>The route that has a piece now: each is asked in order, and the first that takes it has it. One that takes a piece from another begins its leg again.</summary>
    static MailRouteDef? Taken(SatelliteMailItem item, Map? home)
    {
        foreach (MailRouteDef route in MailRouteDef.InOrder)
        {
            // A step may have brought it home.
            if (item.Stage == MailStage.Home) return null;
            MailRouteDef asked = route;
            if (!(route.Ours ? route.Worker.Takes(item, home) : OthersCode.Ask(route, () => asked.Worker.Takes(item, home), false))) continue;
            if (item.Route != route) Give(item, route);
            return route;
        }
        return null;
    }

    static void Give(SatelliteMailItem item, MailRouteDef route)
    {
        (item.route, item.satellite, item.chosenTick) = (route, null, -99999);
        if (item.Stage != MailStage.Answering) item.Done = 0;
        Version++;
    }

    /// <summary>
    /// Sends a town a piece of a size of its own, for a kind that keeps its own rules about when it may go (Radio 0.160.0: a round of joint research). The
    /// piece, or null when nothing would bring an answer back, or this home has too much under way. <paramref name="attached"/> goes there only.
    /// </summary>
    public static SatelliteMailItem? SendSized(SatelliteMailDef def, Map home, Settlement town, float kilobytes, float answerHours, float attached = 0f) =>
        SizedRefusal(def, home, town, kilobytes, answerHours, attached) != null ? null : HandOverSized(Draft(def, home, town, answerHours, kilobytes, attached), home, town);

    /// <summary>
    /// The town's answer to what reached it some other way (Radio 0.168.0: research papers brought by road), of a size of its own: it goes up from the town as any answer
    /// does. Null when nothing would bring it, or the home could take no more.
    /// </summary>
    public static SatelliteMailItem? SendBack(SatelliteMailDef def, Map home, Settlement town, float kilobytes)
    {
        SatelliteMailItem Answer()
        {
            SatelliteMailItem item = Draft(def, home, town, 0f, kilobytes);
            item.Stage = MailStage.UpFromTown;
            return item;
        }
        return SizedRefusal(Answer(), home, town) != null ? null : HandOverSized(Answer(), home, town);
    }

    static SatelliteMailItem HandOverSized(SatelliteMailItem item, Map home, Settlement town)
    {
        SatelliteMailDef def = item.def!;
        HandOver(item, home, town);
        if (Seen.Wants("radio.mail-sent", null, def.defName)) Seen.Note("radio.mail-sent", null, town.LabelCap + " by " + CarrierOf(item), def.defName);
        return item;
    }

    /// <summary>Why such a piece cannot go to a town now, or null.</summary>
    public static string? SizedRefusal(SatelliteMailDef def, Map home, Settlement town, float kilobytes, float answerHours, float attached = 0f) =>
        SizedRefusal(Draft(def, home, town, answerHours, kilobytes, attached), home, town);

    /// <summary>The same for a piece whose two ways are not alike, and when its answer would be home were it sent now, in ticks from now (Radio 0.635.0).</summary>
    public static string? SizedRefusal(SatelliteMailDef def, Map home, Settlement town, float kilobytesThere, float kilobytesBack, float answerHours, out int? takes)
    {
        SatelliteMailItem draft = Draft(def, home, town, answerHours, kilobytesThere);
        draft.replyKilobytes = kilobytesBack;
        return SizedRefusal(draft, home, town, out takes);
    }

    static string? SizedRefusal(SatelliteMailItem draft, Map home, Settlement town) => SizedRefusal(draft, home, town, out _);

    static string? SizedRefusal(SatelliteMailItem draft, Map home, Settlement town, out int? takes)
    {
        takes = null;
        if ((draft.def is { uncounted: true } ? StationRefusal(home) : HomeRefusal(home)) is { } why) return why;
        if (NoWayAtAll(home, town) is { } none) return none;
        if (town.Destroyed || town.Faction is not { } faction || !FactionDoctors.Talks(faction)) return "PhobosRadioMail_WillNotTalk".Translate(town.LabelCap.Named("TOWN")).Resolve();
        return (takes = Estimate(draft, home, town)) == null ? NoEstimate(draft.RequestBits, draft.ReplyBits, home, town) ?? "PhobosRadioMail_NoneServesBoth".Translate(town.LabelCap.Named("TOWN")).Resolve() : null;
    }

    // ---- What our own people write (Radio 0.189.0) ----

    static SatelliteMailItem Enclosing(PhobosMessage letter, Map home, MapParent far)
    {
        SatelliteMailItem item = Draft(RoadDefOf.PhobosRadio_OwnPost, home, far, 0f, letter.kilobytes);
        (item.letter, item.grade) = (letter, letter.grade);
        return item;
    }

    /// <summary>One home of the colony's reports to another: its letter goes as any mail between homes does, and is in the mail there when it has come.</summary>
    internal static void SendReport(PhobosMessage letter, Map from, MapParent to)
    {
        letter.isSealed = CodeBooks.Between(from.Parent, to);
        HandOver(Enclosing(letter, from, to), from, to);
    }

    /// <summary>Whether a home's last report still lies there, with nothing to take it: another would only lie beside it.</summary>
    internal static bool ReportWaits(Map from) => items.Any(item => item.letter != null && item.otherHome != null && item.home == from.Parent && item.Stage == MailStage.UpFromHome && !MailSteps.Left(item) && item.Done <= 0);

    /// <summary>
    /// A letter left at a place that passes the colony's mail on: it goes home from there by steps, as any piece held there does. Its postmarks so far are the letter's own.
    /// </summary>
    internal static void LeaveAt(PhobosMessage letter, WorldObject place, Map home)
    {
        var item = new SatelliteMailItem
        {
            id = nextId++, def = RoadDefOf.PhobosRadio_OwnPost, home = home.Parent, townName = letter.from, kilobytes = letter.kilobytes, grade = letter.grade, letter = letter, marks = letter.marks.ToList(),
            sentAt = Find.TickManager.TicksAbs, At = Find.TickManager.TicksAbs, Stage = MailStage.UpFromTown, route = MailRouteDefOf.PhobosRadio_RouteSteps, held = place, heldName = place.LabelCap,
        };
        items.Insert(MailboxRule.PlaceOf(items.ConvertAll(static other => other.grade), item.grade), item);
        Version++;
    }

    /// <summary>What it carried is read at a home, with the way it came.</summary>
    static void Open(SatelliteMailItem item, Map home)
    {
        if (item.letter is not { } letter) return;
        item.letter = null;
        letter.marks = item.marks.ToList();
        OwnPost.Deliver(letter, home);
    }

    static string CarrierOf(SatelliteMailItem item) => item.Route.Worker.Carrier(item);

    internal static RadioLogKind LogKind(SatelliteMailItem item) => item.def is { betweenHomes: true } ? RadioLogKind.Talk : RadioLogKind.Diplomacy;

    static void Choose(SatelliteMailItem item, Map home, MapParent far)
    {
        item.chosenTick = Find.TickManager.TicksGame;
        // With no power at home for the moment nothing serves both places: the one chosen before still stands.
        item.satellite = Best(item, home, far)?.Satellite ?? item.satellite;
    }

    /// <summary>Lets a piece go that has not left the ground yet; what is aboard or with the town cannot be called back.</summary>
    public static bool CanCancel(SatelliteMailItem item) => item.letter == null && item.Stage == MailStage.UpFromHome && !MailSteps.Left(item);

    public static void Cancel(SatelliteMailItem item)
    {
        if (!CanCancel(item)) return;
        items.Remove(item);
        Version++;
        GiveBack(item);
        TellLost(item, MailSentState.CalledBack);
        Forgive(item);
        Messages.Message("PhobosRadioMail_Cancelled".Translate().Resolve(), MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.mail-called-back")) Seen.Note("radio.mail-called-back", null, item.def?.label + ", " + item.townName);
    }

    /// <summary>Nothing was asked of them after all, or they had nothing to give, so nothing is owed: the goodwill comes back and they may be written to at once.</summary>
    internal static void Forgive(SatelliteMailItem item)
    {
        Forgive(item.def, item.Far);
        // What its own worker took comes back too (Radio 0.220.0): before, a patient's readings called back cost their goodwill all the same.
        if (item.goodwillSpent <= 0 || item.Far is not Settlement { Faction: { } faction }) return;
        faction.TryAffectGoodwillWith(Faction.OfPlayer, item.goodwillSpent, canSendMessage: false, canSendHostilityLetter: false, reason: SatelliteMailDefOf.PhobosRadio_MailBySatellite);
        if (Seen.Wants("radio.mail-goodwill-back")) Seen.Note("radio.mail-goodwill-back", null, item.def?.label + ", " + faction.Name + ": " + item.goodwillSpent, null, new[] { new KeyValuePair<string, double>("goodwill", item.goodwillSpent) });
        item.goodwillSpent = 0;
    }

    internal static void Forgive(SatelliteMailDef? def, MapParent? far)
    {
        turns.RemoveAll(turn => SameTurn(turn, def, far));
        if (def is { goodwillCost: > 0 } && far is Settlement { Faction: { } faction } && !OwnHome(far))
            faction.TryAffectGoodwillWith(Faction.OfPlayer, def.goodwillCost, canSendMessage: false, canSendHostilityLetter: false,
                reason: SatelliteMailDefOf.PhobosRadio_MailBySatellite);
    }

    /// <summary>What was made to be sent, for a piece that will not be: back at home if its kind took the thing itself, else gone.</summary>
    internal static void GiveBack(SatelliteMailItem item)
    {
        if (item.content is not { } content) return;
        item.content = null;
        if (item.def is { sendingTakesIt: true } && item.HomeMap is { } home) HomePrinting.Place(content, home);
        else content.Destroy();
    }

    // ---- Moving ----

    static readonly Dictionary<(int Satellite, PlanetTile Tile), MailLink> links = new();
    static readonly MailLink NoLink = new();

    /// <summary>The pieces of the look under way. Never saved.</summary>
    static readonly List<SatelliteMailItem> looking = new();

    /// <summary>Moves every piece on to now. Called every <see cref="LookTicks"/>.</summary>
    public static void Look()
    {
        if (items.Count == 0) return;
        double now = Find.TickManager.TicksAbs;
        links.Clear();
        crossing.Clear();
        DataChannels.Begin();
        Lose();
        for (int i = items.Count - 1; i >= 0; i--)
        {
            SatelliteMailItem item = items[i];
            // Radio 0.188.0: an answer that has left where it was written comes home, whatever has become of the place.
            if (item.Stage == MailStage.UpFromTown && MailSteps.Left(item)) continue;
            // While the answer is not aboard, the town must still be there and still talk; another home must stand until it is done.
            if (item.def is { betweenHomes: true } ? item.FarMap != null || item.Stage >= MailStage.DownToHome : item.town != null && (item.Stage >= MailStage.DownToHome || item.town is { Destroyed: false, Faction: { } faction } && FactionDoctors.Talks(faction))) continue;
            items.RemoveAt(i);
            Version++;
            GiveBack(item);
            TellLost(item);
            string text = (item.def is { betweenHomes: true } ? "PhobosRadioHomes_Gone" : "PhobosRadioMail_TownGone")
                .Translate((item.def?.label ?? "?").Named("KIND"), item.townName.Named("TOWN")).Resolve();
            RadioLog.Add(LogKind(item), text);
            Messages.Message(text, MessageTypeDefOf.NegativeEvent, historical: false);
        }
        // Radio 0.635.0: over a copy, since a route's or a kind's own work may send another piece or let one go meanwhile.
        looking.Clear();
        looking.AddRange(items);
        foreach (SatelliteMailItem item in looking)
        {
            if (!items.Contains(item)) continue;
            Map? home = item.HomeMap;
            if (Taken(item, home) is not { } route) continue;
            // A route that moves a piece as it takes it has told of that itself; the others begin from here.
            MailStage before = item.Stage;
            if (route.Ours) route.Worker.Look(item, home, now, before);
            else OthersCode.Run(route, () => route.Worker.Look(item, home, now, before));
        }
        LetGoOfFinished();
    }

    /// <summary>Looks for a better satellite for a piece still on the ground, now and then; one with none looks every time.</summary>
    internal static void ChooseAgain(SatelliteMailItem item, Map? home)
    {
        if (home != null && item.Far != null && OnGround(item)
            && (item.satellite == null || Find.TickManager.TicksGame - item.chosenTick >= ChooseAgainTicks)) Choose(item, home, item.Far);
    }

    /// <summary>Moves a piece on by the satellite it has. With none, or a silent one, only the town's writing goes on.</summary>
    internal static void MoveBySatellite(SatelliteMailItem item, Map? home, double now)
    {
        WorldObject_PhobosSatellite? satellite = item.satellite is { Silent: false } working ? working : null;
        MailLink up = NoLink, town = NoLink;
        if (satellite != null)
        {
            if (home != null) up = HomeLinkOf(satellite, home);
            if (item.FarMap is { } other) town = HomeLinkOf(satellite, other);
            else if (item.town is { Destroyed: false } there) town = LinkOf(satellite, there.Tile, SatelliteSky.Over(satellite, there));
        }
        MailRule.Advance(item, now, satellite?.LaunchedTick ?? 0, up, town, bits => satellite != null && Held(satellite, item) + bits <= satellite.Payload.MemoryBits);
        if (satellite != null && item.town is { Destroyed: false } lit && town.BusyUntil > 0) SatelliteSky.Carry(satellite, lit.Tile, Find.TickManager.TicksGame + LookTicks * 2);
        (up as HomeMailLink)?.NoteIfUsed();
        (town as HomeMailLink)?.NoteIfUsed();
    }

    /// <summary>A piece has changed how it goes or where it is: whoever shows it reads it again.</summary>
    internal static void Changed() => Version++;

    /// <summary>
    /// Opens what is home, each piece once. One that fails to open is lost, and holds up and repeats none of the others (Radio 0.220.1: before, an error in one letter kept
    /// all those behind it waiting, and each came as often as it had waited).
    /// </summary>
    static void LetGoOfFinished()
    {
        foreach (SatelliteMailItem item in MailRule.TakeHome(items))
        {
            Version++;
            try
            {
                if (!Arrived(item)) continue;
                KeepSent(item, MailSentState.Arrived);
                if (item.HomeMap is { } home) RadioSounds.MailIn(home);
            }
            catch (System.Exception error)
            {
                Spoilt(item, error);
            }
        }
    }

    /// <summary>A piece came home and could not be opened, through a fault of ours or another mod's: it counts as lost, so whoever waits for it stops, and it can be asked for again.</summary>
    static void Spoilt(SatelliteMailItem item, System.Exception error)
    {
        RadioMod.Logger.Error("Mail from " + item.townName + " (" + (item.def?.defName ?? "?") + ") could not be opened and is lost; the rest of the mail goes on.", error);
        turns.RemoveAll(turn => SameTurn(turn, item.def, item.Far));
        Messages.Message("PhobosRadioMail_Spoilt".Translate((item.def?.label ?? "?").Named("KIND"), item.townName.Named("TOWN")).Resolve(), MessageTypeDefOf.NegativeEvent, historical: false);
        TellLost(item);
    }

    /// <summary>
    /// The microwave way a piece between two homes crosses now, or null when it goes by satellite. A way found takes over whatever has not left the ground
    /// whole; a way lost hands what has not crossed whole to a satellite, from its start.
    /// </summary>
    internal static BackboneWay? ByMicrowave(SatelliteMailItem item, Map home)
    {
        if (item.Stage is MailStage.DownToTown or MailStage.DownToHome) return null;
        BackboneWay? way = Way(home, item.otherHome);
        if (item.byMicrowave == (way != null)) return way;
        item.route = way != null ? MailRouteDefOf.PhobosRadio_RouteMicrowave : null;
        item.satellite = null;
        item.chosenTick = -99999;
        if (item.Stage != MailStage.Answering) item.Done = 0;
        return way;
    }

    /// <summary>
    /// Whether a piece crosses by data radio (Radio 0.174.0 between two homes, 0.175.0 to a town). Chosen when it is sent and once a game hour from then on:
    /// the radio where it would be across sooner than by satellite, or where no satellite serves both places. What is across stays across while the radio is
    /// out of touch; a satellite that would be sooner even then takes the piece from its start.
    /// </summary>
    internal static bool ByRadio(SatelliteMailItem item, Map home)
    {
        if (item.Far is not { } far || !MailRule.GoesUp(item.Stage)) return item.byRadio;
        // One with nothing to carry it looks every time, as it does for a satellite.
        bool carried = item.byRadio || item.satellite != null;
        if (carried && Find.TickManager.TicksGame - item.chosenTick < ChooseAgainTicks || !item.byRadio && !OnGround(item)) return item.byRadio;
        double? radio = RadioFinish(item, home, far);
        double done = item.Done;
        item.Done = 0;
        (WorldObject_PhobosSatellite Satellite, double Finish)? best = Best(item, home, far);
        item.Done = done;
        bool by = DataWayRule.ByRadio(item.byRadio, radio, best?.Finish);
        // One that stays with its satellite leaves the hour's choice of satellite to be made where it always was.
        if (!by && !item.byRadio) return false;
        item.chosenTick = Find.TickManager.TicksGame;
        if (by == item.byRadio) return by;
        item.route = by ? MailRouteDefOf.PhobosRadio_RouteDataRadio : null;
        item.Done = 0;
        item.satellite = by ? null : best?.Satellite;
        return by;
    }

    /// <summary>The pairs of places something has crossed between by radio in this look: one channel between them, so one piece at a time.</summary>
    static readonly HashSet<(int, int)> crossing = new();

    /// <summary>A home and where its mail goes, the same from either end. A town has a number below nought, so that it is never taken for a home's.</summary>
    static (int, int) Pair(Map home, MapParent far)
    {
        int there = OwnHome(far) ? far.Map.uniqueID : -1 - far.ID;
        return home.uniqueID < there ? (home.uniqueID, there) : (there, home.uniqueID);
    }

    /// <summary>The bits a piece crossing by radio moves in a tick of this look: its way's, in the share the calls at both ends leave; and what it takes is noted.</summary>
    internal static double RadioBitsPerTick(SatelliteMailItem item, Map home)
    {
        if (!MailRule.GoesUp(item.Stage) || item.Far is not { } far || RadioWay(home, far) is not { } way || !crossing.Add(Pair(home, far))) return 0;
        (double share, DataRoom first, DataRoom last) = DataWays.RoomOf(way);
        if (share <= 0) return 0;
        NoteChannel(way.First, first, item.townName);
        // A town's own channels are its own affair.
        if (OwnHome(far)) NoteChannel(way.Last, last, home.Parent.Label);
        DataWays.Carry(home, far, way, Find.TickManager.TicksGame + LookTicks * 2);
        return BitsPerTick(way) * share;
    }

    static void NoteChannel(RelayNode end, DataRoom room, string other) => DataChannels.Note(end.End.Thing, DataChannels.WidthHz(end.End.Thing), room,
        "PhobosRadioHomes_CrossingChannel".Translate(other.Named("HOME")).Resolve());

    /// <summary>What a piece's new stage brings at the other home: what was sent there. One that is home is opened at the end of the look (<see cref="LetGoOfFinished"/>).</summary>
    internal static void Came(SatelliteMailItem item, MailStage before)
    {
        if (item.Stage != before) Version++;
        if (item.otherHome != null && before < MailStage.Answering && item.Stage >= MailStage.Answering && item.FarMap is { } there) Reached(item, there);
    }

    static void Reached(SatelliteMailItem item, Map there)
    {
        if (item.def is not { } def) return;
        RadioSounds.MailIn(there);
        if (item.letter != null)
        {
            Open(item, there);
            return;
        }
        def.Worker.Reached(item, there);
        if (Seen.Wants("radio.home-data", null, def.defName))
            Seen.Note("radio.home-data", null, item.townName + " by " + CarrierOf(item), def.defName,
                new[] { new KeyValuePair<string, double>("hours", (Find.TickManager.TicksAbs - item.sentAt) / (double)GenDate.TicksPerHour) });
        string how = item.Route.note;
        if (Seen.Wants("radio.home-data-way", null, how)) Seen.Note("radio.home-data-way", null, def.label + " to " + item.townName, how);
    }

    /// <summary>The far ground station a satellite's mail for a home went by in this look, or null for its own antennas.</summary>
    internal static SkyGround? GroundUsed(WorldObject_PhobosSatellite satellite, Map? home) =>
        home != null && links.TryGetValue((satellite.ID, home.Tile), out MailLink? link) ? (link as HomeMailLink)?.Far : null;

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
        LoseHeld();
        foreach (SatelliteMailItem item in items)
        {
            if (MailSteps.LostAboard(item) is { } dead)
            {
                lost ??= new Dictionary<WorldObject_PhobosSatellite, List<SatelliteMailItem>>();
                if (!lost.TryGetValue(dead, out List<SatelliteMailItem>? together)) lost[dead] = together = new List<SatelliteMailItem>();
                together.Add(item);
                continue;
            }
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
            string list = LetGo(with);
            Find.LetterStack.ReceiveLetter("PhobosRadioMail_LostLabel".Translate(), "PhobosRadioMail_Lost".Translate(satellite.Label.Named("CALL"), list.Named("LIST")),
                LetterDefOf.NegativeEvent);
            RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioMail_LostLog".Translate(satellite.Label.Named("CALL"), with.Count.Named("COUNT")).Resolve());
            if (Seen.Wants("radio.mail-lost")) Seen.Note("radio.mail-lost", null, satellite.Label + ", " + with.Count + " piece(s)");
        }
    }

    /// <summary>Pieces that are lost go from the list, and may be sent again at once, as it was nobody's doing. What they were, a line each.</summary>
    static string LetGo(List<SatelliteMailItem> with)
    {
        foreach (SatelliteMailItem item in with)
        {
            items.Remove(item);
            Version++;
            TellLost(item);
            turns.RemoveAll(turn => SameTurn(turn, item.def, item.Far));
            item.content?.Destroy();
        }
        return with.Select(static item => "PhobosRadioMail_LostOne".Translate((item.def?.LabelCap ?? "?").Named("KIND"), item.townName.Named("TOWN")).Resolve()).ToLineList("  - ");
    }

    /// <summary>What a place held is lost with it (Radio 0.188.0, ML9): one letter for each place, saying what.</summary>
    static void LoseHeld()
    {
        MailPlaces.Tidy();
        foreach (IGrouping<string, SatelliteMailItem> at in items.Where(MailSteps.LostWhereHeld).GroupBy(static item => item.heldName).ToList())
        {
            List<SatelliteMailItem> with = at.ToList();
            string list = LetGo(with);
            Find.LetterStack.ReceiveLetter("PhobosRadioSteps_LostLabel".Translate(), "PhobosRadioSteps_Lost".Translate(at.Key.Named("PLACE"), list.Named("LIST")), LetterDefOf.NegativeEvent);
            RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioSteps_LostLog".Translate(at.Key.Named("PLACE"), with.Count.Named("COUNT")).Resolve());
            if (Seen.Wants("radio.mail-held-lost")) Seen.Note("radio.mail-held-lost", null, at.Key + ", " + with.Count + " piece(s)");
        }
    }

    /// <summary>Opens a piece that is home. False when it was lost after all, and whoever waited is told so.</summary>
    static bool Arrived(SatelliteMailItem item)
    {
        if (item.def is not { } def) return false;
        if (item.HomeMap is not { } home)
        {
            TellLost(item);
            return false;
        }
        if (item.letter != null)
        {
            Open(item, home);
            return true;
        }
        if (def.betweenHomes)
        {
            if (!item.OneWay && item.FarMap is { } there) def.Worker.AnsweredHome(item, home, there);
            return true;
        }
        if (item.town is not { } town)
        {
            TellLost(item);
            return false;
        }
        Answered(item, def, home, town);
        double hours = (item.At - item.sentAt) / GenDate.TicksPerHour;
        if (item.byRadio && Seen.Wants("radio.mail-radio", null, def.defName))
            Seen.Note("radio.mail-radio", null, town.Label, def.defName, new[] { new KeyValuePair<string, double>("hours", hours) });
        if (item.bySteps && Seen.Wants("radio.mail-across", null, def.defName))
            Seen.Note("radio.mail-across", null, town.Label + ": " + MailRoutes.Text(item.marks), def.defName, new[] { new KeyValuePair<string, double>("hours", hours) });
        if (item.satellite is not { } satellite) return true;
        if (Seen.Wants("radio.mail-home", null, def.defName))
            Seen.Note("radio.mail-home", null, town.Label + " by " + satellite.Label, def.defName, new[] { new KeyValuePair<string, double>("hours", hours) });
        if (satellite.Geostationary && Seen.Wants("radio.mail-geostationary"))
            Seen.Note("radio.mail-geostationary", null, def.label + ", " + town.Label, null, new[] { new KeyValuePair<string, double>("hours", hours) });
        return true;
    }

    /// <summary>A town's answer is home, whatever brought it.</summary>
    internal static void Answered(SatelliteMailItem item, SatelliteMailDef def, Map home, Settlement town)
    {
        if (def.goodwillGain > 0 && town.Faction is { } faction && FactionDoctors.Talks(faction)
            && faction.TryAffectGoodwillWith(Faction.OfPlayer, def.goodwillGain, canSendMessage: false, canSendHostilityLetter: false, reason: SatelliteMailDefOf.PhobosRadio_MailBySatellite))
            item.results.Add(new MailResult(PhobosMailResultDefOf.PhobosMailResult_Goodwill, def.goodwillGain, faction.Name, town));
        // Radio 0.268.0 (MA14): every exchange a town answers brings it and the colony a little closer.
        if (def.bringsCloser && town.Faction is { } talks && FactionDoctors.Talks(talks)) TownPost.Exchanged(town);
        def.Worker.Answered(item, home, town);
    }

    /// <summary>For testing: a town's answer to one kind, as if it had just come the whole way.</summary>
    internal static void AnswerNow(SatelliteMailDef def, Map home, Settlement town)
    {
        SatelliteMailItem item = Draft(def, home, town, 0f);
        item.sentAt -= 6 * GenDate.TicksPerHour;
        item.Stage = MailStage.Home;
        item.marks = MailRoutes.Straight(town, home.Parent, RadioMailDefOf.PhobosRadio_ByHF, item.sentAt, (long)item.At);
        RadioMail.Know(town);
        def.Worker.Answered(item, home, town);
    }

    /// <summary>For testing: an answer to everything that can be asked, from the towns nearest a home that can give it; of prices three, so that they can be compared. What came, in words.</summary>
    internal static string AnswerAsked(Map home)
    {
        List<Settlement> towns = Find.WorldObjects.Settlements.Where(town => town.Faction is { IsPlayer: false, Hidden: false } && SpacePath.InView(town.Tile, home.Tile))
            .OrderBy(town => SpacePath.Apart(home.Tile, town.Tile)).ToList();
        var came = new List<string>();
        foreach (SatelliteMailDef def in Asked)
            foreach (Settlement town in towns.Where(town => def.Worker.Refusal(home, town) == null).Take(def == UI.AskedMailDefOf.PhobosRadio_AskPrices ? 3 : 1).ToList())
            {
                AnswerNow(def, home, town);
                came.Add(def.label + " (" + town.Label + ")");
            }
        return came.Count == 0 ? "nothing" : string.Join(", ", came);
    }

    // ---- Words ----

    /// <summary>What a piece is doing or waiting for now, and for a pass, how many ticks off it is.</summary>
    public static (MailWait Wait, int Ticks) WaitOf(SatelliteMailItem item)
    {
        if (item.Stage == MailStage.Answering) return (MailWait.Writing, 0);
        MailRouteDef route = item.Route;
        Map? home = item.HomeMap;
        if (route.needsStation && (home == null || (MailRule.AtHome(item.Stage) ? home : item.FarMap) is { } ground && !HasStation(ground))) return (MailWait.NoStation, 0);
        return route.Worker.WaitOf(item, home);
    }

    internal static (MailWait Wait, int Ticks) SatelliteWaitOf(SatelliteMailItem item, Map home)
    {
        bool atHome = MailRule.AtHome(item.Stage);
        if (item.satellite is not { } satellite) return (MailWait.NoSatellite, 0);
        if (satellite.Silent) return (MailWait.Silent, 0);
        bool down = !MailRule.GoesUp(item.Stage);
        Map? calling = atHome ? home : item.FarMap;
        int off;
        if (calling != null)
        {
            if (SatelliteSky.Next(satellite, calling, down) is not { } next) return (MailWait.NoModem, 0);
            off = next.Ticks;
        }
        else
        {
            if (item.town is not { Destroyed: false } town || SatelliteSky.Over(satellite, town) is not { } sky || sky.PassBits(down) <= 0) return (MailWait.NoModem, 0);
            double clock = SatelliteSky.Clock(satellite);
            off = (int)System.Math.Max(0, sky.Track.PassAt(clock).Rises - clock);
        }
        if (OnGround(item) && Held(satellite, item) + MailRule.Bits(item, item.Stage) > satellite.Payload.MemoryBits) return (MailWait.Memory, 0);
        if (off > 0) return (MailWait.Pass, off);
        if (calling != null && !SatelliteSky.Now(satellite, calling, besidesData: true).Room.Any) return (MailWait.Channels, 0);
        foreach (SatelliteMailItem before in items)
        {
            if (before == item) break;
            if (before.satellite == satellite && MailRule.AtHome(before.Stage) == atHome && before.Stage != MailStage.Answering
                && (atHome ? before.HomeMap == home : before.Far == item.Far)) return (MailWait.Turn, 0);
        }
        return (MailWait.Moving, 0);
    }

    internal static MailWait RadioWaitOf(SatelliteMailItem item, Map home)
    {
        if (item.Far is not { } far || RadioWay(home, far) is not { } way) return MailWait.NoRadio;
        foreach (SatelliteMailItem before in items)
        {
            if (before == item) break;
            if (before.byRadio && MailRule.GoesUp(before.Stage) && before.HomeMap is { } from && before.Far is { } to && Pair(from, to) == Pair(home, far)) return MailWait.Turn;
        }
        return DataWays.RoomOf(way, besidesData: true).Share > 0 ? MailWait.Radio : MailWait.Channels;
    }

    /// <summary>How a piece crosses by data radio, in words: to where, through how many relays, how fast.</summary>
    static string CrossingText(SatelliteMailItem item)
    {
        if (item.HomeMap is not { } home || RadioWay(home, item.Far) is not { } way) return "";
        // An answer comes the other way.
        NamedArgument place = (item.Stage == MailStage.UpFromTown ? home.Parent.Label : item.Far?.Label ?? "?").Named("HOME"), speed = RadioData.Speed(way.Slower).Named("SPEED");
        return way.Relays == 0 ? "PhobosRadioHomes_CrossingRadio".Translate(place, speed).Resolve()
            : "PhobosRadioHomes_CrossingRelays".Translate(place, speed, way.Through.Select(relay => relay.Label).ToCommaList(useAnd: true).Named("RELAYS")).Resolve();
    }

    /// <summary>The same in words, one line.</summary>
    public static string WaitText(SatelliteMailItem item)
    {
        if (item.Stage != MailStage.Answering && item.Route.Worker.WaitText(item) is { } own) return own;
        (MailWait wait, int ticks) = WaitOf(item);
        SkyGround? far = wait is MailWait.Moving or MailWait.Pass ? FarGround(item) : null;
        NamedArgument call = (item.satellite?.Label ?? "?").Named("CALL"), place = (far?.Label ?? PlaceOf(item)).Named("PLACE");
        string text = wait switch
        {
            MailWait.Writing => "PhobosRadioMail_WaitWriting".Translate((item.Far?.Label ?? "?").Named("TOWN")).Resolve(),
            MailWait.NoStation => "PhobosRadioMail_WaitStation".Translate(place).Resolve(),
            MailWait.Microwave => "PhobosRadioHomes_Crossing".Translate((item.Far?.Label ?? "?").Named("HOME")).Resolve(),
            MailWait.Radio => CrossingText(item),
            MailWait.Steps => MailSteps.Text(item),
            MailWait.NoRadio => "PhobosRadioHomes_WaitRadio".Translate((item.Far?.Label ?? "?").Named("HOME")).Resolve(),
            MailWait.NoSatellite => "PhobosRadioMail_WaitSatellite".Translate().Resolve(),
            MailWait.Silent => "PhobosRadioMail_WaitSilent".Translate(call).Resolve(),
            MailWait.NoModem => "PhobosRadioMail_WaitModem".Translate(call, place).Resolve()
                + ((MailRule.AtHome(item.Stage) ? item.HomeMap : item.FarMap) is { } deaf && item.satellite is { } unheard ? " " + WhyText(unheard, deaf) : ""),
            MailWait.Memory => "PhobosRadioMail_WaitMemory".Translate(call).Resolve(),
            MailWait.Pass => "PhobosRadioMail_WaitPass".Translate(call, place, ticks.ToStringTicksToPeriod().Named("TIME")).Resolve(),
            MailWait.Turn => "PhobosRadioMail_WaitTurn".Translate().Resolve(),
            MailWait.Channels => "PhobosRadioMail_WaitChannels".Translate().Resolve(),
            _ when MailRule.GoesUp(item.Stage) => "PhobosRadioMail_GoingUp".Translate(place, call).Resolve(),
            _ => "PhobosRadioMail_ComingDown".Translate(call, place).Resolve(),
        };
        if (wait == MailWait.Moving && (MailRule.AtHome(item.Stage) ? item.HomeMap : item.FarMap) is { } ground && item.satellite is { } by
            && SatelliteSky.Now(by, ground, besidesData: true).Room.Pauses) text += " " + "PhobosRadioMail_InPauses".Translate().Resolve();
        if (far != null) text += " " + (MailRule.GoesUp(item.Stage) ? "PhobosRadioGround_FromHome" : "PhobosRadioGround_OnToHome").Translate(PlaceOf(item).Named("HOME")).Resolve();
        if (wait is MailWait.Pass or MailWait.Memory or MailWait.Channels or MailWait.Silent or MailWait.NoStation or MailWait.NoRadio && Seen.Wants("radio.mail-waits", null, wait.ToString()))
            Seen.Note("radio.mail-waits", null, text, wait.ToString());
        return text;
    }

    /// <summary>The far ground station a piece at one of the colony's homes goes by now, or next; null for that home's own station, or at a town.</summary>
    internal static SkyGround? FarGround(SatelliteMailItem item)
    {
        if (item.satellite is not { } satellite || (MailRule.AtHome(item.Stage) ? item.HomeMap : item.FarMap) is not { } ground) return null;
        SkyNow now = SatelliteSky.Now(satellite, ground, besidesData: true);
        if (now is { Sky: not null, Room.Any: true }) return now.Far;
        return SatelliteSky.Next(satellite, ground, down: !MailRule.GoesUp(item.Stage)) is ({ Site: not null } next, _) ? next : null;
    }

    static string PlaceOf(SatelliteMailItem item) =>
        MailRule.AtHome(item.Stage) ? (item.HomeMap?.Parent.Label ?? "?") : item.Far?.Label ?? "?";

    /// <summary>How long until a piece is home if nothing gets in its way, in ticks, or null when that cannot be said now.</summary>
    public static int? LeftTicks(SatelliteMailItem item)
    {
        if (item.HomeMap is not { } home || item.Far is not { } far) return null;
        return item.Route.Worker.Left(item, home, far) is { } at ? Mathf.Max(0, (int)(at - Find.TickManager.TicksAbs)) : null;
    }

    /// <summary>How far through its leg a piece is, from 0 to 1.</summary>
    public static float LegShare(SatelliteMailItem item)
    {
        if (item.bySteps && MailRule.GoesUp(item.Stage)) return MailSteps.Share(item);
        double whole = item.Stage == MailStage.Answering ? item.answerTicks : MailRule.Bits(item, item.Stage);
        return whole <= 0 ? 0f : Mathf.Clamp01((float)(item.Done / whole));
    }

    /// <summary>
    /// How big a piece is, in words (Radio 0.635.0; docs/development/mail-and-data/files-and-sizes.md, DF1 and DF2): how much of the leg it is on is across while it crosses, else what
    /// goes there and what comes back. Before the answer is written, its size is its kind's usual.
    /// </summary>
    public static string SizeText(SatelliteMailItem item)
    {
        double all = MailRule.Bits(item, item.Stage), across = item.Stage == MailStage.Answering ? 0 : item.bySteps && MailRule.GoesUp(item.Stage) ? MailSteps.Across(item) : item.Done;
        if (across > 0) return "PhobosRadioMail_SizeAcross".Translate(Phobos.Framework.Kit.DataWords.PartOf(across, all).Named("PART")).Resolve();
        return item.OneWay || item.Stage > MailStage.Answering ? RadioData.Size(all) : SizesText(item.RequestBits, item.ReplyBits);
    }

    /// <summary>
    /// What takes the time, where that is the far end's own work on its answer and not the crossing (DF3), or "". <paramref name="left"/> is how long it all takes yet
    /// (<see cref="LeftTicks"/>).
    /// </summary>
    public static string LongPart(SatelliteMailItem item, int? left)
    {
        if (item.OneWay || item.Stage > MailStage.Answering || left is not { } all) return "";
        double answer = item.AnswerTicks - (item.Stage == MailStage.Answering ? item.Done : 0);
        if (!MailRule.AnswerIsTheLongPart(answer, all)) return "";
        NamedArgument town = (item.Far?.Label ?? item.townName).Named("TOWN"), time = ((int)answer).ToStringTicksToPeriod().Named("TIME");
        return item.Stage == MailStage.Answering
            ? "PhobosRadioMail_LongNow".Translate(town, time, System.Math.Max(0, all - (int)answer).ToStringTicksToPeriod().Named("REST")).Resolve()
            : "PhobosRadioMail_LongLater".Translate(town, time).Resolve();
    }

    /// <summary>The station's line while its home has mail under way: how many, and what the first of them is doing; or null.</summary>
    public static string? StationText(Map home) => items.Count == 0 ? null : stationTexts.Get(home, static map => StationTextNow(map));

    // Read every frame while a station is selected; its wait is worked out once a second of play.
    static readonly Phobos.Framework.Persistence.TickCache<Map, string?> stationTexts = new(60, 16);

    static string? StationTextNow(Map home)
    {
        SatelliteMailItem? first = null;
        int count = 0;
        double bits = 0;
        foreach (SatelliteMailItem item in items)
        {
            if (item.HomeMap != home) continue;
            first ??= item;
            count++;
            bits += MailRule.Bits(item, item.Stage);
        }
        return first == null ? null : "PhobosRadioMail_StationLine".Translate(count.Named("COUNT"), RadioData.Size(bits).Named("SIZE"), WaitText(first).Named("DOING")).Resolve();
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
            if (item.bySteps && MailRule.GoesUp(item.Stage))
            {
                MailSteps.FinishStep(item);
                continue;
            }
            if (item.satellite == null && !item.byMicrowave && !item.byRadio && item.Stage != MailStage.Answering) continue;
            MailStage before = item.Stage;
            MailRule.Next(item);
            Came(item, before);
        }
        LetGoOfFinished();
        return items.Count;
    }
}

/// <summary>Moves the satellite mail on and saves it (Radio 0.144.0): a modulo a tick.</summary>
public class GameComponent_PhobosSatelliteMail : GameComponent
{
    // Made once for each game, new or loaded: nothing of another game's mail stays, even in a save from before this existed.
    public GameComponent_PhobosSatelliteMail(Game game)
    {
        SatelliteMail.Clear();
        JointResearch.Clear();
        HomePrinting.Clear();
        DeskWork.Clear();
        SkySurvey.Clear();
        // Radio 0.398.0: the recon pictures.
        Recon.ReconPictures.Clear();
        Recon.ReconAlert.Clear();
        MailAnswers.Clear();
    }

    public override void GameComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        // Radio 0.188.0: the hours HF is open between the places mail crosses between, a look at a time.
        HfMail.Work();
        // Radio 0.191.0: one of the standing orders, so that all have been looked at within an hour.
        if (now % MailOrders.LookTicks == 89) MailOrders.LookAtNext();
        if (now % SatelliteMail.LookTicks == 131)
        {
            SatelliteMail.Look();
            // Radio 0.364.0: the laptop the mail window is open at, if it is open at one.
            LaptopDesks.Look();
            // Radio 0.185.0: the telescopes in orbit, after the mail, as both count the same stations' channels.
            SkySurvey.Look();
            // Radio 0.398.0 (docs/development/recon-satellites.md, RS7): the recon satellites' pictures, after both, on the same stations' channels.
            Recon.ReconPictures.Look();
            // Radio 0.436.0 (RS10): pictures on a home's store queue their work-ups on its computers.
            Recon.ReconWorkUps.Look();
            // Radio 0.591.0 (docs/development/signals-intelligence.md, SI58): what they found is told once the last of them is done.
            Recon.ReconNews.Look();
        }
        if (now % JointResearch.LookTicks == 407) JointResearch.Look();
    }

    public override void ExposeData()
    {
        SatelliteMail.ExposeData();
        JointResearch.ExposeData();
        HomePrinting.ExposeData();
        DeskWork.ExposeData();
        SkySurvey.ExposeData();
        // Radio 0.398.0: the recon pictures at home and their marks.
        Recon.ReconPictures.ExposeData();
        // Radio 0.271.0: towns holding their prices for the colony.
        MailAnswers.ExposeData();
    }

    public override void FinalizeInit()
    {
        DeskWork.TeachReadingPolicies();
        JointPapers.TeachStorage();
        OldKinds.Loaded();
    }
}
