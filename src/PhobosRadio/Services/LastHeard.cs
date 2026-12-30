using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What there is to write of a journey since some moment: what happened, how everybody is, and what is left of fuel and food.</summary>
public sealed class RoadState
{
    /// <summary>What happened, in whole lines, the first first.</summary>
    public readonly List<string> Happened = new();
    /// <summary>Something among it went wrong.</summary>
    public bool Wrong;
    /// <summary>How many kilometres it has come since it set out; nought where nobody counts.</summary>
    public double Km;
    /// <summary>The share of fuel in the emptiest tank, with whose that is; null with no tank.</summary>
    public float? Fuel;
    public string FuelOf = "";
    /// <summary>Why it cannot go on; null while it can.</summary>
    public string? Stuck;
    /// <summary>What it travels in, in words; "" on foot.</summary>
    public string Vehicle = "";
}

/// <summary>One of the colony's caravans, convoys, aircraft or camps away from home, as it is now: what its radio would say of it.</summary>
public sealed record RoadNow(string Key, string Name, WorldObject At, PlanetTile Tile, IReadOnlyList<Pawn> People)
{
    /// <summary>The vehicle that goes with the key, where there is one.</summary>
    public Thing? Lead { get; init; }
    /// <summary>The home its radio reaches now, by what, and the relays between; null while it reaches none.</summary>
    public Map? Home { get; init; }
    /// <summary>Its signal gets home, but too faintly for anything longer than where it is.</summary>
    public bool Faint { get; init; }
    /// <summary>By how many dB its signal gets home, over what it needs (Radio 0.215.0); null while it does not.</summary>
    public double? MarginDb { get; init; }
    public PhobosMailWayDef? Way { get; init; }
    /// <summary>Its own radio, as it reaches home now (Radio 0.197.0): where others could hear it from.</summary>
    public RelayNode? Radio { get; init; }
    public IReadOnlyList<(string Name, PlanetTile Tile)> Passed { get; init; } = Array.Empty<(string, PlanetTile)>();
    public bool Moving { get; init; }
    /// <summary>It has stopped, for the night or for good: its people have time to write.</summary>
    public bool Resting { get; init; }
    public bool Aloft { get; init; }
    /// <summary>Where it makes for, and the tick (since the year nought) it ought to be there; nought for none.</summary>
    public PlanetTile Going { get; init; } = PlanetTile.Invalid;
    public long ExpectedAt { get; init; }
    /// <summary>What there is to write of it since a game tick.</summary>
    public Func<int, RoadState> State { get; init; } = static _ => new RoadState();

    /// <summary>Whether a letter or a report gets home from here now.</summary>
    public bool Talks => Home != null && !Faint;
}

/// <summary>Whoever knows the colony's caravans away from home, and whether their radios get there.</summary>
public interface IRoadSource
{
    IEnumerable<RoadNow> Look();

    /// <summary>The key of a thing on the world map that is one of them, or null.</summary>
    string? KeyOf(WorldObject at);
}

/// <summary>A place something was heard from, and when (in ticks since the year nought).</summary>
public sealed class HeardPlace : IExposable
{
    public PlanetTile tile = PlanetTile.Invalid;
    public long at;

    public void ExposeData()
    {
        Scribe_Values.Look(ref tile, "PhobosTile", PlanetTile.Invalid);
        Scribe_Values.Look(ref at, "PhobosAt");
    }
}

/// <summary>What home knows of one of its own that is away (Radio 0.189.0; docs/development/radio-mail.md, ML15): where it was heard from, what it said, and what waits for it. Saved.</summary>
public sealed class HeardTrack : IExposable
{
    public string key = "";
    public string name = "?";
    /// <summary>The last of its world objects, for the map and the player's eyes; a new one each time a caravan forms.</summary>
    public WorldObject? about;
    public Thing? lead;
    public List<Pawn> people = new();
    public List<HeardPlace> places = new();
    /// <summary>When it was last heard, nought for never, and the home that heard it.</summary>
    public long heardAt;
    public MapParent? home;
    /// <summary>What it said then: on the move or not, where to, and when it ought to be there.</summary>
    public bool moving, aloft;
    public PlanetTile going = PlanetTile.Invalid;
    public long expectedAt;
    /// <summary>Home has been told that it is overdue, and has not heard it since; when that was.</summary>
    public long missedAt;

    /// <summary>When its people set out, last wrote what happened, and last wrote of something wrong; with what that was.</summary>
    public long since, reportedAt, troubleAt;
    public string trouble = "";
    /// <summary>Up to when home knows what happened to them, and when home last wrote to them of its own accord.</summary>
    public long toldAt, writtenAt;
    /// <summary>Who has had a letter from home and has not answered it yet.</summary>
    public Pawn? owes;
    /// <summary>What its people have written and not been able to send.</summary>
    public List<PhobosMessage> waiting = new();

    public HeardPlace? Last => places.Count == 0 ? null : places[places.Count - 1];
    public bool Missed => missedAt > 0;

    public void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            if (about is { Destroyed: true }) about = null;
            if (lead is { Destroyed: true }) lead = null;
            if (home is { Destroyed: true }) home = null;
            people.RemoveAll(static pawn => pawn == null || pawn.Discarded);
        }
        Scribe_Values.Look(ref key, "PhobosKey", "");
        Scribe_Values.Look(ref name, "PhobosName", "?");
        Scribe_References.Look(ref about, "PhobosAbout");
        Scribe_References.Look(ref lead, "PhobosLead");
        Scribe_Collections.Look(ref people, "PhobosPeople", LookMode.Reference);
        Scribe_Collections.Look(ref places, "PhobosPlaces", LookMode.Deep);
        Scribe_Values.Look(ref heardAt, "PhobosHeardAt");
        Scribe_References.Look(ref home, "PhobosHome");
        Scribe_Values.Look(ref moving, "PhobosMoving");
        Scribe_Values.Look(ref aloft, "PhobosAloft");
        Scribe_Values.Look(ref going, "PhobosGoing", PlanetTile.Invalid);
        Scribe_Values.Look(ref expectedAt, "PhobosExpectedAt");
        Scribe_Values.Look(ref missedAt, "PhobosMissedAt");
        Scribe_Values.Look(ref since, "PhobosSince");
        Scribe_Values.Look(ref reportedAt, "PhobosReportedAt");
        Scribe_Values.Look(ref troubleAt, "PhobosTroubleAt");
        Scribe_Values.Look(ref trouble, "PhobosTroubleSaid", "");
        Scribe_Values.Look(ref toldAt, "PhobosToldAt");
        Scribe_Values.Look(ref writtenAt, "PhobosWrittenAt");
        Scribe_References.Look(ref owes, "PhobosOwes", saveDestroyedThings: true);
        Scribe_Collections.Look(ref waiting, "PhobosWaiting", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        people ??= new List<Pawn>();
        places ??= new List<HeardPlace>();
        waiting ??= new List<PhobosMessage>();
        people.RemoveAll(static pawn => pawn == null);
        waiting.RemoveAll(static message => message == null);
    }
}

/// <summary>
/// Position beacons and the overdue (Radio 0.189.0; docs/development/radio-mail.md, ML15; the owner's own pick of the fleet's ideas, as amateur radio's APRS does). Once a game
/// hour each of the colony's caravans, convoys and aircraft with a radio that gets home says where it is and when it ought to arrive: a burst of a second, which takes no
/// channel and which even a faint signal carries. Home keeps the trail. <b>Only one that has been heard can be missed</b>: when its silence has outlasted what it said
/// (<see cref="OverdueRule"/>), one Immediate message says who, when and where last.
/// <para>What its people write goes by the same look: <see cref="RoadPost"/>.</para>
/// <para>Cost: once a game hour, one kept way home a caravan (the one its own line shows), and for one that is in no caravan any more a look for its people. Nothing in between.
/// A trail is drawn only for what is selected or open in the mail.</para>
/// </summary>
public static class LastHeard
{
    /// <summary>How long one that never comes back is remembered once it was missed.</summary>
    const long ForgetTicks = 30L * GenDate.TicksPerDay;

    static List<HeardTrack> tracks = new();
    /// <summary>The keys of those in the air at the last look (Radio 0.256.0, for the satellite planner): worked out each hour, never saved.</summary>
    static readonly HashSet<string> aloft = new();

    /// <summary>Who knows the caravans: on its own, only which there are; a tie-in also whether their radios get home.</summary>
    public static IRoadSource Source { get; set; } = new CaravansOnly();

    public static IReadOnlyList<HeardTrack> Tracks => tracks;

    /// <summary>Somebody lives in another body now: an answer they owe is theirs there. Who is on a road goes by the bodies on it.</summary>
    internal static void Follow(PersonMove move)
    {
        foreach (HeardTrack track in tracks) track.owes = Persons.After(move, track.owes);
    }
    /// <summary>Goes up at each look, and whenever something is written to or from the road.</summary>
    public static int Version { get; private set; }

    internal static void Changed() => Version++;

    public static void Clear()
    {
        tracks = new List<HeardTrack>();
        aloft.Clear();
        RoadPost.Clear();
        Version++;
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref tracks, "PhobosRadioLastHeard", LookMode.Deep);
        RoadPost.ExposeData();
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        tracks ??= new List<HeardTrack>();
        tracks.RemoveAll(static track => track == null || track.key.Length == 0);
    }

    /// <summary>The colony's own in the air, as the last hourly look found them, heard at home or not.</summary>
    public static IEnumerable<HeardTrack> Aloft()
    {
        if (aloft.Count == 0) yield break;
        foreach (HeardTrack track in tracks)
            if (aloft.Contains(track.key)) yield return track;
    }

    public static HeardTrack? WithKey(string? key)
    {
        if (key == null) return null;
        foreach (HeardTrack track in tracks)
            if (track.key == key) return track;
        return null;
    }

    /// <summary>What home knows of something on the world map, or null.</summary>
    public static HeardTrack? Of(WorldObject? at) => at == null || tracks.Count == 0 ? null : WithKey(Source.KeyOf(at));

    /// <summary>What home knows of somebody who is away, or null.</summary>
    public static HeardTrack? Of(Pawn pawn)
    {
        foreach (HeardTrack track in tracks)
            if (track.people.Contains(pawn)) return track;
        return null;
    }

    static long Now => Find.TickManager.TicksAbs;

    public static void Hourly()
    {
        var seen = new HashSet<string>();
        aloft.Clear();
        foreach (RoadNow road in Source.Look().ToList())
        {
            if (!seen.Add(road.Key)) continue;
            if (road.Aloft) aloft.Add(road.Key);
            Follow(WithKey(road.Key) ?? Begin(road), road);
        }
        for (int i = tracks.Count - 1; i >= 0; i--)
        {
            HeardTrack track = tracks[i];
            if (seen.Contains(track.key)) continue;
            if (Elsewhere(track, seen) is { } stays) Follow(track, stays);
            else if (Over(track, seen)) Close(track);
            else Miss(track);
        }
        Version++;
    }

    static HeardTrack Begin(RoadNow road)
    {
        var track = new HeardTrack { key = road.Key, since = Now };
        tracks.Add(track);
        return track;
    }

    static void Follow(HeardTrack track, RoadNow road)
    {
        (track.name, track.about, track.lead) = (road.Name, road.At, road.Lead ?? track.lead);
        track.people = road.People.ToList();
        PhobosMail.KnowOurs(track.key, track.name, MailOften.Daily);
        if (road.Home is { } home) Heard(track, road, home);
        SignalBook.Note(SignalBook.Road(track), road.Home != null ? road.MarginDb : null);
        RoadPost.Pass(track, road);
        Miss(track);
    }

    static void Heard(HeardTrack track, RoadNow road, Map home)
    {
        long now = Now;
        bool back = track.Missed;
        (track.heardAt, track.home, track.missedAt) = (now, home.Parent, 0);
        (track.moving, track.aloft, track.going, track.expectedAt) = (road.Moving, road.Aloft, road.Going, road.ExpectedAt);
        if (track.Last is { } last && last.tile == road.Tile) last.at = now;
        else track.places.Add(new HeardPlace { tile = road.Tile, at = now });
        int most = Math.Max(2, RadioRulesDef.Current.trailPlaces);
        if (track.places.Count > most) track.places.RemoveRange(0, track.places.Count - most);
        string how = road.Aloft ? "flight" : road.Lead != null ? "convoy" : "foot";
        if (Seen.Wants("radio.beacon", road.Lead, how)) Seen.Note("radio.beacon", road.Lead, track.name + ", " + WorldDistance.Where(road.Tile), how);
        if (!back) return;
        string words = "PhobosRadioAway_BackWords".Translate(track.name.Named("NAME"), WorldDistance.Where(road.Tile).Named("PLACE"), home.Parent.LabelCap.Named("HOME")).Resolve();
        PhobosMail.Deliver(Message(track, RoadDefOf.PhobosRadio_Overdue, MailGrade.Routine, "PhobosRadioAway_BackSubject".Translate(track.name.Named("NAME")).Resolve(), words, home.Parent));
        RadioLog.Add(RadioLogKind.Watch, words);
        if (Seen.Wants("radio.heard-again", road.Lead)) Seen.Note("radio.heard-again", road.Lead, track.name);
    }

    /// <summary>A message about one of them, with where it was last heard as its one postmark before home.</summary>
    static PhobosMessage Message(HeardTrack track, PhobosMailKindDef kind, MailGrade grade, string subject, string words, MapParent home)
    {
        PhobosMessage message = OwnPost.From(new PhobosMessage(kind, grade, subject, words), track.key, track.name).To(home);
        if (track.Last is { } last) message.marks.Add(new MailPostmark(WorldDistance.Where(last.tile), last.tile, last.at));
        message.data = track.key;
        return message;
    }

    static void Miss(HeardTrack track)
    {
        if (track.Missed || track.Last is not { } last || !OverdueRule.Overdue(Now, track.heardAt, track.expectedAt, track.moving, RadioRulesDef.Current.overdue, GenDate.TicksPerHour)) return;
        // With nobody left at a station to notice, nobody does.
        if (HomeThatWaits(track) is not { } home) return;
        track.missedAt = Now;
        string words = "PhobosRadioAway_OverdueWords".Translate(track.name.Named("NAME"), DayAndHour(track.heardAt, home.Parent.Tile).Named("TIME"), WorldDistance.Where(last.tile).Named("PLACE")).Resolve();
        if (track.expectedAt > 0)
            words += " " + "PhobosRadioAway_OverdueDue".Translate(WorldDistance.Where(track.going).Named("PLACE"), DayAndHour(track.expectedAt, home.Parent.Tile).Named("TIME")).Resolve();
        PhobosMessage message = Message(track, RoadDefOf.PhobosRadio_Overdue, MailGrade.Immediate, "PhobosRadioAway_OverdueSubject".Translate(track.name.Named("NAME")).Resolve(), words, home.Parent);
        message.note = "PhobosRadioAway_OverdueNote".Translate().Resolve();
        PhobosMail.Deliver(message);
        RadioLog.Add(RadioLogKind.Watch, words);
        if (Seen.Wants("radio.overdue", track.lead))
            Seen.Note("radio.overdue", track.lead, words, null, new[] { new KeyValuePair<string, double>("silentHours", (Now - track.heardAt) / (double)GenDate.TicksPerHour) });
    }

    static Map? HomeThatWaits(HeardTrack track)
    {
        if (track.home is { HasMap: true } heard && heard.Map.IsPlayerHome && SatelliteMail.HasStation(heard.Map)) return heard.Map;
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome && SatelliteMail.HasStation(map)) return map;
        return null;
    }

    // ---- In no caravan ----

    static Map? MapOf(Thing? thing) => thing is { Destroyed: false } ? thing.MapHeld : null;

    /// <summary>Its people, or its vehicle, stand on a map that is no home of the colony's: a camp, a fight, somebody's town.</summary>
    static RoadNow? Elsewhere(HeardTrack track, HashSet<string> seen)
    {
        List<Pawn> there = track.people.Where(static pawn => !pawn.Dead && pawn.MapHeld is { IsPlayerHome: false }).ToList();
        Map? map = there.Count > 0 ? there[0].MapHeld : MapOf(track.lead);
        if (map == null || map.IsPlayerHome || map.Parent == null) return null;
        // Two of them on one map stay two: each has its own people.
        Pawn? caller = there.FirstOrDefault(static pawn => pawn.Spawned && !pawn.Downed);
        RemoteHome? reach = null;
        if (caller != null)
            foreach (RemoteHome home in RemoteReach.Of(caller))
            {
                reach = home;
                break;
            }
        RadioRulesDef rules = RadioRulesDef.Current;
        bool heard = reach is { } way && (way.Morse || way.Digital || rules.MarginBands.Classify(way.MarginDb) != LinkOutcome.NoContact);
        return new RoadNow(track.key, track.name, map.Parent, map.Tile, there)
        {
            Lead = track.lead, Home = heard ? reach!.Value.Home : null, Faint = heard && !reach!.Value.Morse && !reach.Value.Digital && reach.Value.MarginDb < rules.workableDb,
            MarginDb = heard ? reach!.Value.MarginDb : null, Way = RadioMailDefOf.PhobosRadio_ByVoice, Resting = there.Count > 0 && !there.Any(static pawn => pawn.Drafted),
        };
    }

    /// <summary>They are home, or have joined another caravan, or nobody is left and none of them was ever missed.</summary>
    static bool Over(HeardTrack track, HashSet<string> seen)
    {
        List<Pawn> alive = track.people.Where(static pawn => !pawn.Dead && !pawn.Destroyed && pawn.Faction == Faction.OfPlayer).ToList();
        if (alive.Any(static pawn => pawn.MapHeld is { IsPlayerHome: true }) || alive.Count == 0 && MapOf(track.lead) is { IsPlayerHome: true }) return true;
        if (alive.Any(pawn => pawn.GetCaravan() is { IsPlayerControlled: true } other && Source.KeyOf(other) is { } key && seen.Contains(key))) return true;
        return track.heardAt <= 0 ? alive.Count == 0 : track.Missed && Now - track.missedAt > ForgetTicks;
    }

    static void Close(HeardTrack track)
    {
        tracks.Remove(track);
        Map? home = track.people.Select(static pawn => pawn.MapHeld).FirstOrDefault(static map => map is { IsPlayerHome: true }) ?? MapOf(track.lead);
        RoadPost.CameHome(track, home is { IsPlayerHome: true } ? home : null);
        PhobosMail.Forget(track.key);
        SignalBook.Forget(SignalBook.Road(track));
    }

    // ---- Words ----

    /// <summary>A day and an hour by the clock of a place: "13th of Aprimay, 22h".</summary>
    public static string DayAndHour(long at, PlanetTile tile)
    {
        UnityEngine.Vector2 where = Find.WorldGrid.LongLatOf(tile);
        return "PhobosRadioAway_DayHour".Translate(GenDate.DateShortStringAt(at, where).Named("DAY"), GenDate.HourOfDay(at, where.x).Named("HOUR")).Resolve();
    }

    static string Ago(long at) => ((int)Math.Max(0, Now - at)).ToStringTicksToPeriod(allowSeconds: false);

    /// <summary>One line: when and where it was last heard, and that it is overdue where it is. Null for one that was never heard.</summary>
    public static string? Line(HeardTrack? track)
    {
        if (track?.Last is not { } last) return null;
        if (track.Missed) return "PhobosRadioAway_LineOverdue".Translate(Ago(track.heardAt).Named("TIME"), WorldDistance.Where(last.tile).Named("PLACE")).Resolve();
        // Heard within the hour it needs no words about where it is: it is there.
        return Now - track.heardAt <= GenDate.TicksPerHour + 250 ? "PhobosRadioAway_LineNow".Translate().Resolve()
            : "PhobosRadioAway_LineHeard".Translate(Ago(track.heardAt).Named("TIME"), WorldDistance.Where(last.tile).Named("PLACE")).Resolve();
    }

    /// <summary>How many letters wait for it, and from it; null with neither.</summary>
    public static string? MailLine(HeardTrack track)
    {
        int there = RoadPost.WaitingFor(track).Count(), back = track.waiting.Count;
        return there + back == 0 ? null : "PhobosRadioAway_LineMail".Translate(there.Named("THERE"), back.Named("BACK")).Resolve();
    }

    /// <summary>Both lines of something on the world map, as its inspect pane and the fleet board show them.</summary>
    public static IEnumerable<string> Lines(WorldObject at)
    {
        if (Of(at) is not { } track) yield break;
        if (Line(track) is { } heard)
        {
            // Test row 1298: the line its pane shows, by how it travels.
            string how = track.aloft ? "flight" : track.lead != null ? "convoy" : "foot";
            if (Seen.Wants("radio.heard-line", track.lead, how)) Seen.Note("radio.heard-line", track.lead, track.name + ": " + heard, how);
            yield return heard;
        }
        if (MailLine(track) is { } mail) yield return mail;
    }

    // ---- Testing ----

    /// <summary>For testing: every one that was heard falls silent for so long that it is overdue, and the next look says so.</summary>
    internal static int MakeOverdue()
    {
        int count = 0;
        foreach (HeardTrack track in tracks)
        {
            if (track.heardAt <= 0 || track.Missed) continue;
            track.heardAt = track.expectedAt = Now - 4L * GenDate.TicksPerDay;
            Miss(track);
            if (track.Missed) count++;
        }
        return count;
    }
}

/// <summary>The colony's caravans with nobody to say whether their radios get home: they can still fetch and leave mail where it is held for them.</summary>
public sealed class CaravansOnly : IRoadSource
{
    public IEnumerable<RoadNow> Look()
    {
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
            if (caravan.IsPlayerControlled && Of(caravan) is { } road) yield return road;
    }

    public string? KeyOf(WorldObject at) => at is Caravan { IsPlayerControlled: true } caravan ? KeyFor(caravan) : null;

    /// <summary>The key of people on foot: that of one of them home knows already, or else of the first among them.</summary>
    public static string? KeyFor(Caravan caravan)
    {
        Pawn? first = null;
        foreach (Pawn pawn in caravan.PawnsListForReading)
        {
            if (!pawn.IsColonist || pawn.Dead || Persons.LeftBehind(pawn)) continue;
            if (LastHeard.WithKey(KeyFor(pawn)) != null) return KeyFor(pawn);
            if (first == null || pawn.thingIDNumber < first.thingIDNumber) first = pawn;
        }
        return first == null ? null : KeyFor(first);
    }

    // Whoever lives in the body, or a caravan would be another one for as long as somebody borrows it.
    static string KeyFor(Pawn pawn) => "PhobosRoad_" + Persons.SettledOf(pawn);

    /// <summary>A caravan on foot as it is, its radio left out; null with none of the colony's people in it.</summary>
    public static RoadNow? Of(Caravan caravan)
    {
        if (KeyFor(caravan) is not { } key) return null;
        List<Pawn> people = caravan.PawnsListForReading.Where(static pawn => pawn.IsColonist && !pawn.Dead).ToList();
        bool moving = caravan.pather.MovingNow;
        int ticks = caravan.pather.Moving ? CaravanArrivalTimeEstimator.EstimatedTicksToArrive(caravan, allowCaching: true) : 0;
        return new RoadNow(key, caravan.LabelCap, caravan, caravan.Tile, people)
        {
            Moving = moving, Resting = !moving, Going = caravan.pather.Moving ? caravan.pather.Destination : PlanetTile.Invalid,
            ExpectedAt = ticks > 0 ? Find.TickManager.TicksAbs + ticks : 0, State = static _ => new RoadState(),
        };
    }
}
