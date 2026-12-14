using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The side view of a hop to, from or between things in space (Radio 0.151.1; the owner, 3 Dec 2026: a satellite was drawn "at a flat trajectory
/// when it should be anything but"): the planet's curve, the place on the ground, the satellite at its height and the line between them, true to
/// scale both ways, so the line climbs as steeply as the satellite really stands in that sky. Presentation only, from the hop's
/// <see cref="SkySideView"/>.
/// <para>Cost: nothing while the window is shut. Open, for each such hop, up to about two hundred small boxes and a few dozen lines a frame.</para>
/// </summary>
public static class SkySideProfile
{
    public const float Height = 190f;
    const float SideMargin = 44f, TopMargin = 24f, BottomMargin = 40f, LabelStrip = 24f, StripPadding = 8f, IconSize = 26f;
    /// <summary>A planet smaller than this on screen, in pixels of radius, is drawn a pixel at a time, so its edge is round.</summary>
    const double SmallPlanet = 150.0;

    static readonly Color Background = new(0.05f, 0.06f, 0.08f), Strip = new(0.04f, 0.05f, 0.06f);
    static readonly Color Planet = new(0.16f, 0.19f, 0.14f), Surface = new(0.36f, 0.43f, 0.31f);
    static readonly Color Guide = new(0.44f, 0.50f, 0.58f, 0.55f), Muted = new(0.58f, 0.63f, 0.70f);

    public static void Draw(Rect rect, WorldLinkPath path, SkySideView sky)
    {
        Widgets.DrawBoxSolid(rect, Background);
        // Radio 0.476.1: the strip takes a second line when the two ends and the middle would run into each other.
        (string from, string middle, string to) = LabelTexts(path, sky);
        float strip = Mathf.Max(LabelStrip, KitText.SpreadHeight(rect.width - 2f * StripPadding, from, middle, to) + 6f);
        var picture = new Rect(0f, 0f, rect.width, rect.height - strip);
        Widgets.BeginGroup(new Rect(rect.x, rect.y, picture.width, picture.height));
        try { Picture(picture, path, sky); }
        finally { Widgets.EndGroup(); }
        Labels(new Rect(rect.x, rect.yMax - strip, rect.width, strip), from, middle, to);
        GUI.color = Color.white;

        string variant = sky.BothUp ? "satellites" : "ground";
        if (Seen.Wants("radio.sky-side-view", null, variant))
            Seen.Note("radio.sky-side-view", null, path.A.Label + " to " + path.B.Label, variant, new[]
            {
                new KeyValuePair<string, double>("degrees", sky.BothUp ? 0.0 : WorldLinkText.Degrees(sky)),
                new KeyValuePair<string, double>("km", sky.StraightMetres / 1000.0),
            });
    }

    static void Picture(Rect rect, WorldLinkPath path, SkySideView sky)
    {
        SideFrame fit = sky.Fit(rect.width - 2f * SideMargin, rect.height - TopMargin - BottomMargin);
        var frame = fit with { OriginX = fit.OriginX + SideMargin, OriginY = fit.OriginY + TopMargin };
        Vector2 At(SidePoint point) => new((float)frame.X(point.X), (float)frame.Y(point.Y));

        // The planet, in columns down from its curve, to its far side where that shows.
        double radius = sky.PlanetRadiusMetres * frame.Scale;
        float column = radius < SmallPlanet ? 1f : 4f;
        float first = Mathf.Max(0f, (float)(frame.OriginX - radius)), end = Mathf.Min(rect.width, (float)(frame.OriginX + radius));
        for (float x = first; x < end; x += column)
        {
            if (sky.GroundAt(frame.Across(x + column / 2f)) is not { } ground) continue;
            float top = (float)frame.Y(ground);
            if (top >= rect.height) continue;
            float bottom = Mathf.Min(rect.height, (float)frame.Y(-2.0 * sky.PlanetRadiusMetres - ground));
            Widgets.DrawBoxSolid(new Rect(x, top, column, bottom - top), Planet);
            Widgets.DrawBoxSolid(new Rect(x, top, column, 2f), Surface);
        }

        Vector2 a = At(sky.A), b = At(sky.B);
        // Level at the place on the ground, out towards the satellite, and the angle the line stands above it.
        if (!sky.BothUp)
        {
            Vector2 foot = sky.AUp ? b : a, satellite = sky.AUp ? a : b;
            float side = satellite.x < foot.x ? -1f : 1f;
            Dashed(foot, foot + new Vector2(side * 96f, 0f), Guide);
            float reach = Mathf.Min(44f, (satellite - foot).magnitude * 0.6f), elevation = (float)sky.ElevationRadians;
            Vector2 last = foot + new Vector2(side * reach, 0f);
            const int Steps = 10;
            for (int i = 1; i <= Steps; i++)
            {
                float angle = elevation * i / Steps;
                Vector2 next = foot + new Vector2(side * Mathf.Cos(angle), -Mathf.Sin(angle)) * reach;
                Widgets.DrawLine(last, next, Muted, 1f);
                last = next;
            }
        }
        // Straight down from each satellite to the ground, and how high it is.
        if (sky.AUp) Drop(a, At(sky.BeneathA), sky.HeightAMetres, left: true, rect);
        if (sky.BUp) Drop(b, At(sky.BeneathB), sky.HeightBMetres, left: false, rect);

        Widgets.DrawLine(a, b, RadioPathView.OutcomeColor(path.Outcome), 2f);
        End(a, sky.AUp);
        End(b, sky.BUp);
    }

    static void Drop(Vector2 satellite, Vector2 ground, double heightMetres, bool left, Rect rect)
    {
        Dashed(satellite, ground, Guide);
        const float Width = 84f;
        // Beside the satellite, on the side away from the other end.
        float x = left ? satellite.x - IconSize / 2f - 4f - Width : satellite.x + IconSize / 2f + 4f;
        // With no room there, on its other side, above the line.
        if (x < 0f) x = satellite.x + IconSize / 2f + 4f;
        else if (x + Width > rect.width) x = satellite.x - IconSize / 2f - 4f - Width;
        bool before = x < satellite.x;
        using (new TextBlock(GameFont.Tiny, before ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, Muted))
            Widgets.Label(new Rect(x, Mathf.Max(0f, satellite.y - 22f), Width, 18f), WorldLinkText.HighUp(heightMetres));
    }

    static void End(Vector2 at, bool up)
    {
        if (up)
        {
            GUI.DrawTexture(new Rect(at.x - IconSize / 2f, at.y - IconSize / 2f, IconSize, IconSize), SatelliteTextures.Satellite, ScaleMode.ScaleToFit);
            return;
        }
        // The place on the ground: a marker on the surface itself, as no aerial would show at this scale.
        Widgets.DrawBoxSolid(new Rect(at.x - 4f, at.y - 4f, 8f, 8f), Color.white);
    }

    static (string From, string Middle, string To) LabelTexts(WorldLinkPath path, SkySideView sky)
    {
        string middle = sky.BothUp ? WorldLinkText.Apart(path)
            : "PhobosRadioWorld_SkyMiddle".Translate(WorldLinkText.Km(path.ShownMetres).Named("KM"), WorldLinkText.Degrees(sky).ToString("0").Named("DEGREES")).Resolve();
        return (EndLabel(path, first: true, sky.AUp), middle, EndLabel(path, first: false, sky.BUp));
    }

    static void Labels(Rect strip, string from, string middle, string to)
    {
        Widgets.DrawBoxSolid(strip, Strip);
        var inner = strip.ContractedBy(StripPadding, 0f);
        // Centred down the strip, as one line or two.
        float tall = KitText.SpreadHeight(inner.width, from, middle, to);
        inner = new Rect(inner.x, inner.y + (inner.height - tall) / 2f, inner.width, tall);
        KitText.Spread(inner, from, middle, to, Muted);
    }

    static string EndLabel(WorldLinkPath path, bool first, bool up)
    {
        string name = first ? path.A.Label : path.B.Label;
        return up ? name : WorldLinkText.EndLabel(name, first ? path.HeightAMetres : path.HeightBMetres);
    }

    static void Dashed(Vector2 from, Vector2 to, Color color)
    {
        const float Dash = 5f;
        float length = (to - from).magnitude;
        if (length < 1f) return;
        Vector2 along = (to - from) / length;
        for (float at = 0f; at < length; at += Dash * 2f) Widgets.DrawLine(from + along * at, from + along * Mathf.Min(at + Dash, length), color, 1f);
    }
}
