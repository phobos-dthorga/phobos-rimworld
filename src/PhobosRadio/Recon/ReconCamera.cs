using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Kit;
using Phobos.Framework.Space;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Recon;

/// <summary>
/// A recon satellite's camera, as a part of its kind (Radio 0.398.0; docs/development/recon-satellites.md, RS1, RS5 and RS6): every figure is in
/// its world object's Def, each authored, for the owner to revise.
/// </summary>
public class WorldObjectCompProperties_ReconCamera : WorldObjectCompProperties
{
    /// <summary>How many tiles either side of its track a wide look takes in.</summary>
    public float wideHalfTiles = 2f;
    /// <summary>The least sun it takes a picture in, as the game's sun glow (0 night, 1 full day).</summary>
    public float leastSunGlow = 0.3f;
    /// <summary>A picture's size, in megabytes (RS5): a wide look, a close look, and the quick look sent first of either.</summary>
    public float wideMegabytes = 20f, closeMegabytes = 200f, quickMegabytes = 0.5f;
    /// <summary>How long a place pictured is let be before a wide look is taken of it again, in hours, so one town does not fill the memory lap after lap.</summary>
    public float wideAgainHours = 12f;

    public WorldObjectCompProperties_ReconCamera() => compClass = typeof(WorldObjectComp_ReconCamera);

    public override IEnumerable<string> ConfigErrors(WorldObjectDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (wideHalfTiles <= 0f || wideMegabytes <= 0f || closeMegabytes <= 0f || quickMegabytes <= 0f)
            yield return "a recon camera needs wideHalfTiles, wideMegabytes, closeMegabytes and quickMegabytes above 0";
        if (quickMegabytes >= wideMegabytes) yield return "a recon camera's quick look must be smaller than its wide look";
        if (!typeof(WorldObject_PhobosSatellite).IsAssignableFrom(parentDef.worldObjectClass)) yield return "a recon camera rides only on a satellite of the radio's";
    }
}

/// <summary>
/// A recon satellite's camera (Radio 0.398.0; RS1, RS5, RS6). Each look of the satellite kit's base it takes a wide look of each place along the
/// stretch of track it flew since the last, where the world holds something worth seeing and the sun is up, and a close look of any place the
/// player asked for there. A picture is a file held in the satellite's memory until it comes down (<see cref="ReconPictures"/>); when the memory is
/// full, the oldest pictures nobody asked for go first.
/// <para>Cost: nothing a tick. Each look, while it works: one walk over the world's objects with a few multiplications each, and a picture made
/// for each place it crosses. Nothing while it is silent or in the dark.</para>
/// </summary>
public class WorldObjectComp_ReconCamera : WorldObjectComp_PhobosSpacePart
{
    List<ReconPicture> aboard = new();
    List<ReconTask> tasks = new();
    /// <summary>How it sweeps for wide looks, chosen by the player for this satellite.</summary>
    ReconSweep sweep = ReconSweep.Standard;
    /// <summary>Where it was at the last look; never saved, so its first look after a load only notes where it is.</summary>
    Vector3? last;

    public WorldObjectCompProperties_ReconCamera Props => (WorldObjectCompProperties_ReconCamera)props;
    public WorldObject_PhobosSatellite Satellite => (WorldObject_PhobosSatellite)parent;
    public IReadOnlyList<ReconPicture> Aboard => aboard;
    public IReadOnlyList<ReconTask> Tasks => tasks;
    public ReconSweep Sweep => sweep;

    public double QuickBits => ReconRule.Bits(Props.quickMegabytes);
    public double Bits(ReconPicture picture) => ReconRule.Bits(picture.look == ReconLook.Close ? Props.closeMegabytes : Props.wideMegabytes);
    public double MemoryBits => Satellite.Payload.MemoryBits;
    public double UsedBits => aboard.Sum(picture => Bits(picture) - picture.down);

    /// <summary>The half width of its strip, as an angle at the planet's centre.</summary>
    double HalfAngle => Props.wideHalfTiles * ReconRule.SweepWidth(sweep) * Find.WorldGrid.AverageTileSize / Find.WorldGrid.Surface.Radius;

    public override void Look()
    {
        Vector3 now = Satellite.Direction;
        Vector3? from = last;
        last = now;
        if (from == null || Satellite.Silent || Satellite.Geostationary) return;
        Cross(from.Value, now);
    }

    /// <summary>The stretch of track from <paramref name="a"/> to <paramref name="b"/>: a picture of each place on it worth one.</summary>
    void Cross(Vector3 a, Vector3 b)
    {
        Vector3 normal = Vector3.Cross(a, b);
        if (normal.sqrMagnitude < 1e-12f) return;
        normal.Normalize();
        double half = HalfAngle;
        int now = Find.TickManager.TicksGame;
        var places = new Dictionary<PlanetTile, (double Off, List<WorldObject> Things)>();
        foreach (WorldObject thing in Find.WorldObjects.AllWorldObjects)
        {
            if (ReconPictures.KindOf(thing) == null || !thing.Tile.Valid || !WorldPlaces.OnSurface(thing.Tile)) continue;
            if (Off(Find.WorldGrid.GetTileCenter(thing.Tile).normalized, a, b, normal) is not { } off || off > half) continue;
            if (!places.TryGetValue(thing.Tile, out var at)) places[thing.Tile] = at = (off, new List<WorldObject>());
            at.Things.Add(thing);
        }
        // RS1: a close look of each place asked for on this stretch, things there or not.
        for (int i = tasks.Count - 1; i >= 0; i--)
        {
            PlanetTile tile = tasks[i].tile;
            if (Off(Find.WorldGrid.GetTileCenter(tile).normalized, a, b, normal) is not { } off || off > half) continue;
            if (Take(tile, ReconLook.Close, off / half, places.TryGetValue(tile, out var there) ? there.Things : null, tasked: true)) tasks.RemoveAt(i);
            places.Remove(tile);
        }
        foreach ((PlanetTile tile, (double off, List<WorldObject> things)) in places)
            if (!ReconPictures.PicturedSince(tile, now - Mathf.RoundToInt((float)(Props.wideAgainHours * ReconRule.SweepWait(sweep)) * GenDate.TicksPerHour)))
                Take(tile, ReconLook.Wide, off / half, things, tasked: false);
    }

    /// <summary>How far a point lies off the stretch of track, as an angle; null when it is not beside this stretch (the next or last covers it).</summary>
    static double? Off(Vector3 p, Vector3 a, Vector3 b, Vector3 normal)
    {
        float up = Vector3.Dot(p, normal);
        Vector3 onPlane = p - up * normal;
        if (Vector3.Dot(Vector3.Cross(a, onPlane), normal) < 0f || Vector3.Dot(Vector3.Cross(onPlane, b), normal) <= 0f) return null;
        return System.Math.Asin(Mathf.Clamp(Mathf.Abs(up), 0f, 1f));
    }

    /// <summary>Takes a picture of a place, if the sun is up and there is room; whether it did.</summary>
    bool Take(PlanetTile tile, ReconLook look, double offTrack, List<WorldObject>? things, bool tasked)
    {
        float glow = GenCelestial.CelestialSunGlow(tile, Find.TickManager.TicksAbs);
        if (!ReconRule.Lit(glow, Props.leastSunGlow)) return false;
        var picture = new ReconPicture
        {
            id = ReconPictures.NextId(), tile = tile, taken = Find.TickManager.TicksGame, look = look, tasked = tasked, by = Satellite.Label,
            sharpness = (float)ReconRule.Sharpness(look, offTrack, ReconRule.Light(glow, Props.leastSunGlow)),
        };
        if (things != null)
            foreach (WorldObject thing in things)
                if (ReconPictures.Record(thing) is { } seen) picture.seen.Add(seen);
        picture.place = ReconPictures.PlaceText(tile, picture.seen);
        // RS6: room for it, the oldest pictures nobody asked for going first; none, and it is not taken.
        if (ReconRule.MakeRoom(aboard.Select(one => (Bits(one) - one.down, one.tasked, one.quickDown > 0f || one.down > 0f)).ToList(), Bits(picture), MemoryBits) is not { } drop)
        {
            if (tasked) ReconPictures.NoRoom(this, picture);
            return false;
        }
        for (int i = drop.Count - 1; i >= 0; i--) aboard.RemoveAt(drop[i]);
        if (drop.Count > 0 && Seen.Wants("radio.recon-lost", null)) Seen.Note("radio.recon-lost", null, Satellite.Label, null, new[] { new KeyValuePair<string, double>("lost", drop.Count) });
        aboard.Add(picture);
        ReconPictures.Taken(this, picture);
        return true;
    }

    /// <summary>Asks for a close look of a place on the next daylight pass over it (RS1).</summary>
    public void Ask(PlanetTile tile)
    {
        if (tasks.Any(task => task.tile == tile)) return;
        tasks.Add(new ReconTask { tile = tile, asked = Find.TickManager.TicksGame });
        if (Seen.Wants("radio.recon-task", null)) Seen.Note("radio.recon-task", null, Satellite.Label + ", " + ReconPictures.PlaceText(tile, null));
    }

    public void ForgetTasks() => tasks.Clear();

    /// <summary>A picture is down whole: it leaves the memory.</summary>
    internal void Sent(ReconPicture picture) => aboard.Remove(picture);

    /// <summary>Whether the memory is so full that the next picture nobody asked for pushes an older one out unseen (RS6's warning).</summary>
    public bool NearlyFull => ReconRule.NearlyFull(UsedBits, MemoryBits, ReconRule.Bits(Props.wideMegabytes), aboard.Any(one => !one.tasked && one.down <= 0f && one.quickDown <= 0f));

    public override string CompInspectStringExtra()
    {
        var text = new StringBuilder();
        double share = MemoryBits > 0 ? UsedBits / MemoryBits : 0;
        text.Append("PhobosRadioRecon_Memory".Translate(((float)share).ToStringPercent().Named("FULL"), aboard.Count.Named("COUNT"),
            aboard.Count(one => one.look == ReconLook.Close).Named("CLOSE")).Resolve());
        if (NearlyFull) text.Append(" " + "PhobosRadioRecon_MemoryWarn".Translate().Resolve());
        text.Append("\n" + "PhobosRadioRecon_Sweep".Translate(SweepLabel(sweep).Named("SWEEP")).Resolve());
        if (tasks.Count > 0) text.Append("\n" + "PhobosRadioRecon_Asked".Translate(tasks.Count.Named("COUNT")).Resolve());
        if (aboard.Count > 0 && !Satellite.Silent && SatelliteSky.DownText(Satellite) is { Length: > 0 } down) text.Append("\n" + down);
        return text.ToString();
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        yield return new Command_Action
        {
            defaultLabel = "PhobosRadioRecon_Ask".Translate(),
            defaultDesc = "PhobosRadioRecon_AskDesc".Translate(Props.closeMegabytes.ToString("0").Named("SIZE")),
            icon = ReconPictures.AskIcon,
            action = () => Find.WorldTargeter.BeginTargeting(target =>
            {
                if (!target.Tile.Valid || !WorldPlaces.OnSurface(target.Tile)) return false;
                Ask(target.Tile);
                return true;
            }, canTargetTiles: true, ReconPictures.AskIcon, closeWorldTabWhenFinished: false),
        };
        yield return new Command_Action
        {
            defaultLabel = "PhobosRadioRecon_Sweep".Translate(SweepLabel(sweep).Named("SWEEP")),
            defaultDesc = "PhobosRadioRecon_SweepDesc".Translate(),
            icon = ReconPictures.AskIcon,
            action = () => Find.WindowStack.Add(new FloatMenu(new[] { ReconSweep.Narrow, ReconSweep.Standard, ReconSweep.Broad }
                .Select(one => new FloatMenuOption(SweepText(one), () => sweep = one)).ToList())),
        };
        if (tasks.Count > 0)
            yield return new Command_Action
            {
                defaultLabel = "PhobosRadioRecon_Forget".Translate(),
                defaultDesc = "PhobosRadioRecon_ForgetDesc".Translate(),
                icon = TexCommand.ClearPrioritizedWork,
                action = ForgetTasks,
            };
    }

    static string SweepLabel(ReconSweep one) => ("PhobosRadioRecon_Sweep" + one).Translate();

    /// <summary>A sweep as the menu offers it: its name, its strip in tiles and how long a place waits.</summary>
    string SweepText(ReconSweep one) => "PhobosRadioRecon_SweepOption".Translate(SweepLabel(one).Named("SWEEP"),
        (Props.wideHalfTiles * ReconRule.SweepWidth(one)).ToString("0.#").Named("TILES"),
        (Props.wideAgainHours * ReconRule.SweepWait(one)).ToString("0").Named("HOURS")).Resolve();

    /// <summary>The places asked for, ringed while it is selected.</summary>
    public override void PostDrawExtraSelectionOverlays()
    {
        foreach (ReconTask task in tasks) KitGlobe.TileRing(task.tile, 1);
    }

    public override void PostExposeData()
    {
        Scribe_Collections.Look(ref aboard, "PhobosReconAboard", LookMode.Deep);
        Scribe_Collections.Look(ref tasks, "PhobosReconTasks", LookMode.Deep);
        Scribe_Values.Look(ref sweep, "PhobosReconSweep", ReconSweep.Standard);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        aboard ??= new List<ReconPicture>();
        tasks ??= new List<ReconTask>();
        aboard.RemoveAll(one => one == null);
        tasks.RemoveAll(one => one == null);
    }
}
