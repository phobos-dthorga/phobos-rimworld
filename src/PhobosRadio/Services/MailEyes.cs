using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A report of the colony's that an enemy has read, and what they mean to do about it. Saved.</summary>
public sealed class MailRead : IExposable
{
    public Faction? faction;
    /// <summary>What it was about: somebody on the road, by the key of their track; or else a home.</summary>
    public string key = "";
    public MapParent? home;
    /// <summary>What was read, on which hop, and when, for the letter that tells the player.</summary>
    public string subject = "", from = "?", to = "?", way = "?";
    public long at, dueAt;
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
        Scribe_Values.Look(ref dueAt, "PhobosReadDue");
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
/// near enough, or for three of them on HF. Once a game hour, a look at the few things read.</para>
/// </summary>
public static class MailEyes
{
    static List<MailRead> reads = new();
    static long roadAt, homeAt;

    static long Now => Find.TickManager.TicksAbs;
    static bool On => RadioMod.Settings.enemiesReadMail;

    public static void Clear()
    {
        reads = new List<MailRead>();
        (roadAt, homeAt) = (0, 0);
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref reads, "PhobosRadioMailRead", LookMode.Deep);
        Scribe_Values.Look(ref roadAt, "PhobosRadioMailReadRoad");
        Scribe_Values.Look(ref homeAt, "PhobosRadioMailReadHome");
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
        // Whoever means to act already has their hands full; and nobody does so again for some days.
        if (reads.Exists(read => read.key.Length > 0 == road) || Now - (road ? roadAt : homeAt) < (road ? MailEyesRule.RoadEveryDays : MailEyesRule.HomeEveryDays) * GenDate.TicksPerDay && (road ? roadAt : homeAt) > 0) return;
        List<Settlement> listeners = by.ToList();
        if (listeners.Count == 0 || !Rand.Chance((float)MailEyesRule.ReadChance(air, listeners.Count))) return;
        var read = new MailRead { faction = listeners.RandomElement().Faction, subject = message.subject, from = from, to = to, way = way.label, at = Now };
        if (road)
        {
            if (LastHeard.WithKey(message.data) is not { } track || message.marks.Count == 0) return;
            (read.key, read.tile, read.going) = (track.key, message.marks[0].tile, track.going);
            read.dueAt = Now + Rand.RangeInclusive(MailEyesRule.RoadHoursLeast, MailEyesRule.RoadHoursMost) * GenDate.TicksPerHour;
        }
        else
        {
            if (message.place is not MapParent { HasMap: true } home || !Rand.Chance((float)MailEyesRule.HomeChance(home.Map.mapPawns.FreeColonistsCount, message.grade > Phobos.Framework.Rules.MailGrade.Routine))) return;
            read.home = home;
            read.dueAt = Now + Rand.RangeInclusive(MailEyesRule.HomeHoursLeast, MailEyesRule.HomeHoursMost) * GenDate.TicksPerHour;
        }
        reads.Add(read);
        string what = road ? "road" : "home";
        if (Seen.Wants("radio.mail-read", null, what)) Seen.Note("radio.mail-read", null, read.faction?.Name + ": " + read.subject + ", " + read.way + " from " + from + " to " + to, what, new[] { new KeyValuePair<string, double>("listeners", listeners.Count) });
    }

    // ---- What they do about it ----

    internal static void Hourly()
    {
        for (int i = reads.Count - 1; i >= 0; i--)
        {
            MailRead read = reads[i];
            if (Now < read.dueAt) continue;
            bool over = !On || read.faction is not { deactivated: false } faction || !faction.HostileTo(Faction.OfPlayer) || Now - read.dueAt > MailEyesRule.WaitHours * GenDate.TicksPerHour;
            if (over || (read.key.Length > 0 ? OnTheRoad(read) : AtHome(read))) reads.RemoveAt(i);
        }
    }

    /// <summary>True when it is over: they have struck, or will not find them.</summary>
    static bool OnTheRoad(MailRead read)
    {
        if (LastHeard.WithKey(read.key)?.about is not Caravan { Destroyed: false, IsPlayerControlled: true } caravan) return true;
        double? leftThen = read.going.Valid && read.going != read.tile ? WorldPlaces.TilesApart(read.tile, read.going) : null;
        if (!MailEyesRule.Finds(WorldPlaces.TilesApart(read.tile, caravan.Tile), leftThen, leftThen == null ? 0 : WorldPlaces.TilesApart(caravan.Tile, read.going))) return true;
        if (!Strike(read.faction!, caravan, HowTheyKnew(read))) return false;
        roadAt = Now;
        Acted(read, "road");
        return true;
    }

    static bool AtHome(MailRead read)
    {
        if (read.home is not { HasMap: true } home || !home.Map.IsPlayerHome) return true;
        IncidentParms parms = StorytellerUtility.DefaultParmsNow(IncidentDefOf.RaidEnemy.category, home.Map);
        parms.faction = read.faction;
        parms.forced = true;
        parms.points = Enough(read.faction!, parms.points * (float)MailEyesRule.HomeStrength);
        parms.customLetterText = Added(HowTheyKnew(read));
        if (!IncidentDefOf.RaidEnemy.Worker.TryExecute(parms)) return false;
        homeAt = Now;
        Acted(read, "home");
        return true;
    }

    static void Acted(MailRead read, string what)
    {
        RadioLog.Add(RadioLogKind.Diplomacy, HowTheyKnew(read));
        if (Seen.Wants("radio.mail-read-acted", null, what)) Seen.Note("radio.mail-read-acted", null, HowTheyKnew(read), what);
    }

    static string HowTheyKnew(MailRead read) => "PhobosRadioEyes_HowTheyKnew".Translate((read.faction?.Name ?? "?").Named("FACTION"), UI.MailPaper.DateAt(read.at, read.tile).Named("TIME"), read.subject.Named("SUBJECT"),
        read.way.Named("WAY"), read.from.Named("FROM"), read.to.Named("TO")).Resolve();

    /// <summary>The game's own letter with something under it. It reads what is in braces as its own.</summary>
    static string Added(string why) => "{BASETEXT}\n\n" + why.Replace('{', '(').Replace('}', ')');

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

    /// <summary>For testing: the nearest enemy has read of every caravan home has heard from, and comes now. What came of it, in words.</summary>
    internal static string ReadNow(Map home)
    {
        if (Enemies().OrderBy(enemy => WorldPlaces.TilesApart(home.Tile, enemy.Tile)).FirstOrDefault()?.Faction is not { } faction) return "No enemy has a radio.";
        var told = new List<string>();
        foreach (HeardTrack track in LastHeard.Tracks.ToList())
            if (track.Last is { } last && track.about is Caravan caravan)
            {
                var read = new MailRead { faction = faction, key = track.key, subject = track.name, from = track.name, to = home.Parent.LabelCap, way = RadioMailDefOf.PhobosRadio_ByVoice.label, at = Now, tile = last.tile, going = track.going };
                told.Add("  " + track.name + ": " + (Strike(faction, caravan, HowTheyKnew(read)) ? "found" : "no ambush can be here"));
            }
        return told.Count == 0 ? "Nobody away has been heard from." : faction.Name + " has read of them:\n" + string.Join("\n", told);
    }

    /// <summary>For testing: what waits to be acted on is acted on at the next hour. How much there is.</summary>
    internal static int AllDue()
    {
        foreach (MailRead read in reads) read.dueAt = Now;
        Hourly();
        return reads.Count;
    }
}

/// <summary>
/// The game's ambush by enemies, with the one who chose the place given rather than drawn (Radio 0.197.0): by whoever read the colony's mail, or wrote a false letter. Only ever run
/// by <see cref="MailEyes.Strike"/>, never by the storyteller.
/// </summary>
public sealed class IncidentWorker_MailAmbush : IncidentWorker_Ambush_EnemyFaction
{
    protected override bool CanFireNowSub(IncidentParms parms) => parms.faction != null;

    protected override List<Pawn> GeneratePawns(IncidentParms parms)
    {
        PawnGroupMakerParms group = IncidentParmsUtility.GetDefaultPawnGroupMakerParms(PawnGroupKindDefOf.Combat, parms);
        group.generateFightersOnly = true;
        group.dontUseSingleUseRocketLaunchers = true;
        return PawnGroupMakerUtility.GeneratePawns(group).ToList();
    }
}

[DefOf]
public static class MailEyesDefOf
{
    public static IncidentDef PhobosRadio_MailAmbush = null!;
    public static WorldObjectDef PhobosRadio_Meeting = null!;
    public static ThingDef PhobosRadio_CodeBook = null!;
    public static ThingDef PhobosRadio_Mailbag = null!;
    public static JobDef PhobosRadio_WriteCodeBook = null!;
    public static SatelliteMailDef PhobosRadio_BagAsk = null!;

    static MailEyesDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(MailEyesDefOf));
}
