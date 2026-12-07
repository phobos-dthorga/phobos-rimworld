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
/// The postmarks on what the radio carries (Radio 0.184.0; docs/development/radio-mail.md, ML2): a piece of mail notes each place it passes as it passes it, so a letter says
/// truly where it has been. A satellite has a postmark with no place on the map. The answer starts afresh from where it was written; what a satellite lost and is sent again
/// keeps only the way that led home.
/// <para>Cost: a few words for each leg a piece finishes. Nothing looks for them in between.</para>
/// </summary>
public static class MailRoutes
{
    /// <summary>How far jamming must raise the noise on a hop for it to be marked, in dB [A]: as loud as all the other noise there together.</summary>
    public const double JamMarkDb = 3;
    /// <summary>The answer is written: its kind may give it a size of its own. One that throws is named, and the answer goes as any other would.</summary>
    static void Written(SatelliteMailItem item)
    {
        try
        {
            item.def?.Worker.Written(item);
        }
        catch (System.Exception error)
        {
            RadioMod.Logger.Error("The answer of " + item.townName + " (" + (item.def?.defName ?? "?") + ") could not be given its size; it goes at its kind's own.", error);
        }
    }

    /// <summary>A leg is across. Where a piece crosses with no satellite, its leg up is the whole way, and the one down nothing.</summary>
    internal static void Crossed(SatelliteMailItem item, MailStage leg)
    {
        if (leg == MailStage.Answering)
        {
            item.wayThere = Text(item.marks);
            Written(item);
        }
        // By steps, each step has noted itself (Stepped).
        else if (item.bySteps) return;
        // A home that has flown on has its mail at whichever home takes it now.
        WorldObject? home = item.HomeMap?.Parent ?? item.home;
        string homeName = home?.LabelCap ?? "?", farName = item.Far?.LabelCap ?? item.townName;
        switch (leg)
        {
            case MailStage.UpFromHome:
                Begin(item, homeName, home, item.sentAt);
                Left(item, home, item.Far, farName, back: false);
                if (item.byRadio) MailEyes.Hop(item.letter, home, item.Far, WayOf(item));
                break;
            case MailStage.DownToTown:
                CameDown(item, item.Far, farName, item.FarMap);
                if (!item.byMicrowave && !item.byRadio) MailEyes.Hop(item.letter, home, item.Far, RadioMailDefOf.PhobosRadio_BySatellite);
                break;
            case MailStage.Answering:
                Begin(item, farName, item.Far, item.At);
                break;
            case MailStage.UpFromTown:
                // One sent again keeps only where it was written; an answer to what came by road has not even that yet.
                if (item.marks.Count == 0) Begin(item, farName, item.Far, item.sentAt);
                else item.marks.RemoveRange(1, item.marks.Count - 1);
                Left(item, item.Far, home, homeName, back: true);
                break;
            case MailStage.DownToHome:
                // Under way since before there were postmarks: at least where from, and by what.
                if (item.marks.Count == 0)
                {
                    Begin(item, farName, item.Far, item.sentAt);
                    Aboard(item);
                }
                CameDown(item, home, homeName, item.HomeMap);
                break;
        }
    }

    static PlanetTile TileOf(WorldObject? place) => place is { Destroyed: false } ? place.Tile : PlanetTile.Invalid;

    static void Begin(SatelliteMailItem item, string name, WorldObject? place, double at)
    {
        item.marks.Clear();
        item.marks.Add(new MailPostmark(name, TileOf(place), at));
    }

    static void Add(SatelliteMailItem item, string name, PlanetTile tile, PhobosMailWayDef way) => item.marks.Add(new MailPostmark(name, tile, item.At, way));

    static void Aboard(SatelliteMailItem item) => Add(item, item.satellite?.Label ?? "?", PlanetTile.Invalid, RadioMailDefOf.PhobosRadio_BySatellite);

    static void Left(SatelliteMailItem item, WorldObject? from, WorldObject? to, string toName, bool back)
    {
        if (item.byMicrowave || item.byRadio)
        {
            PhobosMailWayDef way = WayOf(item);
            List<(string Name, PlanetTile Tile)> passed = Passed(item);
            if (back) passed.Reverse();
            foreach ((string name, PlanetTile tile) in passed) Add(item, name, tile, way);
            Add(item, toName, TileOf(to), way);
            return;
        }
        // Radio 0.179.0: a far ground station takes it there by microwave first.
        if (item.satellite is { } satellite && SatelliteMail.GroundUsed(satellite, (from as MapParent)?.Map) is { Site: WorldObject ground }) Add(item, ground.LabelCap, TileOf(ground), RadioMailDefOf.PhobosRadio_ByMicrowave);
        Aboard(item);
    }

    /// <summary>A step of a piece is behind it (Radio 0.188.0): what it passed, and the place that has it now. The first of a leg begins its marks afresh.</summary>
    internal static void Stepped(SatelliteMailItem item, MailStep step, WorldObject from)
    {
        if (item.held == null)
        {
            if (item.Stage == MailStage.UpFromHome || item.marks.Count == 0) Begin(item, step.fromName, from, item.sentAt);
            else item.marks.RemoveRange(1, item.marks.Count - 1);
        }
        int before = item.marks.Count;
        if (step.satellite is { } satellite) item.marks.Add(new MailPostmark(satellite.Label, PlanetTile.Invalid, step.aboard, RadioMailDefOf.PhobosRadio_BySatellite));
        else if (step.way == RadioMailDefOf.PhobosRadio_ByMicrowave && step.to is { } to && Backbone.Fastest(from, to) is { } way)
            foreach ((BackboneLink link, bool forward) in Backbone.Links(way))
                if ((forward ? link.b.place : link.a.place) is { } site && site != to) item.marks.Add(new MailPostmark(site.LabelCap, TileOf(site), step.ends, step.way));
        item.marks.Add(new MailPostmark(step.toName, TileOf(step.to), step.ends, step.way ?? RadioMailDefOf.PhobosRadio_ByHF));
        // Radio 0.311.0 (MA26): a hop by HF that jamming slowed is marked where it came, with how far the jamming raised the noise.
        if (step.satellite == null && (step.way ?? RadioMailDefOf.PhobosRadio_ByHF) == RadioMailDefOf.PhobosRadio_ByHF && step.to is { } there
            && HfMail.JammedDb(from, there) is var jammed && jammed >= JamMarkDb)
        {
            item.marks[^1].jammedDb = (float)jammed;
            if (Seen.Wants("radio.mail-jammed", null, null))
                Seen.Note("radio.mail-jammed", null, from.LabelCap + " to " + there.LabelCap, null, new[] { new KeyValuePair<string, double>("db", jammed) });
        }
        // Radio 0.279.0 (MA63): how long it waited where it was, for a pass or an opening, before its first bit left.
        if (before > 0 && before < item.marks.Count) item.marks[before].waited = System.Math.Max(0L, (long)step.begins - item.marks[before - 1].at);
        // Radio 0.197.0: whoever else heard it.
        MailEyes.Hop(item.letter, from, step.to, step.satellite != null ? RadioMailDefOf.PhobosRadio_BySatellite : step.way ?? RadioMailDefOf.PhobosRadio_ByHF);
    }

    static void CameDown(SatelliteMailItem item, WorldObject? to, string toName, Map? home)
    {
        if (item.byMicrowave || item.byRadio) return;
        PhobosMailWayDef way = RadioMailDefOf.PhobosRadio_BySatellite;
        if (item.satellite is { } satellite && SatelliteMail.GroundUsed(satellite, home) is { Site: WorldObject ground })
        {
            Add(item, ground.LabelCap, TileOf(ground), way);
            way = RadioMailDefOf.PhobosRadio_ByMicrowave;
        }
        Add(item, toName, TileOf(to), way);
    }

    /// <summary>By which way a piece goes now; a satellite's where it waits for one, and by steps the one it is on, or its next.</summary>
    public static PhobosMailWayDef WayOf(SatelliteMailItem item) =>
        item.bySteps ? (item.step ?? item.plan?.FirstOrDefault())?.way ?? RadioMailDefOf.PhobosRadio_ByHF : item.byMicrowave ? RadioMailDefOf.PhobosRadio_ByMicrowave : item.byRadio ? RadioMailDefOf.PhobosRadio_ByDataRadio : RadioMailDefOf.PhobosRadio_BySatellite;

    /// <summary>The places a piece passes with no satellite, in order from its home: the towers of its microwave way, or the relays of its data radio. One that moves has no tile.</summary>
    public static List<(string Name, PlanetTile Tile)> Passed(SatelliteMailItem item)
    {
        var passed = new List<(string, PlanetTile)>();
        if (item.HomeMap is not { } home) return passed;
        if (item.byMicrowave && SatelliteMail.Way(home, item.otherHome) is { } way)
        {
            foreach ((BackboneLink link, bool forward) in Backbone.Links(way))
                if ((forward ? link.b.place : link.a.place) is { } site && site != item.otherHome) passed.Add((site.LabelCap, TileOf(site)));
        }
        else if (item.byRadio && SatelliteMail.RadioWay(home, item.Far) is { } radio)
            foreach (RelayNode relay in radio.Through) passed.Add((relay.Label.CapitalizeFirst(), WorldPlaces.OnSurface(relay.Tile) ? relay.Tile : PlanetTile.Invalid));
        return passed;
    }

    /// <summary>The marks of what came straight from one place to another, with nothing to note on the way.</summary>
    public static List<MailPostmark> Straight(WorldObject from, WorldObject to, PhobosMailWayDef way, double left, double came) =>
        new() { new MailPostmark(from.LabelCap, TileOf(from), left), new MailPostmark(to.LabelCap, TileOf(to), came, way) };

    /// <summary>A way in words: "Saltmarsh > Kestrel Point > Amber Eyrie".</summary>
    public static string Text(IEnumerable<MailPostmark> marks) => string.Join(" > ", marks.Select(mark => mark.place));
}
