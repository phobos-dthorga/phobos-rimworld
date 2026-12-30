using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Mail;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A report of the colony's that an enemy has read, for the words of the letter that tells of it. Saved. One about a home is the words of a fact in the knowledge kit
/// (<c>PhobosRadio_WayReadInMail</c>): the kit says who knows and since when.
/// </summary>
public sealed class MailRead : IExposable
{
    public Faction? faction;
    /// <summary>What it was about: somebody on the road, by the key of their track; or else a home.</summary>
    public string key = "";
    public MapParent? home;
    /// <summary>What was read, on which hop, and when, for the letter that tells the player.</summary>
    public string subject = "", from = "?", to = "?", way = "?";
    public long at;
    /// <summary>Where it was written, and where it said they were going.</summary>
    public PlanetTile tile = PlanetTile.Invalid, going = PlanetTile.Invalid;

    public void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving && home is { Destroyed: true }) home = null;
        Scribe_References.Look(ref faction, "PhobosReadBy");
        Scribe_Values.Look(ref key, "PhobosReadOf", "");
        Scribe_References.Look(ref home, "PhobosReadHome");
        Scribe_Values.Look(ref subject, "PhobosReadSubject", "");
        Scribe_Values.Look(ref from, "PhobosReadFrom", "?");
        Scribe_Values.Look(ref to, "PhobosReadTo", "?");
        Scribe_Values.Look(ref way, "PhobosReadWay", "?");
        Scribe_Values.Look(ref at, "PhobosReadAt");
        Scribe_Values.Look(ref tile, "PhobosReadTile", PlanetTile.Invalid);
        Scribe_Values.Look(ref going, "PhobosReadGoing", PlanetTile.Invalid);
    }
}

/// <summary>
/// Others read the colony's mail (Radio 0.197.0; docs/development/radio-mail.md, ML27; the owner's card: raiders may act on mail, off at first). Only with its setting on. As a
/// report crosses a hop on the air, every enemy whose own set really hears that hop may have listened: the same links and the same sky as any other call. They act on what they
/// read and on nothing else: where a caravan said it was and was going, and how many live at a home. Letters, and what towns write, say nothing that is of use to them
/// [simplification]. Microwave is a narrow beam, hands tell nobody, and what a code book has sealed (<see cref="CodeBooks"/>) cannot be read.
/// <para>Cost: nothing with the setting off. With it, once for each hop of a report, a handful a day: one walk over the settlements, and a link budget for each hostile town
/// near enough, or for three of them on HF. Once a game hour, a look at the few things read; when a storyteller asks, or a raid's letter is written, the same.</para>
/// <para><b>Nothing here attacks anybody</b> (Radio 0.616.0; docs/development/world/storyteller-timers.md, ST2, slice st-s3; until then what was read brought a forced
/// ambush in 3 to 10 hours or a forced raid in 1 to 3 days). A caravan read of may be ambushed by <see cref="IncidentWorker_PhobosReadMailAmbush"/>, which any storyteller may
/// pick while the report is fresh. A home read of is something they know for <see cref="MailEyesRule.HomeKnownDays"/> days: the storyteller's own raid by them says so, and to
/// people who live by raiding it is a cause (<see cref="AttackReasonWorker_ReadMail"/>).</para>
/// </summary>
public static class MailEyes
{
    static List<MailRead> reads = new();
    static long roadAt;
    /// <summary>The raid whose letter has just told what they read, until its raiders are there.</summary>
    static (IncidentParms Parms, MailRead Read)? told;

    static long Now => Find.TickManager.TicksAbs;
    static bool On => RadioMod.Settings.enemiesReadMail;

    public static void Clear()
    {
        reads = new List<MailRead>();
        (roadAt, told) = (0, null);
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref reads, "PhobosRadioMailRead", LookMode.Deep);
        Scribe_Values.Look(ref roadAt, "PhobosRadioMailReadRoad");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        reads ??= new List<MailRead>();
        reads.RemoveAll(static read => read?.faction == null);
    }

    // ---- As it crosses ----

    static bool Tells(PhobosMessage message) => message.kind == RoadDefOf.PhobosRadio_RoadReport || message.kind == RoadDefOf.PhobosRadio_HomeReport;

    /// <summary>What a report that has just crossed may have told others, between two places that stand.</summary>
    internal static void Hop(PhobosMessage? message, WorldObject? from, WorldObject? to, PhobosMailWayDef way)
    {
        if (!On || message is not { isSealed: false } || !Tells(message) || from == null || AirOf(way) is var air && air == MailAir.Narrow) return;
        Heard(message, from.LabelCap, to?.LabelCap ?? "?", way, air, air == MailAir.Satellite ? Under(from.Tile, to?.Tile ?? PlanetTile.Invalid)
            : way == RadioMailDefOf.PhobosRadio_ByHF ? Enemies().Where(HfMail.Has).InRandomOrder().Take(MailEyesRule.MostListeners).Where(enemy => HfMail.Now(from, enemy, desk: false).Open)
            : RadioDiplomacy.Ears(NodesOf(from), from.Tile));
    }

    /// <summary>The same for what a caravan's own radio has sent home.</summary>
    internal static void Road(PhobosMessage message, RoadNow road, PhobosMailWayDef way)
    {
        if (!On || message.isSealed || !Tells(message) || AirOf(way) is var air && air == MailAir.Narrow) return;
        string home = road.Home?.Parent.LabelCap ?? "?";
        if (air == MailAir.Satellite) Heard(message, road.Name, home, way, air, Under(road.Tile, road.Home?.Tile ?? PlanetTile.Invalid));
        else if (road.Radio is { } radio)
            Heard(message, road.Name, home, way, air, way == RadioMailDefOf.PhobosRadio_ByHF
                ? Enemies().InRandomOrder().Select(static enemy => (Enemy: enemy, End: FactionDoctors.EndOf(enemy))).Where(static each => each.End != null && HfReach.HasHf(each.End.End)).Take(MailEyesRule.MostListeners)
                    .Where(each => HfReach.LinkTo(new List<RelayNode> { radio }, each.End!, RadioRulesDef.Current, null) is { Outcome: >= LinkOutcome.Marginal }).Select(static each => each.Enemy)
                : RadioDiplomacy.Ears(new List<RelayNode> { radio }, road.Tile));
    }

    static MailAir AirOf(PhobosMailWayDef way) => way == RadioMailDefOf.PhobosRadio_BySatellite ? MailAir.Satellite
        : way == RadioMailDefOf.PhobosRadio_ByHF || way == RadioMailDefOf.PhobosRadio_ByDataRadio || way == RadioMailDefOf.PhobosRadio_ByVoice ? MailAir.Open : MailAir.Narrow;

    /// <summary>The enemies' places that have a set at all: a receiver is enough. Machines and insects keep none.</summary>
    static IEnumerable<Settlement> Enemies()
    {
        foreach (Settlement settlement in Find.WorldObjects.Settlements)
            if (settlement.Faction is { Hidden: false, deactivated: false } faction && faction.HostileTo(Faction.OfPlayer) && SettlementRadios.Hears(settlement)) yield return settlement;
    }

    /// <summary>Those near enough to either end to lie under the same pass [authored: the rules' search].</summary>
    static IEnumerable<Settlement> Under(PlanetTile from, PlanetTile to) =>
        Enemies().Where(enemy => Near(enemy, from) || Near(enemy, to));

    /// <summary>Near one end: an end in orbit is heard by everyone under its footprint (Radio 0.249.0, the owner's card of 6 Dec 2026; docs/development/radio-from-orbit.md, OH2).</summary>
    static bool Near(Settlement enemy, PlanetTile tile) => tile.Valid && (SpacePath.InSpace(tile) ? SpacePath.InView(tile, enemy.Tile)
        : SpacePath.GroundTilesApart(tile, enemy.Tile, RadioRulesDef.Current) <= RadioRulesDef.Current.factionSearchTiles);

    static List<RelayNode> NodesOf(WorldObject place) => place switch
    {
        MapParent home when SatelliteMail.OwnHome(home) => FactionDoctors.StationEnds(home.Map),
        IMailboxSite site => site.Node() is { } node ? new List<RelayNode> { node } : new List<RelayNode>(),
        Settlement town => FactionDoctors.EndOf(town) is { } end ? new List<RelayNode> { end } : new List<RelayNode>(),
        _ => new List<RelayNode>(),
    };

    static void Heard(PhobosMessage message, string from, string to, PhobosMailWayDef way, MailAir air, IEnumerable<Settlement> by)
    {
        bool road = message.kind == RoadDefOf.PhobosRadio_RoadReport;
        // Whoever has just been on the road for it does not listen for the next one for some days.
        if (road && ReadyIn(Now) > 0) return;
        List<Settlement> listeners = by.ToList();
        if (listeners.Count == 0 || !Rand.Chance((float)MailEyesRule.ReadChance(air, listeners.Count))) return;
        var read = new MailRead { faction = listeners.RandomElement().Faction, subject = message.subject, from = from, to = to, way = way.label, at = Now };
        if (road)
        {
            if (LastHeard.WithKey(message.data) is not { } track || message.marks.Count == 0) return;
            (read.key, read.tile, read.going) = (track.key, message.marks[0].tile, track.going);
            // What the same people wrote before is old news.
            reads.RemoveAll(old => old.key == read.key);
        }
        else
        {
            if (message.place is not MapParent { HasMap: true } home) return;
            reads.RemoveAll(old => old.key.Length == 0 && old.home == home && old.faction == read.faction);
            Learn(read, home, home.Map.mapPawns.FreeColonistsCount, message.grade > Phobos.Framework.Rules.MailGrade.Routine);
        }
        reads.Add(read);
        string what = road ? "road" : "home";
        if (Seen.Wants("radio.mail-read", null, what)) Seen.Note("radio.mail-read", null, read.faction?.Name + ": " + read.subject + ", " + read.way + " from " + from + " to " + to, what, new[] { new KeyValuePair<string, double>("listeners", listeners.Count) });
    }

    // ---- What they know of a home ----

    /// <summary>Their faction knows it from now on: how many live there, and whether anything was wrong.</summary>
    static void Learn(MailRead read, MapParent home, int people, bool trouble)
    {
        read.home = home;
        int learned = Find.TickManager.TicksGame - (int)(Now - read.at);
        GameComponent_PhobosKnowledge.Current?.Note(Known.Of(read.faction!), Known.Of(home.Map), MailEyesDefOf.PhobosRadio_WayReadInMail, learned,
            learned + MailEyesRule.HomeKnownDays * GenDate.TicksPerDay, new[] { people, trouble ? 1 : 0 });
    }

    /// <summary>What a faction read of this home in the colony's mail, while they still go by it; null for nothing.</summary>
    internal static PhobosKnownFact? KnownOf(Faction faction, Map home) =>
        On ? GameComponent_PhobosKnowledge.Current?.Known(Known.Of(faction), Known.Of(home), MailEyesDefOf.PhobosRadio_WayReadInMail) : null;

    /// <summary>
    /// The line of a raid's letter that says how they knew of this home (Radio 0.616.0); null where they read nothing of it. The raid is the storyteller's: which faction, when and
    /// how strong. This only tells what its people had read.
    /// </summary>
    internal static string? LetterLine(IncidentParms parms)
    {
        told = null;
        if (parms.target is not Map home || parms.faction is not { } faction || KnownOf(faction, home) == null) return null;
        if (reads.Find(one => one.key.Length == 0 && one.faction == faction && one.home == home.Parent) is not { } read) return null;
        told = (parms, read);
        return HowTheyKnew(read);
    }

    /// <summary>The raid is there: what they had read has done its work, and their next raid needs a newer report to say it.</summary>
    internal static void AfterRaid(IncidentParms parms)
    {
        if (told is not { } was || was.Parms != parms) return;
        told = null;
        Forget(was.Read);
        Acted(was.Read, "home");
    }

    internal static void ForgetTold() => told = null;

    static void Forget(MailRead read)
    {
        reads.Remove(read);
        if (read is { key.Length: 0, faction: { } faction, home: { HasMap: true } home })
            GameComponent_PhobosKnowledge.Current?.ForgetWhere(MailEyesDefOf.PhobosRadio_WayReadInMail, fact => fact.Knower == Known.Of(faction) && fact.Subject == Known.Of(home.Map));
    }

    // ---- What has gone stale ----

    internal static void Hourly()
    {
        for (int i = reads.Count - 1; i >= 0; i--)
        {
            MailRead read = reads[i];
            bool over = !On || read.faction is not { deactivated: false, defeated: false } faction || !faction.HostileTo(Faction.OfPlayer);
            if (read.key.Length > 0) over |= Hours(read) > MailEyesRule.RoadHoursOver;
            else over |= read.home is not { HasMap: true } home || Now - read.at >= MailEyesRule.HomeKnownDays * (long)GenDate.TicksPerDay;
            if (over) Forget(read);
            // One read before Radio 0.616.0 waited for a day of its own: now they simply know it. It said how many live there and nothing else we kept.
            else if (read.home is { HasMap: true } place && GameComponent_PhobosKnowledge.Current is { } kit
                && kit.Fact(Known.Of(read.faction!), Known.Of(place.Map), MailEyesDefOf.PhobosRadio_WayReadInMail) == null)
                Learn(read, place, place.Map.mapPawns.FreeColonistsCount, trouble: false);
        }
    }

    // ---- On the road ----

    static double Hours(MailRead read) => (Now - read.at) / (double)GenDate.TicksPerHour;

    /// <summary>
    /// How long until they would go out for a report again, in ticks; 0 for now. The game keeps an incident's own days for each caravan apart, so this keeps them for all of the
    /// colony's together.
    /// </summary>
    static long ReadyIn(long now) => roadAt <= 0 ? 0 : System.Math.Max(0, roadAt + MailEyesRule.RoadEveryDays * (long)GenDate.TicksPerDay - now);

    /// <summary>
    /// The report by which enemies know where this caravan is now (Radio 0.616.0), for an ambush of <paramref name="points"/>; null for none. Theirs is long enough ago for them to
    /// have got there, and not yet stale; the caravan is still where it said it would be; and they can come as few as that.
    /// </summary>
    internal static MailRead? OnTheRoad(Caravan caravan, float points)
    {
        if (!On || reads.Count == 0 || ReadyIn(Now) > 0) return null;
        foreach (MailRead read in reads)
        {
            if (read.key.Length == 0 || !MailEyesRule.Fresh(Hours(read)) || LastHeard.WithKey(read.key)?.about != caravan) continue;
            if (read.faction is not { deactivated: false, defeated: false } faction || !faction.HostileTo(Faction.OfPlayer)
                || faction.def.MinPointsToGeneratePawnGroup(PawnGroupKindDefOf.Combat) > points) continue;
            double? leftThen = read.going.Valid && read.going != read.tile ? WorldPlaces.TilesApart(read.tile, read.going) : null;
            if (MailEyesRule.Finds(WorldPlaces.TilesApart(read.tile, caravan.Tile), leftThen, leftThen == null ? 0 : WorldPlaces.TilesApart(caravan.Tile, read.going))) return read;
        }
        return null;
    }

    /// <summary>They have struck on the road for what they read.</summary>
    internal static void Struck(MailRead read)
    {
        roadAt = Now;
        Forget(read);
        Acted(read, "road");
    }

    static void Acted(MailRead read, string what)
    {
        RadioLog.Add(RadioLogKind.Diplomacy, HowTheyKnew(read));
        if (Seen.Wants("radio.mail-read-acted", null, what)) Seen.Note("radio.mail-read-acted", null, HowTheyKnew(read), what);
    }

    internal static string HowTheyKnew(MailRead read) => "PhobosRadioEyes_HowTheyKnew".Translate((read.faction?.Name ?? "?").Named("FACTION"), UI.MailPaper.DateAt(read.at, read.tile).Named("TIME"), read.subject.Named("SUBJECT"),
        read.way.Named("WAY"), read.from.Named("FROM"), read.to.Named("TO")).Resolve();

    /// <summary>The game's own letter with something under it. It reads what is in braces as its own.</summary>
    internal static string Added(string why) => "{BASETEXT}\n\n" + why.Replace('{', '(').Replace('}', ')');

    static float Enough(Faction faction, float points) => Mathf.Max(points, faction.def.MinPointsToGeneratePawnGroup(PawnGroupKindDefOf.Combat) * 1.05f);

    /// <summary>
    /// The game's own ambush by a faction of our choosing, with <paramref name="why"/> under its letter. A convoy of vehicles is asked what it does about it, as for any other. False
    /// where there cannot be one here.
    /// </summary>
    internal static bool Strike(Faction faction, Caravan caravan, string why)
    {
        if (!CaravanIncidentUtility.CanFireIncidentWhichWantsToGenerateMapAt(caravan.Tile)) return false;
        IncidentDef def = MailEyesDefOf.PhobosRadio_MailAmbush;
        IncidentParms parms = StorytellerUtility.DefaultParmsNow(def.category, caravan);
        parms.faction = faction;
        parms.forced = true;
        parms.points = Enough(faction, parms.points);
        parms.customLetterText = Added(why);
        return def.Worker.TryExecute(parms);
    }

    // ---- Testing ----

    /// <summary>
    /// For testing: the nearest enemy read three hours ago of a caravan home has heard from, and the storyteller's own ambush for it comes now. The first caravan where one can
    /// be. What came of it, in words.
    /// </summary>
    internal static string ReadNow(Map home)
    {
        if (!On) return "The setting is off: nobody reads the mail.";
        if (Enemies().OrderBy(enemy => WorldPlaces.TilesApart(home.Tile, enemy.Tile)).FirstOrDefault()?.Faction is not { } faction) return "No enemy has a radio.";
        IncidentDef def = MailEyesDefOf.PhobosRadio_ReadMailAmbush;
        var told = new List<string>();
        roadAt = 0;
        foreach (HeardTrack track in LastHeard.Tracks.ToList())
        {
            if (track.Last is not { } last || track.about is not Caravan caravan) continue;
            reads.RemoveAll(old => old.key == track.key);
            reads.Add(new MailRead { faction = faction, key = track.key, subject = track.name, from = track.name, to = home.Parent.LabelCap, way = RadioMailDefOf.PhobosRadio_ByVoice.label,
                at = Now - MailEyesRule.RoadHoursLeast * GenDate.TicksPerHour, tile = last.tile, going = track.going });
            IncidentParms parms = StorytellerUtility.DefaultParmsNow(def.category, caravan);
            parms.points = Enough(faction, parms.points);
            bool found = CaravanIncidentUtility.CanFireIncidentWhichWantsToGenerateMapAt(caravan.Tile) && def.Worker.TryExecute(parms);
            told.Add("  " + track.name + ": " + (found ? "found" : "not where the report said, or no ambush can be here"));
            if (found) break;
        }
        return told.Count == 0 ? "Nobody away has been heard from." : faction.Name + " has read of them:\n" + string.Join("\n", told);
    }

    /// <summary>For testing (Radio 0.616.0): the nearest enemy has read of how many live at this home. What they know now, in words.</summary>
    internal static string ReadOfHome(Map home)
    {
        if (!On) return "The setting is off: nobody reads the mail.";
        if (Enemies().OrderBy(enemy => WorldPlaces.TilesApart(home.Tile, enemy.Tile)).FirstOrDefault()?.Faction is not { } faction) return "No enemy has a radio.";
        string name = home.Parent.LabelCap;
        var read = new MailRead { faction = faction, subject = name, from = name, to = name, way = RadioMailDefOf.PhobosRadio_ByVoice.label, at = Now, tile = home.Tile };
        int people = home.mapPawns.FreeColonistsCount;
        reads.RemoveAll(old => old.key.Length == 0 && old.home == home.Parent && old.faction == faction);
        Learn(read, home.Parent, people, trouble: false);
        reads.Add(read);
        return faction.Name + " has read that " + people + " live at " + name + ". Their next raid there says so.";
    }

    /// <summary>For testing: enemies have had the hours they need to reach each caravan they read of. How many reports those are.</summary>
    internal static int AllReady()
    {
        roadAt = 0;
        int road = 0;
        foreach (MailRead read in reads)
        {
            if (read.key.Length == 0) continue;
            read.at = System.Math.Min(read.at, Now - MailEyesRule.RoadHoursLeast * GenDate.TicksPerHour);
            road++;
        }
        return road;
    }
}

/// <summary>
/// Enemies who read where a caravan is come for it (Radio 0.616.0; docs/development/world/storyteller-timers.md, ST2, slice st-s3; the owner's card of 30 Dec 2026: "Its own
/// ambush, storyteller picks"). <b>The storyteller picks when, and how strong</b>: an ordinary ambush of a caravan any storyteller may choose, which can fire only while a report
/// they read is fresh and the caravan is still where it said it would be.
/// <para>Cost: when a storyteller asks, a look at the few reports read; nothing with none.</para>
/// </summary>
public sealed class IncidentWorker_PhobosReadMailAmbush : IncidentWorker_PhobosKnownAmbush
{
    protected override bool CanFireNowSub(IncidentParms parms) =>
        parms.target is Caravan caravan && MailEyes.OnTheRoad(caravan, parms.points) != null && base.CanFireNowSub(parms);

    protected override bool TryExecuteWorker(IncidentParms parms)
    {
        if (parms.target is not Caravan caravan || MailEyes.OnTheRoad(caravan, parms.points) is not { } read) return false;
        parms.faction = read.faction;
        parms.customLetterText = MailEyes.Added(MailEyes.HowTheyKnew(read));
        if (!base.TryExecuteWorker(parms)) return false;
        MailEyes.Struck(read);
        return true;
    }
}

/// <summary>
/// The game's ambush by enemies, with the one who chose the place given rather than drawn (Radio 0.197.0): by whoever wrote a false letter, at the place and on the day it named. Only
/// ever run by <see cref="MailEyes.Strike"/>, never by the storyteller.
/// </summary>
public sealed class IncidentWorker_MailAmbush : IncidentWorker_PhobosKnownAmbush
{
    protected override bool CanFireNowSub(IncidentParms parms) => parms.faction != null;
}

[DefOf]
public static class MailEyesDefOf
{
    public static IncidentDef PhobosRadio_MailAmbush = null!;
    /// <summary>The one a storyteller may pick (Radio 0.616.0).</summary>
    public static IncidentDef PhobosRadio_ReadMailAmbush = null!;
    public static WorldObjectDef PhobosRadio_Meeting = null!;
    public static ThingDef PhobosRadio_CodeBook = null!;
    public static ThingDef PhobosRadio_Mailbag = null!;
    public static JobDef PhobosRadio_WriteCodeBook = null!;
    public static SatelliteMailDef PhobosRadio_BagAsk = null!;
    /// <summary>A home of the colony's, read of in its own mail (Radio 0.616.0).</summary>
    public static PhobosWayOfLearningDef PhobosRadio_WayReadInMail = null!;

    static MailEyesDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(MailEyesDefOf));
}
