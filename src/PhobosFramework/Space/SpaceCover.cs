using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Space;

/// <summary>
/// One place's cover over the next day (SPL7 in docs/development/satellite-planner.md; the satellite kit's since Framework 0.606.0, SK10): a bar of
/// spans for each thing in orbit while it is up there, the sum of them, its share of the day covered and its longest gap; and with a trial, the
/// trial's bar and the sum with it. Spans are shares of the day from now, from 0 to 1, as the UI kit's <see cref="KitTimeStrip"/> draws them.
/// </summary>
public sealed class SpaceCoverPlace
{
    public string Label = "";
    public PlanetTile Tile = PlanetTile.Invalid;
    public readonly List<KitSpan> All = new();
    public readonly List<(WorldObject_PhobosSpaceThing Thing, List<KitSpan> Spans)> Bars = new();
    public float Covered, Gap;
    /// <summary>The trial's bar, and the sum with it; null with none.</summary>
    public List<KitSpan>? Trial;
    public float CoveredWithTrial, GapWithTrial;
}

/// <summary>
/// Cover over a day (SPL7; the satellite kit's since Framework 0.606.0, SK10 in docs/development/satellite-kit.md): when each thing in orbit is up
/// over a place in the next day, from its kept passes, and how much of the day a need is served there.
/// <para>Cost: asked only, by a planner that is open: each thing's kept day of passes over each place (a few passes each).</para>
/// </summary>
public static class SpaceCover
{
    /// <summary>A track's passes over the day from <paramref name="start"/> (its clock now), as spans of a colour; none before <paramref name="earliest"/>
    /// on the same clock (a trial not launched yet). One that never sets fills the day from then.</summary>
    public static List<KitSpan> SpansOver(SkyTrack track, double start, double earliest, Color colour)
    {
        var spans = new List<KitSpan>();
        double day = GenDate.TicksPerDay, end = start + day, from = System.Math.Max(start, earliest);
        if (from >= end) return spans;
        if (track.Always)
        {
            spans.Add(new KitSpan((float)((from - start) / day), 1f, colour));
            return spans;
        }
        double at = from;
        for (int guard = 0; guard < 256; guard++)
        {
            SkyPass pass = track.PassOf(at);
            if (pass.Rises >= end || pass.Sets <= at) break;
            spans.Add(new KitSpan((float)((System.Math.Max(pass.Rises, from) - start) / day), (float)((System.Math.Min(pass.Sets, end) - start) / day), colour));
            at = pass.Sets + 1.0;
        }
        return spans;
    }

    /// <summary>
    /// Over the next day from now: each living thing in orbit's passes over the tile, from its kept day of passes, in its planner colour; with a
    /// trial, its bar too (pale) and the sum with it.
    /// </summary>
    public static SpaceCoverPlace Over(string label, PlanetTile tile, SpaceTrial? trial)
    {
        var cover = new SpaceCoverPlace { Label = label, Tile = tile };
        foreach (WorldObject_PhobosSpaceThing thing in SpaceGlobe.InOrbit())
        {
            // Framework 0.630.0: the colony's cover is its own satellites'; another faction's covers nothing of it.
            if (thing.Dead || !thing.Ours || thing.TrackOver(tile) is not { } track) continue;
            List<KitSpan> spans = SpansOver(track, thing.Clock, double.NegativeInfinity, SpaceGlobe.ColourOf(thing));
            if (spans.Count == 0) continue;
            cover.Bars.Add((thing, spans));
            cover.All.AddRange(spans.Select(static s => new KitSpan(s.From, s.To, KitColours.Good)));
        }
        cover.Covered = KitTimeStrip.Covered(cover.All);
        cover.Gap = KitTimeStrip.LongestGap(cover.All);
        if (trial?.Track(tile) is { } ghost)
        {
            cover.Trial = SpansOver(ghost, trial.Clock(Find.TickManager.TicksAbs), 0.0, SpaceGlobe.TrialColour);
            var with = new List<KitSpan>(cover.All);
            with.AddRange(cover.Trial);
            cover.CoveredWithTrial = KitTimeStrip.Covered(with);
            cover.GapWithTrial = KitTimeStrip.LongestGap(with);
        }
        return cover;
    }

    /// <summary>How much of the next day a need is served over a tile (its share, from 0 to 1) and its longest gap, by everything serving it.</summary>
    public static (float Covered, float Gap) NeedOver(PlanetTile tile, SpaceNeed need)
    {
        var spans = new List<KitSpan>();
        foreach (WorldObject_PhobosSpaceThing thing in SpaceNeeds.Serving(need))
            if (thing.TrackOver(tile) is { } track) spans.AddRange(SpansOver(track, thing.Clock, double.NegativeInfinity, Color.white));
        return (KitTimeStrip.Covered(spans), KitTimeStrip.LongestGap(spans));
    }
}
