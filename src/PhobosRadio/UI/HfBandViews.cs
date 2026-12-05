using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The world map's HF band rose (Radio 0.62.0): around the colony, a petal along each of 16 bearings as far as each HF band is open on most
/// days at this hour, 40 m and 20 m in their own colours (shown to every player since Radio 0.64.0). Presentation only; the figures are
/// <see cref="HfForecast"/>'s.
/// <para>Cost: while dev mode is on and the colony is selected on the world map, 32 short arcs a frame; the forecast once a game hour.</para>
/// </summary>
public static class HfRose
{
    static readonly Dictionary<int, Material> colours = new();

    /// <summary>How see-through the world map's lines are.</summary>
    const float LineAlpha = 0.85f;

    static readonly Color[] Palette =
    {
        new(0.90f, 0.27f, 0.38f), new(1f, 0.45f, 0.24f), new(1f, 0.68f, 0.22f), new(0.93f, 0.88f, 0.34f), new(0.55f, 0.92f, 0.38f),
        new(0.28f, 0.84f, 0.62f), new(0.35f, 0.85f, 1f), new(0.45f, 0.60f, 1f), new(0.78f, 0.55f, 1f),
    };

    /// <summary>Each band's colour, by its place in the band list (agent's choice: warm for the lower bands, cool for the higher), on the world map
    /// and since Radio 0.147.0 on the HF bands tab. Nine, one a band from 160 m to 10 m: there had been five, so the four highest bands shared one
    /// violet.</summary>
    public static Color ColorOf(int index) => Palette[Mathf.Clamp(index, 0, Palette.Length - 1)];

    public static Material ColourFor(int index) => ColourOf(index);

    static Material ColourOf(int index)
    {
        if (colours.TryGetValue(index, out Material? held) && held != null) return held;
        Color c = ColorOf(index);
        c.a = LineAlpha;
        return colours[index] = MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.WorldOverlayTransparent, c, 3590);
    }

    public static void Draw(Map map)
    {
        IReadOnlyList<HfForecast.Rose> roses = HfForecast.Roses(map);
        if (roses.Count == 0) return;
        Vector3 home = Find.WorldGrid.GetTileCenter(map.Tile);
        for (int band = 0; band < roses.Count; band++)
        {
            // Each band a little to one side, so both show along a bearing.
            float offset = (band - (roses.Count - 1) / 2f) * 4f;
            IReadOnlyList<int> farthest = roses[band].FarthestKm;
            for (int b = 0; b < farthest.Count; b++)
            {
                if (farthest[b] <= 0) continue;
                float bearing = b * 360f / farthest.Count + offset;
                KitGlobe.Arc(home, HfForecast.WorldPointAlong(map.Tile, bearing, farthest[b]), ColourOf(band), 0.6f);
            }
        }
        if (Phobos.Radio.Seen.Wants("radio.hf-band-rose", null)) Phobos.Radio.Seen.Note("radio.hf-band-rose", null, roses.Count + " bands");
    }
}

/// <summary>
/// HF's world-map pictures (Radio 0.71.0; docs/development/radio-hf.md, the owner's card 14: a later slice, off until picked): the grey
/// line, the day and night edge where HF often opens at dawn and dusk; and the skip-zone rings, for each HF band the distance at which the
/// sky first brings it back down this hour. Each its own setting, off by default. Presentation only.
/// <para>Cost: only while its setting is on and the colony is selected on the world map: the grey line 72 short arcs a frame, the rings
/// 48 a band; the rings' distances are the forecast's, worked out once a game hour.</para>
/// </summary>
public static class HfPictures
{
    const int GreyLinePieces = 72;
    const int RingPieces = 48;
    static Material? greyLine;

    public static void Draw(Map map)
    {
        if (RadioMod.Settings.hfGreyLine) GreyLine();
        if (RadioMod.Settings.hfSkipRings) SkipRings(map);
        if (RadioMod.Settings.hfFlareWash && RadioFlare.On()) FlareWash();
        if (RadioMod.Settings.hfBeaconMarks) BeaconMarks(map);
    }

    const int BeaconPieces = 12;

    /// <summary>The beacons the colony's monitors hear this hour (Radio 0.112.0): a ring round each, in the colour of the band it is heard
    /// best on, wider the weaker the step still heard (150 km at 100 W, 600 km at 0.1 W). Cost: 12 short arcs a beacon, the chain's 18 at
    /// most; what is heard is worked out once a game hour.</summary>
    static void BeaconMarks(Map map)
    {
        IReadOnlyList<BandDef> bands = HfForecast.BandsOf(map);
        int count = 0;
        foreach (BeaconHeard heard in RadioBeacons.HeardOn(map))
        {
            int step = System.Array.IndexOf(Physics.BeaconRule.StepsWatts, heard.WeakestWatts);
            double km = 150 * (1 + System.Math.Max(0, step));
            Material colour = HfRose.ColourFor(System.Math.Max(0, IndexOf(bands, heard.Band)));
            Vector3 previous = HfForecast.WorldPointAlong(heard.Settlement.Tile, 0f, km);
            for (int i = 1; i <= BeaconPieces; i++)
            {
                Vector3 point = HfForecast.WorldPointAlong(heard.Settlement.Tile, i * 360f / BeaconPieces, km);
                KitGlobe.Arc(previous, point, colour, 0.9f);
                previous = point;
            }
            count++;
        }
        if (count > 0 && Phobos.Radio.Seen.Wants("radio.beacon-marks", null)) Phobos.Radio.Seen.Note("radio.beacon-marks", null, count + " beacons marked");
    }

    static int IndexOf(IReadOnlyList<BandDef> bands, BandDef band)
    {
        for (int i = 0; i < bands.Count; i++) if (bands[i] == band) return i;
        return -1;
    }

    static Material? wash;

    /// <summary>The flare's wash (Radio 0.72.0, RV13): rings round the point under the sun out to the day and night edge, marking the sunlit half
    /// where HF's sky is blacked out, while a flare is on.</summary>
    static void FlareWash()
    {
        wash ??= MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.WorldOverlayTransparent, new Color(1f, 0.55f, 0.1f, 0.45f), 3590);
        Vector3 sun = GenCelestial.CurSunPositionInWorldSpace().normalized;
        Vector3 u = Vector3.Cross(sun, Mathf.Abs(sun.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        Vector3 v = Vector3.Cross(sun, u).normalized;
        float radius = Find.WorldGrid.GetTileCenter(Find.AnyPlayerHomeMap?.Tile ?? new RimWorld.Planet.PlanetTile(0, Find.WorldGrid.Surface)).magnitude;
        for (int ring = 1; ring <= 6; ring++)
        {
            float r = ring * 15f * Mathf.Deg2Rad;
            Vector3 previous = (sun * Mathf.Cos(r) + u * Mathf.Sin(r)) * radius;
            for (int i = 1; i <= RingPieces; i++)
            {
                float a = i * 2f * Mathf.PI / RingPieces;
                Vector3 point = (sun * Mathf.Cos(r) + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * Mathf.Sin(r)) * radius;
                KitGlobe.Arc(previous, point, wash, ring == 6 ? 1.4f : 0.7f);
                previous = point;
            }
        }
        if (Phobos.Radio.Seen.Wants("radio.hf-flare-wash", null)) Phobos.Radio.Seen.Note("radio.hf-flare-wash");
    }

    static void GreyLine()
    {
        greyLine ??= MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.WorldOverlayTransparent, new Color(0.55f, 0.55f, 0.65f, 0.7f), 3590);
        Vector3 sun = GenCelestial.CurSunPositionInWorldSpace().normalized;
        Vector3 u = Vector3.Cross(sun, Mathf.Abs(sun.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        Vector3 v = Vector3.Cross(sun, u).normalized;
        float radius = Find.WorldGrid.GetTileCenter(Find.AnyPlayerHomeMap?.Tile ?? new RimWorld.Planet.PlanetTile(0, Find.WorldGrid.Surface)).magnitude;
        Vector3 previous = u * radius;
        for (int i = 1; i <= GreyLinePieces; i++)
        {
            float a = i * 2f * Mathf.PI / GreyLinePieces;
            Vector3 point = (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * radius;
            KitGlobe.Arc(previous, point, greyLine, 1.2f);
            previous = point;
        }
        if (Phobos.Radio.Seen.Wants("radio.hf-grey-line", null)) Phobos.Radio.Seen.Note("radio.hf-grey-line");
    }

    static void SkipRings(Map map)
    {
        IReadOnlyList<HfForecast.Outlook> outlooks = HfForecast.Outlooks(map);
        for (int band = 0; band < outlooks.Count; band++)
        {
            int skip = 0;
            foreach (HfForecast.Reach reach in outlooks[band].ByDistance)
                if (reach.Open) { skip = reach.Km; break; }
            if (skip <= 0) continue;
            Vector3 previous = HfForecast.WorldPointAlong(map.Tile, 0f, skip);
            for (int i = 1; i <= RingPieces; i++)
            {
                Vector3 point = HfForecast.WorldPointAlong(map.Tile, i * 360f / RingPieces, skip);
                KitGlobe.Arc(previous, point, HfRose.ColourFor(band), 0.8f);
                previous = point;
            }
        }
        if (outlooks.Count > 0 && Phobos.Radio.Seen.Wants("radio.hf-skip-rings", null)) Phobos.Radio.Seen.Note("radio.hf-skip-rings", null, outlooks.Count + " bands");
    }
}
