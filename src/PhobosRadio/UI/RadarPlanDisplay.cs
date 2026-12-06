using System;
using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A radar's plan display (moved out of <see cref="Dialog_RadarScope"/> in slice 11 of the 6 Dec 2026 round, for a vehicle's own scope; the
/// first of GAT11's picture pieces in docs/development/frameworks-to-gather-2026-12-06.md): north up, a sweep turning once every four
/// seconds of real time, four range rings in kilometres, and each contact a diamond in its identity's colour, brightest just after the
/// sweep passes it. A click on a blip is returned to the caller. A sector radar's edges are drawn when given.
/// </summary>
public static class RadarPlanDisplay
{
    private const float SweepDegreesPerSecond = 90f;
    private const int RingSegments = 72;
    private static readonly Color Ring = new(0.35f, 1f, 0.45f, 0.35f);

    /// <summary>The ring steps a scope picks its scale from, in kilometres (a quarter of the scale each).</summary>
    public static readonly float[] RingStepsKm = { 5f, 10f, 25f, 50f, 100f, 200f, 400f, 800f };

    /// <summary>The smallest scale that holds this many kilometres.</summary>
    public static float ScaleKm(float wantKm)
    {
        foreach (float step in RingStepsKm)
            if (step * 4f >= wantKm) return step * 4f;
        return RingStepsKm[RingStepsKm.Length - 1] * 4f;
    }

    /// <summary>
    /// Draws the display and returns the contact clicked, or null. <paramref name="still"/>: a picture of the past, with no sweep.
    /// <paramref name="over"/> draws over the rings, before the sweep and blips. A sector of <paramref name="sectorDegrees"/> below 360,
    /// about <paramref name="headingDegrees"/>, has its edges drawn.
    /// </summary>
    public static RadarContact? Draw(Rect rect, IReadOnlyList<RadarContact> contacts, float maxKm, bool still, Action<Vector2, float>? over = null,
        float headingDegrees = 0f, float sectorDegrees = 360f)
    {
        Vector2 centre = rect.center;
        float radius = rect.width / 2f - 4f;
        Widgets.DrawBoxSolid(rect, Color.black);
        DrawDisc(centre, radius);
        for (int i = 1; i <= 4; i++) DrawCircle(centre, radius * i / 4f, Ring);
        for (int degrees = 0; degrees < 360; degrees += 30)
            Widgets.DrawLine(centre, centre + Direction(degrees) * radius, new Color(Ring.r, Ring.g, Ring.b, 0.15f), 1f);
        if (sectorDegrees < 360f)
        {
            Widgets.DrawLine(centre, centre + Direction(headingDegrees - sectorDegrees / 2f) * radius, Ring, 2f);
            Widgets.DrawLine(centre, centre + Direction(headingDegrees + sectorDegrees / 2f) * radius, Ring, 2f);
        }
        Text.Font = GameFont.Tiny;
        GUI.color = RadarSymbols.Phosphor;
        for (int i = 1; i <= 4; i++)
        {
            float km = maxKm * i / 4f;
            Widgets.Label(new Rect(centre.x + 3f, centre.y - radius * i / 4f, 80f, 18f), RadioUnits.Distance(km * 1000.0));
        }
        Widgets.Label(new Rect(centre.x - 6f, rect.y + 2f, 20f, 18f), "PhobosRadar_North".Translate());
        GUI.color = Color.white;

        float sweep = Time.realtimeSinceStartup * SweepDegreesPerSecond % 360f;
        over?.Invoke(centre, radius);
        for (int trail = 0; !still && trail < 12; trail++)
        {
            float alpha = 0.5f * (1f - trail / 12f);
            Widgets.DrawLine(centre, centre + Direction(sweep - trail * 2.5f) * radius, new Color(0.35f, 1f, 0.45f, alpha), trail == 0 ? 2f : 3f);
        }

        RadarContact? clicked = null;
        foreach (RadarContact contact in contacts)
        {
            float r = Mathf.Min(1f, (float)(contact.RangeMetres / 1000.0 / maxKm)) * radius;
            Vector2 at = centre + Direction(contact.BearingDegrees) * r;
            float since = ((sweep - contact.BearingDegrees) % 360f + 360f) % 360f;
            // Radio 0.173.0: what comes by a slow data link fades as its picture grows old, to a third after an hour.
            float glow = (still ? 1f : 1f - since / 360f * 0.75f) * Mathf.Lerp(1f, 0.33f, contact.AgeTicks / (float)GenDate.TicksPerHour);
            Color colour = RadarSymbols.ColourOf(contact.Identity);
            GUI.color = new Color(colour.r, colour.g, colour.b, glow);
            var blip = new Rect(at.x - 7f, at.y - 7f, 14f, 14f);
            GUI.DrawTexture(blip, RadarSymbols.Blip(contact.Identity));
            Widgets.Label(new Rect(at.x + 8f, at.y - 8f, 140f, 18f), contact.Title.Truncate(140f));
            // Radio 0.234.0 (RMV12): a click on a blip goes to it.
            Rect hit = blip.ExpandedBy(4f);
            if (Mouse.IsOver(hit)) TooltipHandler.TipRegion(hit, "PhobosRadarMark_ScopeClickTip".Translate());
            if (Widgets.ButtonInvisible(hit)) clicked = contact;
        }
        GUI.color = Color.white;
        Text.Font = GameFont.Small;
        return clicked;
    }

    /// <summary>A screen direction for a bearing: north up, clockwise.</summary>
    public static Vector2 Direction(float bearing)
    {
        float radians = bearing * Mathf.Deg2Rad;
        return new Vector2(Mathf.Sin(radians), -Mathf.Cos(radians));
    }

    public static void DrawDisc(Vector2 centre, float radius) =>
        GUI.DrawTexture(new Rect(centre.x - radius, centre.y - radius, radius * 2f, radius * 2f), RadarSymbols.ScopeDisc);

    public static void DrawCircle(Vector2 centre, float radius, Color colour, float width = 1f)
    {
        Vector2 previous = centre + new Vector2(0f, -radius);
        for (int i = 1; i <= RingSegments; i++)
        {
            Vector2 next = centre + Direction(i * 360f / RingSegments) * radius;
            Widgets.DrawLine(previous, next, colour, width);
            previous = next;
        }
    }
}
