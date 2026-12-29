using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Notices;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Recon;

/// <summary>One sighting of a thing on the move in a recon picture (Radio 0.448.0): what it was, where and when the picture was taken. Saved.</summary>
public sealed class ReconSighting : IExposable
{
    public int thing;
    public PlanetTile tile = PlanetTile.Invalid;
    public int taken;
    public string label = "", faction = "";

    public void ExposeData()
    {
        Scribe_Values.Look(ref thing, "PhobosTrackThing");
        Scribe_Values.Look(ref tile, "PhobosTrackTile", PlanetTile.Invalid);
        Scribe_Values.Look(ref taken, "PhobosTrackTaken");
        Scribe_Values.Look(ref label, "PhobosTrackLabel", "");
        Scribe_Values.Look(ref faction, "PhobosTrackFaction", "");
    }
}

/// <summary>
/// Where a thing on the move should be heading (Radio 0.448.0), from its last two sightings: the line it was on, its pace, the road ahead of it where it
/// keeps to one, and the place it should reach and when. One a thing, the newest. Saved.
/// </summary>
public sealed class ReconTrack : IExposable
{
    public int thing;
    public string label = "";
    /// <summary>Whose it is, by name (Radio 0.591.0); empty for nobody's, and in a prediction from an older save.</summary>
    public string faction = "";
    public PlanetTile earlier = PlanetTile.Invalid, last = PlanetTile.Invalid;
    /// <summary>When it was last seen, in game ticks; its pace in tiles a day; its margin as a share (<see cref="TrackRule.Margin"/>).</summary>
    public int lastSeen;
    public float pace, margin;
    /// <summary>The road ahead of it, from where it was last seen, as tile numbers on its layer; empty off a road.</summary>
    public List<int> road = new();
    /// <summary>The place it should reach, in words, and when (ticks), or -1 for nowhere known; whether that is one of the colony's homes.</summary>
    public string goal = "";
    public PlanetTile goalTile = PlanetTile.Invalid;
    public int arrives = -1;
    public bool coming;
    /// <summary>When it was first due to be told with the recon report, in game ticks, and at which home (Radio 0.591.0; <see cref="ReconNews"/>); 0 once it has been, or was told at once.</summary>
    public int untold;
    public MapParent? home;
    /// <summary>Whether its patch has been drawn once, for the tests' note.</summary>
    public bool drawn;

    public void ExposeData()
    {
        Scribe_Values.Look(ref thing, "PhobosTrackThing");
        Scribe_Values.Look(ref label, "PhobosTrackLabel", "");
        Scribe_Values.Look(ref faction, "PhobosTrackFaction", "");
        Scribe_Values.Look(ref earlier, "PhobosTrackEarlier", PlanetTile.Invalid);
        Scribe_Values.Look(ref last, "PhobosTrackLast", PlanetTile.Invalid);
        Scribe_Values.Look(ref lastSeen, "PhobosTrackLastSeen");
        Scribe_Values.Look(ref pace, "PhobosTrackPace");
        Scribe_Values.Look(ref margin, "PhobosTrackMargin");
        Scribe_Collections.Look(ref road, "PhobosTrackRoad", LookMode.Value);
        Scribe_Values.Look(ref goal, "PhobosTrackGoal", "");
        Scribe_Values.Look(ref goalTile, "PhobosTrackGoalTile", PlanetTile.Invalid);
        Scribe_Values.Look(ref arrives, "PhobosTrackArrives", -1);
        Scribe_Values.Look(ref coming, "PhobosTrackComing");
        Scribe_Values.Look(ref untold, "PhobosTrackUntold");
        if (Scribe.mode == LoadSaveMode.Saving && home is { Destroyed: true }) home = null;
        Scribe_References.Look(ref home, "PhobosTrackHome");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) road ??= new List<int>();
    }

    public double HoursSince => (Find.TickManager.TicksGame - lastSeen) / (double)GenDate.TicksPerHour;
    public double HoursToArrive => arrives < 0 ? double.PositiveInfinity : (arrives - lastSeen) / (double)GenDate.TicksPerHour;
}

/// <summary>
/// Track prediction (Radio 0.448.0; docs/development/computers-kit.md, "Track prediction"; the owner's cards of 13 Dec 2026: "A line plus a map patch",
/// "Every mover, loud if coming", "Sightings, roads and towns"). Every reading of a recon picture, by eye or by a computer, writes a sighting of each thing
/// on the move it found; after the research, a computer's work-up follows each such thing with an older sighting: its pace from the last two, along its
/// road where it keeps to one, else on a straight line on the globe; where it should be going (a town ahead on its road, or, for a hostile, one of the
/// colony's homes ahead within the margin); and when, give or take. Predicted from what was seen, never from the game's record of where a thing is going.
/// <para>Cost: one dictionary write for each thing on the move found in a reading; at the end of a work-up, for each with an older sighting, one road walk
/// of at most <see cref="TrackRule.RoadTiles"/> tiles and one pass over the world's towns. The map patch: nothing unless the planet is shown; then one
/// mark a live prediction a frame. Old sightings and predictions are pruned once a day.</para>
/// </summary>
public static class ReconTracks
{
    /// <summary>Two sightings of a thing closer than this, in hours, are one [authored]: the newer stands, so pictures joined by fusion give no false pace.</summary>
    public const double SameSightingHours = 1;

    static Dictionary<int, List<ReconSighting>> sightings = new();
    static List<ReconTrack> tracks = new();
    static int nextForget;

    public static IReadOnlyList<ReconTrack> Tracks => tracks;

    public static void Clear() => (sightings, tracks, nextForget) = (new Dictionary<int, List<ReconSighting>>(), new List<ReconTrack>(), 0);

    public static void ExposeData()
    {
        List<ReconSighting> all = sightings.Values.SelectMany(one => one).ToList();
        Scribe_Collections.Look(ref all, "PhobosTrackSightings", LookMode.Deep);
        Scribe_Collections.Look(ref tracks, "PhobosTracks", LookMode.Deep);
        if (Scribe.mode is not (LoadSaveMode.LoadingVars or LoadSaveMode.PostLoadInit)) return;
        tracks ??= new List<ReconTrack>();
        tracks.RemoveAll(one => one == null);
        sightings = new Dictionary<int, List<ReconSighting>>();
        foreach (ReconSighting one in all ?? new List<ReconSighting>())
            if (one != null) Of(one.thing).Add(one);
        foreach (List<ReconSighting> each in sightings.Values) each.Sort((x, y) => x.taken.CompareTo(y.taken));
    }

    static List<ReconSighting> Of(int thing)
    {
        if (!sightings.TryGetValue(thing, out List<ReconSighting>? of)) sightings[thing] = of = new List<ReconSighting>();
        return of;
    }

    /// <summary>A reading found a thing in a picture: a thing on the move is a sighting, at most <see cref="TrackRule.KeptPerThing"/> kept for it.</summary>
    internal static void Saw(ReconSeen seen, int taken)
    {
        if (seen.thing <= 0 || !seen.at.Valid) return;
        List<ReconSighting> of = Of(seen.thing);
        int same = Mathf.RoundToInt((float)(SameSightingHours * GenDate.TicksPerHour));
        of.RemoveAll(one => Mathf.Abs(one.taken - taken) < same && one.taken <= taken);
        if (of.Any(one => Mathf.Abs(one.taken - taken) < same)) return;
        of.Add(new ReconSighting { thing = seen.thing, tile = seen.at, taken = taken, label = seen.label, faction = seen.faction });
        of.Sort((x, y) => x.taken.CompareTo(y.taken));
        while (of.Count > TrackRule.KeptPerThing) of.RemoveAt(0);
    }

    /// <summary>
    /// A work-up has read a picture: each thing on the move it found, with an older sighting, is followed. One heading for the colony is told at once, once a sighting however many senses
    /// saw it; any other waits for the home's recon report, and only where it is new or has changed course since it was last told of (Radio 0.591.0; SI59 and SI60).
    /// </summary>
    internal static void Predict(ReconPicture picture, Thing computer)
    {
        foreach (ReconSeen seen in picture.seen)
        {
            if (seen.thing <= 0 || !sightings.TryGetValue(seen.thing, out List<ReconSighting>? of) || of.Count < 2) continue;
            // Only what this reading found: its sighting is the picture's.
            if (!of.Any(one => one.taken == picture.taken)) continue;
            if (Make(of, ReconPictures.Hostile(seen)) is not { } track) continue;
            ReconTrack? before = tracks.Find(one => one.thing == track.thing);
            tracks.RemoveAll(one => one.thing == track.thing);
            tracks.Add(track);
            track.home = computer.MapHeld?.Parent;
            bool sameSighting = before != null && track.lastSeen - before.lastSeen < SameSightingHours * GenDate.TicksPerHour;
            if (!track.coming)
            {
                track.untold = before is { untold: > 0 } ? before.untold : before is { coming: false } && SameCourse(before, track) ? 0 : Find.TickManager.TicksGame;
                if (track.untold > 0) ReconNews.Waits();
            }
            Log(track, of, computer, tell: track.coming && !(before is { coming: true } && before.goalTile == track.goalTile && sameSighting));
        }
    }

    /// <summary>Whether a thing is still going where it was: to the same place, or, with none known, the same way.</summary>
    static bool SameCourse(ReconTrack before, ReconTrack now) => before.goalTile == now.goalTile && (now.goalTile.Valid || WayOf(before) == WayOf(now));

    /// <summary>A prediction from a thing's sightings, or null when it has not moved between the last two.</summary>
    static ReconTrack? Make(List<ReconSighting> of, bool hostile)
    {
        ReconSighting a = of[of.Count - 2], b = of[of.Count - 1];
        if (a.tile == b.tile || !WorldPlaces.SameLayer(a.tile, b.tile)) return null;
        double gapHours = (b.taken - a.taken) / (double)GenDate.TicksPerHour;
        float tiles = WorldPlaces.TilesApart(a.tile, b.tile);
        double pace = TrackRule.Pace(tiles, gapHours);
        if (TrackRule.StandsStill(pace)) return null;
        var track = new ReconTrack
        {
            thing = b.thing, label = b.label, faction = b.faction, earlier = a.tile, last = b.tile, lastSeen = b.taken, pace = (float)pace,
            margin = (float)TrackRule.Margin(gapHours, of.Count),
        };
        List<PlanetTile> road = Road(b.tile, a.tile);
        // On a road: the first town on it ahead, or for a hostile the first of the colony's homes.
        Settlement? goal = null;
        int along = -1;
        for (int i = 1; i < road.Count && goal == null; i++)
            if (Find.WorldObjects.SettlementAt(road[i]) is { } town && (!hostile || town.Faction is { IsPlayer: true })) (goal, along) = (town, i);
        if (goal != null) road.RemoveRange(along + 1, road.Count - along - 1);
        if (road.Count > 1) track.road = road.Select(tile => tile.tileId).ToList();
        double toGoal = along;
        // Off a road, or none found on it: the nearest place ahead within the margin.
        if (goal == null && Ahead(a.tile, b.tile, tiles, track.margin, hostile, out double aheadTiles) is { } found) (goal, toGoal) = (found, aheadTiles);
        if (goal != null)
        {
            (track.goal, track.goalTile) = (goal.LabelCap, goal.Tile);
            track.coming = goal.Faction is { IsPlayer: true };
            double hours = TrackRule.HoursTo(toGoal, pace);
            track.arrives = b.taken + Mathf.RoundToInt((float)(hours * GenDate.TicksPerHour));
        }
        return track;
    }

    /// <summary>The road from a tile onward, away from where the thing was before (the road tile farthest from it at each turn [simplification: a guess at a
    /// fork]), at most <see cref="TrackRule.RoadTiles"/> tiles; just the tile when either sighting is off a road.</summary>
    static List<PlanetTile> Road(PlanetTile from, PlanetTile before)
    {
        var path = new List<PlanetTile> { from };
        if (Find.WorldGrid[from] is not SurfaceTile { Roads.Count: > 0 } || Find.WorldGrid[before] is not SurfaceTile { Roads.Count: > 0 }) return path;
        Vector3 back = Find.WorldGrid.GetTileCenter(before);
        var visited = new HashSet<PlanetTile> { from, before };
        PlanetTile here = from;
        for (int i = 0; i < TrackRule.RoadTiles; i++)
        {
            if (Find.WorldGrid[here] is not SurfaceTile { Roads: { } roads }) break;
            PlanetTile next = PlanetTile.Invalid;
            float best = -1f;
            foreach (SurfaceTile.RoadLink link in roads)
            {
                if (visited.Contains(link.neighbor)) continue;
                float away = (Find.WorldGrid.GetTileCenter(link.neighbor) - back).sqrMagnitude;
                if (away > best) (best, next) = (away, link.neighbor);
            }
            if (!next.Valid) break;
            visited.Add(next);
            path.Add(next);
            here = next;
        }
        return path;
    }

    /// <summary>The nearest place ahead of the line from one sighting through the next, within the margin and <see cref="TrackRule.RoadTiles"/> tiles: for a
    /// hostile only the colony's homes, for anything else any town. One pass over the world's towns.</summary>
    static Settlement? Ahead(PlanetTile earlier, PlanetTile last, float tilesBetween, double margin, bool hostile, out double tilesAhead)
    {
        tilesAhead = 0;
        Vec3 a = V(Find.WorldGrid.GetTileCenter(earlier)), b = V(Find.WorldGrid.GetTileCenter(last));
        double tileAngle = a.AngleTo(b) / System.Math.Max(1f, tilesBetween);
        Settlement? best = null;
        double nearest = TrackRule.RoadTiles * tileAngle;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (hostile && town.Faction is not { IsPlayer: true } || town.Tile.Layer != last.Layer) continue;
            if (!TrackRule.HeadsFor(a, b, V(Find.WorldGrid.GetTileCenter(town.Tile)), margin, tileAngle, out double ahead) || ahead > nearest) continue;
            (best, nearest) = (town, ahead);
        }
        if (best != null) tilesAhead = WorldPlaces.TilesApart(last, best.Tile);
        return best;
    }

    static Vec3 V(Vector3 v) => new(v.x, v.y, v.z);

    static Vector3 U(Vec3 v) => new((float)v.X, (float)v.Y, (float)v.Z);

    static int WayOf(ReconTrack track) => (int)Find.WorldGrid.GetDirection8WayFromTo(track.earlier, track.last);

    /// <summary>A prediction in words: which way it is heading and how fast, and where it should arrive and when, as things stand now.</summary>
    internal static string Words(ReconTrack track)
    {
        string name = track.faction.Length > 0 ? "PhobosRadioTrack_NameWhose".Translate(track.label.Named("NAME"), track.faction.Named("FACTION")).Resolve() : track.label;
        string way = ("PhobosRadioTrack_Way" + WayOf(track)).Translate().Resolve();
        string pace = track.pace.ToString(track.pace < 10 ? "0.#" : "0");
        string text = "PhobosRadioTrack_Heading".Translate(name.Named("NAME"), way.Named("WAY"), pace.Named("PACE"),
            (track.road.Count > 1 ? "PhobosRadioTrack_OnRoad" : "PhobosRadioTrack_OffRoad").Translate().Named("HOW")).Resolve();
        if (track.arrives >= 0)
        {
            int left = System.Math.Max(0, track.arrives - Find.TickManager.TicksGame);
            int give = Mathf.RoundToInt((float)(track.margin * (track.arrives - track.lastSeen)));
            text += " " + "PhobosRadioTrack_Reaches".Translate(track.goal.Named("GOAL"), left.ToStringTicksToPeriod().Named("WHEN"), give.ToStringTicksToPeriod().Named("GIVE")).Resolve();
        }
        else text += " " + "PhobosRadioTrack_NoGoal".Translate().Resolve();
        return text;
    }

    /// <summary>A prediction in the radio log, and, where it is to be told at once, as a notice: it heads for one of the colony's homes.</summary>
    static void Log(ReconTrack track, List<ReconSighting> of, Thing computer, bool tell)
    {
        string text = Words(track) + " " + "PhobosRadioTrack_From".Translate(of.Count.Named("COUNT"), (of[of.Count - 1].taken - of[0].taken).ToStringTicksToPeriod().Named("SPAN"),
            computer.LabelShort.Named("MACHINE")).Resolve();
        RadioLog.Add(RadioLogKind.World, text);
        string variant = track.road.Count > 1 ? "road" : "line";
        if (Seen.Wants("radio.track-predicted", computer, variant))
            Seen.Note("radio.track-predicted", computer, text, variant, new[]
            {
                new KeyValuePair<string, double>("pace", track.pace), new KeyValuePair<string, double>("margin", track.margin),
                new KeyValuePair<string, double>("sightings", of.Count),
            });
        if (!tell) return;
        string line = "PhobosRadioTrack_ComingLine".Translate(track.label.Named("NAME"), track.goal.Named("GOAL")).Resolve();
        PhobosNotices.Send(TrackDefOf.PhobosRadio_TrackComing, line, place: Find.WorldObjects.SettlementAt(track.goalTile), words: text, home: track.home);
        if (Seen.Wants("radio.track-coming", computer)) Seen.Note("radio.track-coming", computer, line);
    }

    /// <summary>Where a prediction says the thing should be now, as a point on the globe, and the tile under it where that is known (on its road).</summary>
    public static Vector3 Now(ReconTrack track, out PlanetTile tile)
    {
        double gone = TrackRule.Gone(track.pace, System.Math.Min(track.HoursSince, track.HoursToArrive));
        tile = PlanetTile.Invalid;
        if (track.road.Count > 1)
        {
            int at = Mathf.Clamp((int)gone, 0, track.road.Count - 1), next = Mathf.Min(at + 1, track.road.Count - 1);
            var here = new PlanetTile(track.road[at], track.last.Layer);
            tile = here;
            return Vector3.Lerp(Find.WorldGrid.GetTileCenter(here), Find.WorldGrid.GetTileCenter(new PlanetTile(track.road[next], track.last.Layer)), (float)(gone - (int)gone));
        }
        Vector3 a = Find.WorldGrid.GetTileCenter(track.earlier), b = Find.WorldGrid.GetTileCenter(track.last);
        double between = System.Math.Max(1f, WorldPlaces.TilesApart(track.earlier, track.last));
        Vec3 point = TrackRule.Beyond(V(a), V(b), V(a).AngleTo(V(b)) / between * gone);
        return U(point) * b.magnitude;
    }

    /// <summary>
    /// For testing: a sighting now of every thing on the move a picture would show, as if a picture of each had been read; then, with
    /// <paramref name="computer"/>, a prediction for each with an older one, as a work-up would make. Pressed twice some hours apart, it shows a track.
    /// How many were sighted, and how many predicted.
    /// </summary>
    internal static (int Sighted, int Predicted) SightAllNow(Thing? computer)
    {
        int now = Find.TickManager.TicksGame, predicted = 0;
        var picture = new ReconPicture { taken = now };
        foreach (WorldObject thing in Find.WorldObjects.AllWorldObjects)
            if (thing.Faction is not { IsPlayer: true } && ReconPictures.Record(thing) is { thing: > 0 } seen)
            {
                Saw(seen, now);
                picture.seen.Add(seen);
            }
        if (computer != null)
        {
            int before = tracks.Count(one => one.lastSeen == now);
            Predict(picture, computer);
            predicted = tracks.Count(one => one.lastSeen == now) - before;
        }
        return (picture.seen.Count, predicted);
    }

    /// <summary>Old sightings, those of things gone and predictions that are over are forgotten, once a day.</summary>
    internal static void Forget()
    {
        int now = Find.TickManager.TicksGame;
        if (now < nextForget || sightings.Count == 0 && tracks.Count == 0) return;
        nextForget = now + GenDate.TicksPerDay;
        int before = now - Mathf.RoundToInt((float)(TrackRule.ForgetDays * GenDate.TicksPerDay));
        var alive = new HashSet<int>(Find.WorldObjects.AllWorldObjects.Select(one => one.ID));
        foreach (int thing in sightings.Keys.ToList())
        {
            List<ReconSighting> of = sightings[thing];
            of.RemoveAll(one => one.taken < before);
            if (of.Count == 0 || !alive.Contains(thing)) sightings.Remove(thing);
        }
        tracks.RemoveAll(track => TrackRule.Over(track.HoursSince, track.HoursToArrive));
    }
}

/// <summary>
/// The predictions on the world map (Radio 0.448.0; the owner's card "A line plus a map patch"), through the world map kit: a soft patch where each thing
/// should be now, as wide as its margin, widening and fading as the prediction ages; its card says what it is, where it is heading and when. Presentation
/// only. Cost: nothing unless the planet is shown; then one mark a live prediction a frame.
/// </summary>
public class WorldComponent_PhobosReconTracks : WorldComponent
{
    static readonly Color Coming = new(1f, 0.45f, 0.3f), Other = new(0.55f, 0.8f, 1f);

    public WorldComponent_PhobosReconTracks(World world) : base(world) { }

    public override void WorldComponentUpdate()
    {
        if (!WorldRendererUtility.WorldSelected || ReconTracks.Tracks.Count == 0) return;
        foreach (ReconTrack track in ReconTracks.Tracks)
        {
            double since = track.HoursSince, arrive = track.HoursToArrive;
            if (TrackRule.Over(since, arrive) || !track.last.Valid) continue;
            Vector3 at = ReconTracks.Now(track, out PlanetTile tile);
            Color colour = track.coming ? Coming : Other;
            colour.a = (float)TrackRule.Strength(since, arrive) * 0.8f;
            double gone = TrackRule.Gone(track.pace, System.Math.Min(since, arrive));
            KitGlobe.Mark(new KitGlobeMark(track, at, tile)
            {
                Shape = KitMarkShape.Patch,
                Tiles = (float)TrackRule.Width(track.margin, gone),
                Colour = colour,
                Label = "PhobosRadioTrack_MarkLabel".Translate(track.label.Named("NAME")).Resolve(),
                LabelShow = KitLabelShow.OnHover,
                Hover = () => Text(track),
            });
            if (track.drawn) continue;
            track.drawn = true;
            if (Seen.Wants("radio.track-patch", null, track.road.Count > 1 ? "road" : "line"))
                Seen.Note("radio.track-patch", null, track.label, track.road.Count > 1 ? "road" : "line",
                    new[] { new KeyValuePair<string, double>("tiles", TrackRule.Width(track.margin, gone)) });
        }
    }

    static string Text(ReconTrack track)
    {
        string seen = (Find.TickManager.TicksGame - track.lastSeen).ToStringTicksToPeriod();
        string text = "PhobosRadioTrack_MarkSeen".Translate(track.label.Named("NAME"), seen.Named("AGO")).Resolve();
        if (track.arrives >= 0)
            text += "\n" + "PhobosRadioTrack_MarkGoal".Translate(track.goal.Named("GOAL"),
                System.Math.Max(0, track.arrives - Find.TickManager.TicksGame).ToStringTicksToPeriod().Named("WHEN")).Resolve();
        return text;
    }
}

[DefOf]
public static class TrackDefOf
{
    public static PhobosNoticeKindDef PhobosRadio_TrackComing = null!;
    static TrackDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(TrackDefOf));
}
