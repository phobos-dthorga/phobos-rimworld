using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Computing;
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
/// A round piece of country a recon satellite was asked to picture strip by strip (Radio 0.633.0; PR11 in docs/development/world/prospecting.md): what of it is still to be pictured. Saved
/// with the camera. <b>Every key here is in saves: never rename one.</b>
/// </summary>
public sealed class ReconRegion : IExposable
{
    public PlanetTile centre;
    public int radius;
    /// <summary>How many tiles there were to picture when it was asked.</summary>
    public int all;
    /// <summary>The tiles still to picture.</summary>
    public List<int> left = new();

    public void ExposeData()
    {
        Scribe_Values.Look(ref centre, "PhobosReconRegionCentre");
        Scribe_Values.Look(ref radius, "PhobosReconRegionRadius");
        Scribe_Values.Look(ref all, "PhobosReconRegionAll");
        Scribe_Collections.Look(ref left, "PhobosReconRegionLeft", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) left ??= new List<int>();
    }
}

/// <summary>
/// Mapping a region (Radio 0.633.0; PR11): each pass takes one picture of every tile of the region in its strip, by the camera in daylight or by radar at any hour, as a file held in the
/// memory and sent down like any other. Nothing is learnt until somebody, or a computer, reads it at home.
/// <para>Cost: nothing without a region. With one, each look works out one angle for each tile still to picture, 1,261 at the most.</para>
/// </summary>
public partial class WorldObjectComp_ReconCamera
{
    ReconRegion? region;

    public ReconRegion? Region => region;

    /// <summary>The senses that show the ground itself, as a close look's do.</summary>
    static bool ShowsGround(ReconSense sense) => sense is ReconSense.Light or ReconSense.Radar;

    /// <summary>How large a strip of so many tiles is, in megabytes: a wide look's size shared among the tiles a wide look covers.</summary>
    static double StripMegabytes(ReconPayloadProps figures, int tiles) => ReconRule.StripMegabytes(figures.wideMegabytes, figures.wideHalfTiles, tiles);

    /// <summary>Why it cannot map an area, in the player's words; null when it can. With no area, what stands in the way of any.</summary>
    public string? RegionRefusal(SurveyArea? area)
    {
        if (Satellite.Dead) return "PhobosRadioRecon_AskDead".Translate().Resolve();
        if (Satellite.Geostationary) return "PhobosRadioRecon_RegionStands".Translate().Resolve();
        if (!On.Any(static one => ShowsGround(one.sense))) return "PhobosRadioRecon_RegionNoSense".Translate().Resolve();
        if (area == null) return null;
        double reach = On.Where(static one => ShowsGround(one.sense)).Max(HalfAngle) + area.Radius * Find.WorldGrid.AverageTileSize / Find.WorldGrid.Surface.Radius;
        double latitude = Math.Asin(Mathf.Clamp(Find.WorldGrid.GetTileCenter(area.Centre).normalized.y, -1f, 1f));
        if (!ReconRule.PassesOver(SatelliteOrbitRule.InclinationRadians(Satellite.U, Satellite.V), latitude, reach)) return "PhobosRadioRecon_RegionBeyond".Translate().Resolve();
        return area.Tiles.Any(GroundSurveys.ToLearn) ? null : "PhobosRadioRecon_RegionKnown".Translate().Resolve();
    }

    /// <summary>Asks for a region, in place of any before it.</summary>
    public void AskRegion(SurveyArea area)
    {
        if (RegionRefusal(area) is { } why)
        {
            Messages.Message(why, new GlobalTargetInfo(Satellite), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        List<int> left = area.Tiles.Where(GroundSurveys.ToLearn).Select(static tile => tile.tileId).ToList();
        region = new ReconRegion { centre = area.Centre, radius = area.Radius, all = left.Count, left = left };
        Messages.Message("PhobosRadioRecon_RegionAsked".Translate(Satellite.Label.Named("SATELLITE"), left.Count.Named("TILES")).Resolve(), new GlobalTargetInfo(Satellite), MessageTypeDefOf.TaskCompletion, historical: false);
        NoteRegion("asked", left.Count);
    }

    public void ForgetRegion()
    {
        if (region == null) return;
        region = null;
        Messages.Message("PhobosRadioRecon_RegionForgotten".Translate(Satellite.Label.Named("SATELLITE")).Resolve(), new GlobalTargetInfo(Satellite), MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>What it makes of an area, or how far it has come with its own, in the player's words.</summary>
    public string RegionSays(SurveyArea? area)
    {
        if (region != null) return "PhobosRadioRecon_RegionLeft".Translate(region.left.Count.Named("LEFT"), region.all.Named("ALL")).Resolve();
        if (area == null || RegionRefusal(area) != null) return "";
        int tiles = area.Tiles.Count(GroundSurveys.ToLearn);
        ReconPayloadProps by = On.First(static one => ShowsGround(one.sense));
        string says = "PhobosRadioRecon_RegionPlan".Translate(tiles.Named("TILES"), StripMegabytes(by, tiles).ToString("0").Named("SIZE")).Resolve();
        return On.Any(static one => one.sense == ReconSense.Radar) ? says : says + " " + "PhobosRadioRecon_RegionByDay".Translate().Resolve();
    }

    /// <summary>The region's tiles beside this stretch of track, pictured by the first sense that can.</summary>
    void MapRegion(Vector3 a, Vector3 b, Vector3 normal, IReadOnlyList<ReconPayloadProps> senses)
    {
        if (region is not { } asked) return;
        PlanetLayer layer = Find.WorldGrid.Surface;
        List<(PlanetTile Tile, double Off)>? beside = null;
        foreach (int id in asked.left)
        {
            var tile = new PlanetTile(id, layer);
            if (Off(Find.WorldGrid.GetTileCenter(tile).normalized, a, b, normal) is { } off) (beside ??= new List<(PlanetTile, double)>()).Add((tile, off));
        }
        if (beside == null) return;
        var done = new HashSet<int>();
        foreach (ReconPayloadProps one in senses)
        {
            if (!ShowsGround(one.sense)) continue;
            double half = HalfAngle(one);
            var strip = new List<int>();
            foreach ((PlanetTile tile, double off) in beside)
            {
                if (off > half || done.Contains(tile.tileId)) continue;
                // Learnt some other way since it was asked: no picture is spent on it.
                if (!GroundSurveys.ToLearn(tile)) done.Add(tile.tileId);
                else if (one.sense != ReconSense.Light || ReconRule.Lit(GenCelestial.CelestialSunGlow(tile, Find.TickManager.TicksAbs), Props.leastSunGlow)) strip.Add(tile.tileId);
            }
            // No room: those tiles wait for a later pass.
            if (strip.Count > 0 && TakeStrip(strip, one)) done.UnionWith(strip);
        }
        if (done.Count == 0) return;
        asked.left.RemoveAll(done.Contains);
        if (asked.left.Count > 0) return;
        region = null;
        Messages.Message("PhobosRadioRecon_RegionDone".Translate(Satellite.Label.Named("SATELLITE")).Resolve(), new GlobalTargetInfo(Satellite), MessageTypeDefOf.PositiveEvent);
        NoteRegion("all pictured", asked.all);
    }

    /// <summary>How long after its first tile a strip still takes in more: the same pass, not the next one round [A].</summary>
    const int StripTicks = GenDate.TicksPerHour;

    /// <summary>Pictures these tiles as ground, added to the strip of the same pass while none of that has been sent; whether there was room.</summary>
    bool TakeStrip(List<int> tiles, ReconPayloadProps figures)
    {
        int now = Find.TickManager.TicksGame;
        ReconPicture? strip = aboard.FindLast(one => one.Strip && one.sense == figures.sense && one.down <= 0f && now - one.taken <= StripTicks);
        double grows = ReconRule.Bits(StripMegabytes(figures, tiles.Count));
        StoreAdmit admit = StoreRule.Admit(RadioMod.Settings.reconMemoryFull, MemoryFiles(), grows, MemoryBits);
        if (!admit.In) return false;
        IReadOnlyList<int> drop = admit.Drop;
        for (int i = drop.Count - 1; i >= 0; i--) aboard.RemoveAt(drop[i]);
        if (strip == null)
        {
            strip = new ReconPicture
            {
                id = ReconPictures.NextId(), tile = new PlanetTile(tiles[0], Find.WorldGrid.Surface), taken = now, look = ReconLook.Wide, sense = figures.sense, tasked = true, by = Satellite.Label,
                sharpness = (float)ReconRule.Sharpness(figures.sense, ReconLook.Wide, 0, 1, figures.share),
            };
            aboard.Add(strip);
        }
        strip.ground.AddRange(tiles);
        strip.place = "PhobosRadioRecon_StripPlace".Translate(strip.ground.Count.Named("TILES")).Resolve();
        ReconPictures.Flying();
        NoteRegion("strip", tiles.Count);
        return true;
    }

    void NoteRegion(string what, int tiles)
    {
        if (Seen.Wants("radio.recon-region", null, what)) Seen.Note("radio.recon-region", null, Satellite.Label, what, new[] { new KeyValuePair<string, double>("tiles", tiles) });
    }
}
