using System.Collections.Generic;
using Phobos.Framework.Interface;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Phobos.Framework.Space;

namespace Phobos.Radio.UI;

/// <summary>
/// One satellite over one home, or over a far ground station (Radio 0.179.0), ready to draw (Radio 0.144.0; docs/development/radio-data-links.md, DL53): its way across the sky, and the speeds along it
/// for the pass under way or the next one. Worked out when the window reads afresh, so drawing only places points.
/// </summary>
public sealed class SkyCard
{
    /// <summary>How many points a pass is drawn from.</summary>
    const int Points = 72;

    public readonly WorldObject_PhobosSatellite Satellite;
    /// <summary>Where it is seen from, and that place's name.</summary>
    public readonly PlanetTile Tile;
    public readonly string Place;
    /// <summary>For a far ground station: how its mail goes on, in one line (Radio 0.179.0).</summary>
    public readonly string? OnBy;
    public readonly SkyTrack? Track;
    public readonly SkyFigures? Figures;
    /// <summary>For one that carries mail and cannot talk to this home: why, in one line (Radio 0.153.1).</summary>
    public readonly string? Why;
    /// <summary>For one whose mail it does hear: whether by an antenna that looks along the ground (Radio 0.155.0).</summary>
    public readonly bool AlongGround;
    /// <summary>
    /// For a recon satellite with its own fast downlink, over a home (Radio 0.418.0, RS7): what that downlink brings down and the station that hears it,
    /// or, with no station hearing it, <see cref="FastMissing"/>. Read once with the card, from <see cref="SatelliteSky.Downlink"/>.
    /// </summary>
    public readonly SkyFigures? Fast;
    public readonly string? FastStation;
    public readonly bool FastMissing;
    /// <summary>The pass shown, in the satellite's own ticks.</summary>
    public double Rises { get; private set; }
    public double Sets { get; private set; }
    public readonly float Daylight;
    public Vector2[] Way { get; private set; } = System.Array.Empty<Vector2>();
    public float[] Down { get; private set; } = System.Array.Empty<float>();
    public float[] Up { get; private set; } = System.Array.Empty<float>();
    public double Top { get; private set; }

    SkyCard(WorldObject_PhobosSatellite satellite, PlanetTile tile, string place)
    {
        Satellite = satellite;
        Tile = tile;
        Place = place;
        Track = SatelliteSky.Track(satellite, tile);
        Daylight = GenCelestial.CelestialSunGlow(tile, Find.TickManager.TicksAbs);
    }

    /// <summary>Over a far ground station, at no more than its best microwave way home passes on.</summary>
    public SkyCard(WorldObject_PhobosSatellite satellite, IGroundSite site) : this(satellite, ((WorldObject)site).Tile, ((WorldObject)site).LabelCap)
    {
        if (Track == null || !satellite.Payload.CarriesData) return;
        (Map? home, BackboneWay? way) = GroundStations.HomeOf(site);
        if (home == null || way == null) Why = "PhobosRadioGround_WhyNoWay".Translate().Resolve();
        else if (!SatelliteMail.HasStation(home)) Why = "PhobosRadioMail_NoStation".Translate().Resolve();
        else
        {
            Figures = SatelliteSky.Over(satellite, site, way);
            if (Figures is not { DownBits: > 0, UpBits: > 0 }) Why = "PhobosRadioGround_WhyWeak".Translate().Resolve();
            else OnBy = "PhobosRadioGround_NoteOn".Translate(home.Parent.LabelCap.Named("HOME"), RadioData.Speed(way.Worth).Named("SPEED")).Resolve();
        }
        Draw();
    }

    public SkyCard(WorldObject_PhobosSatellite satellite, Map home) : this(satellite, home.Tile, home.Parent.LabelCap)
    {
        if (Track == null) return;
        Figures = satellite.Payload.CarriesData ? SatelliteSky.Over(satellite, home) : null;
        if (satellite.Payload.CarriesData && Figures is not { DownBits: > 0, UpBits: > 0 }) Why = SatelliteMail.WhyText(satellite, home);
        AlongGround = Why == null && Figures != null && SatelliteSky.AlongGround(satellite, home);
        if (satellite.DownlinkRadio != null)
        {
            if (SatelliteSky.Downlink(satellite, home) is { Sky: { DownBits: > 0 } fast, Station: { } station }) (Fast, FastStation) = (fast, station.LabelShort);
            else FastMissing = true;
        }
        Draw();
    }

    /// <summary>The points of the pass under way, or the next.</summary>
    void Draw()
    {
        if (Track!.Always) return;
        (Rises, Sets) = Track.PassAt(SatelliteSky.Clock(Satellite));
        Way = new Vector2[Points];
        if (Figures != null) (Down, Up) = (new float[Points], new float[Points]);
        for (int i = 0; i < Points; i++)
        {
            double at = Rises + (Sets - Rises) * i / (Points - 1);
            (double along, double high) = Track.SkyAt(at);
            Way[i] = new Vector2((float)along, (float)high);
            if (Figures == null) continue;
            (double down, double up) = Figures.SpeedAt(at);
            (Down[i], Up[i]) = ((float)down, (float)up);
            Top = System.Math.Max(Top, System.Math.Max(down, up));
        }
    }

    /// <summary>How far through the pass shown it is now, from 0 to 1; below 0 before it rises.</summary>
    public double Through => Track is { Always: false } ? (SatelliteSky.Clock(Satellite) - Rises) / (Sets - Rises) : 0.5;

    public bool UpNow => Track != null && (Track.Always || Through is >= 0 and <= 1);

    public int RisesInTicks => Track is { Always: false } ? Mathf.Max(0, (int)(Rises - SatelliteSky.Clock(Satellite))) : 0;
}

/// <summary>
/// The sky over a home with a satellite crossing it, the speed of its data beneath (Radio 0.144.0, DL53; the owner: "strikingly visual"). Presentation only.
/// <para>Cost: nothing while the window is shut. Open, for each card on screen, about two hundred small boxes and lines a frame, and one sine or two for
/// where the satellite is now.</para>
/// </summary>
public static class SkyArc
{
    const int SkyBands = 12, Stars = 34;
    const float GroundHeight = 9f;

    static readonly Color NightTop = new(0.02f, 0.03f, 0.07f), NightLow = new(0.07f, 0.09f, 0.17f);
    static readonly Color DayTop = new(0.07f, 0.17f, 0.31f), DayLow = new(0.24f, 0.38f, 0.48f);
    static readonly Color Ground = new(0.05f, 0.06f, 0.05f), Mast = new(0.62f, 0.66f, 0.68f);
    static readonly Color Faint = new(1f, 1f, 1f, 0.10f), Ahead = new(1f, 1f, 1f, 0.32f), FaintInk = new(1f, 1f, 1f, 0.45f);
    internal static readonly Color DownColour = BudgetSteps.Gain, UpColour = new(0.96f, 0.68f, 0.30f);

    /// <summary>The sky itself, the arc, and the satellite on it.</summary>
    public static void DrawSky(Rect rect, SkyCard card)
    {
        Widgets.BeginGroup(rect);
        try
        {
            Sky(new Rect(0f, 0f, rect.width, rect.height), card);
        }
        finally
        {
            Widgets.EndGroup();
        }
        GUI.color = Color.white;
    }

    static void Sky(Rect rect, SkyCard card)
    {
        float ground = rect.height - GroundHeight, band = ground / SkyBands;
        for (int i = 0; i < SkyBands; i++)
        {
            float t = (i + 0.5f) / SkyBands;
            Widgets.DrawBoxSolid(new Rect(0f, i * band, rect.width, band + 1f), Color.Lerp(Color.Lerp(NightTop, NightLow, t), Color.Lerp(DayTop, DayLow, t), card.Daylight));
        }
        // The same stars each time for a home: a sum of its tile, no random numbers kept.
        float dark = 1f - card.Daylight;
        if (dark > 0.1f)
            for (int i = 0; i < Stars; i++)
            {
                int hash = Gen.HashCombineInt(card.Tile.tileId, i * 7919);
                float x = (hash & 1023) / 1023f * rect.width, y = (hash >> 10 & 1023) / 1023f * (ground - 12f), size = (hash >> 20 & 3) == 0 ? 2f : 1f;
                Widgets.DrawBoxSolid(new Rect(x, y, size, size), new Color(1f, 1f, 1f, dark * (0.25f + (hash >> 22 & 3) * 0.18f)));
            }
        float radius = Mathf.Min(rect.width / 2f - 14f, ground - 12f);
        var foot = new Vector2(rect.width / 2f, ground);
        Vector2 At(Vector2 sky) => new(foot.x + sky.x * radius, foot.y - sky.y * radius);

        // The dome, with a third and two thirds of the way up marked at its edge.
        Vector2 last = At(new Vector2(-1f, 0f));
        for (int i = 1; i <= 24; i++)
        {
            float angle = Mathf.PI * i / 24f;
            Vector2 next = At(new Vector2(-Mathf.Cos(angle), Mathf.Sin(angle)));
            Widgets.DrawLine(last, next, Faint, 1f);
            last = next;
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, FaintInk))
            foreach (int degrees in Marks)
            {
                Vector2 mark = At(new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad)));
                Widgets.Label(new Rect(mark.x + 4f, mark.y - 9f, 34f, 18f), degrees + "°");
            }

        Widgets.DrawBoxSolid(new Rect(0f, ground, rect.width, GroundHeight), Ground);
        Vector2 tip = foot + new Vector2(0f, -15f);
        Widgets.DrawLine(foot, tip, Mast, 2f);
        Widgets.DrawLine(foot + new Vector2(-5f, 0f), foot + new Vector2(0f, -9f), Mast, 1f);
        Widgets.DrawLine(foot + new Vector2(5f, 0f), foot + new Vector2(0f, -9f), Mast, 1f);
        if (card.Track is not { } track) return;

        double through = card.Through;
        Color bright = card.Satellite.Silent ? PhobosWidgets.Off : DownColour;
        for (int i = 1; i < card.Way.Length; i++)
            Widgets.DrawLine(At(card.Way[i - 1]), At(card.Way[i]), (double)i / (card.Way.Length - 1) <= through ? bright : Ahead, 2f);
        if (!card.UpNow) return;

        (double along, double up) = track.SkyAt(SatelliteSky.Clock(card.Satellite));
        Vector2 satellite = At(new Vector2((float)along, (float)up));
        if (!card.Satellite.Silent && card.Figures?.SpeedAt(SatelliteSky.Clock(card.Satellite)) is { } speed)
        {
            Beam(tip, satellite, speed.Down, card, toGround: true, DownColour);
            Beam(tip, satellite, speed.Up, card, toGround: false, UpColour);
        }
        const float icon = 26f;
        Widgets.DrawBoxSolid(new Rect(satellite.x - 9f, satellite.y - 9f, 18f, 18f), new Color(bright.r, bright.g, bright.b, 0.18f));
        GUI.DrawTexture(new Rect(satellite.x - icon / 2f, satellite.y - icon / 2f, icon, icon), SatelliteTextures.Satellite, ScaleMode.ScaleToFit);
    }

    static readonly int[] Marks = { 30, 60 };

    /// <summary>Marks running along the way between the mast and the satellite, closer together the faster the data.</summary>
    static void Beam(Vector2 mast, Vector2 satellite, double speed, SkyCard card, bool toGround, Color colour)
    {
        double top = card.Track!.Always ? speed : card.Top;
        if (speed <= 0 || top <= 0) return;
        int marks = 2 + Mathf.RoundToInt(7f * (float)(speed / top));
        float moved = Find.TickManager.Paused ? 0.3f : Time.realtimeSinceStartup * 0.35f % 1f;
        Vector2 side = new Vector2(satellite.y - mast.y, mast.x - satellite.x).normalized * (toGround ? 2.5f : -2.5f);
        for (int i = 0; i < marks; i++)
        {
            float t = (i + moved) / marks;
            Vector2 at = Vector2.Lerp(toGround ? satellite : mast, toGround ? mast : satellite, t) + side;
            Widgets.DrawBoxSolid(new Rect(at.x - 1.5f, at.y - 1.5f, 3f, 3f), new Color(colour.r, colour.g, colour.b, 0.85f));
        }
    }

    /// <summary>The speed through the pass: down as bars, what has gone by filled in; up as a line; now marked.</summary>
    public static void DrawSpeeds(Rect rect, SkyCard card)
    {
        Widgets.DrawBoxSolid(rect, BudgetSteps.Background);
        if (card.Top <= 0 || card.Down.Length == 0) return;
        double through = card.Through;
        float width = rect.width / card.Down.Length, high = rect.height - 4f;
        for (int i = 0; i < card.Down.Length; i++)
        {
            bool gone = (double)i / (card.Down.Length - 1) <= through;
            float bar = high * (float)(card.Down[i] / card.Top);
            Widgets.DrawBoxSolid(new Rect(rect.x + i * width, rect.yMax - bar, Mathf.Max(1f, width - 1f), bar), gone ? DownColour : new Color(DownColour.r, DownColour.g, DownColour.b, 0.28f));
            float line = high * (float)(card.Up[i] / card.Top);
            Widgets.DrawBoxSolid(new Rect(rect.x + i * width, rect.yMax - line - 1f, width, 2f), gone ? UpColour : new Color(UpColour.r, UpColour.g, UpColour.b, 0.5f));
        }
        if (through is >= 0 and <= 1) Widgets.DrawBoxSolid(new Rect(rect.x + (float)through * rect.width, rect.y, 1f, rect.height), Color.white);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, FaintInk)) Widgets.Label(new Rect(rect.x + 4f, rect.y, 140f, 18f), RadioData.Speed(card.Top));
        TooltipHandler.TipRegion(rect, "PhobosRadioSat_SpeedsTip".Translate());
    }
}
