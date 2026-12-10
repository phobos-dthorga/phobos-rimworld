using System;
using System.Collections.Generic;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;
using Phobos.Framework.Rules;

namespace Phobos.Radio.UI;

/// <summary>The sky over the telescope now, as it looks from below, with the whole sky under it.</summary>
public partial class Window_Telescope
{
    const int DomeSize = 240;
    /// <summary>The strength of the whole sky as points, and the row the dome is being drawn at.</summary>
    Color32[]? sky;
    int domeRow = DomeSize;
    Vec3 domeFor;

    void SkyPicture(Rect rect)
    {
        SkyMapPicture.Update(fromAbove: false);
        float mapHigh = Mathf.Clamp(rect.height * 0.26f, 110f, 170f), side = Mathf.Min(rect.height - mapHigh - PictureGap, rect.width);
        var upper = new Rect(0f, 0f, rect.width, side);
        Widgets.DrawBoxSolid(upper, Back);
        if (telescope is { } one)
        {
            Dome(new Rect(0f, 0f, side, side), one);
            SkyFacts(new Rect(side + 12f, 8f, rect.width - side - 20f, side - 16f), one);
            Frame(upper);
        }
        else Empty(upper, "PhobosRadioTelescopeUi_NoTelescopeText".Translate());
        WholeSky(new Rect(0f, rect.height - mapHigh, rect.width, mapHigh));
    }

    /// <summary>The dome's picture: drawn again every quarter hour of the game, some rows a frame.</summary>
    void PaintDome(Vec3 overhead)
    {
        PixelSheet sheet = Sheet("dome", DomeSize, DomeSize);
        if (Event.current.type != EventType.Repaint) return;
        int known = 0;
        foreach (float weight in SkySurvey.Weights) known = Gen.HashCombineInt(known, weight.GetHashCode());
        if (domeRow >= DomeSize && Changed("dome", Gen.HashCombineInt(known, Find.TickManager.TicksAbs / 625)))
        {
            (domeRow, domeFor) = (0, overhead);
            sky = SkyMapPicture.Strength.GetPixels32();
        }
        if (domeRow >= DomeSize || sky == null) return;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        for (; domeRow < DomeSize && clock.Elapsed.TotalMilliseconds < 3; domeRow++)
            for (int x = 0; x < DomeSize; x++)
            {
                // From below, with north up, east is on the left.
                double east = 1 - (x + 0.5) * 2 / DomeSize, north = (domeRow + 0.5) * 2 / DomeSize - 1, r = Math.Sqrt(east * east + north * north);
                if (r > 1)
                {
                    sheet.Points[domeRow * DomeSize + x] = default;
                    continue;
                }
                (double column, double row) = SkySurveyRule.Spot(TelescopeRule.At(domeFor, Math.Atan2(east, north) * 180 / Math.PI, 90 * (1 - r)));
                // The last hand's breadth over the horizon is dim.
                float light = Mathf.Clamp01((float)(1 - r) * 9f) * 0.75f + 0.25f;
                sheet.Points[domeRow * DomeSize + x] = Color32.Lerp(new Color32(6, 8, 16, 255), Sample(sky, column, row), light);
            }
        if (domeRow >= DomeSize) sheet.Show();
    }

    static Color32 Sample(Color32[] sky, double column, double row)
    {
        double whole = Math.Floor(column);
        int c = ((int)whole % SkySurveyRule.Columns + SkySurveyRule.Columns) % SkySurveyRule.Columns, r = Math.Clamp((int)Math.Floor(row), 0, SkySurveyRule.Rows - 1);
        float across = (float)(column - whole), down = (float)Math.Clamp(row - r, 0, 1);
        int next = (c + 1) % SkySurveyRule.Columns, under = Math.Min(r + 1, SkySurveyRule.Rows - 1);
        // The picture's first row is the lowest, the map's is the highest.
        Color32 Of(int at, int line) => sky[(SkySurveyRule.Rows - 1 - line) * SkySurveyRule.Columns + at];
        return Color32.Lerp(Color32.Lerp(Of(c, r), Of(next, r), across), Color32.Lerp(Of(c, under), Of(next, under), across), down);
    }

    void Dome(Rect rect, ITelescope one)
    {
        Vec3 overhead = Telescopes.OverheadOf(one);
        PaintDome(overhead);
        GUI.DrawTexture(rect, Sheet("dome", DomeSize, DomeSize).Texture, ScaleMode.StretchToFill);
        Vector2 middle = rect.center;
        float radius = rect.width / 2f;
        Vector2 Place(double bearing, double elevation)
        {
            float r = (float)(1 - elevation / 90) * radius, b = (float)bearing * Mathf.Deg2Rad;
            return middle + new Vector2(-Mathf.Sin(b) * r, -Mathf.Cos(b) * r);
        }
        Ring(middle, radius - 1f, Edge, 48);
        Ring(middle, radius * one.Figures.reachDegrees / 90f, new Color(Ink.r, Ink.g, Ink.b, 0.75f), 48);
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, Soft))
        {
            Widgets.Label(new Rect(middle.x - 20f, rect.y + 4f, 40f, 18f), "PhobosRadioTelescopeUi_North".Translate());
            Widgets.Label(new Rect(middle.x - 20f, rect.yMax - 22f, 40f, 18f), "PhobosRadioTelescopeUi_South".Translate());
            Widgets.Label(new Rect(rect.x + 2f, middle.y - 9f, 40f, 18f), "PhobosRadioTelescopeUi_East".Translate());
            Widgets.Label(new Rect(rect.xMax - 42f, middle.y - 9f, 40f, 18f), "PhobosRadioTelescopeUi_West".Translate());
        }
        foreach ((SkyJob job, Vec3 there) in Things())
        {
            (double bearing, double elevation) = TelescopeRule.Stands(overhead, there);
            if (elevation > 1) Spot(Place(bearing, elevation), job);
        }
        Caption(rect, "PhobosRadioTelescopeUi_DomeCaption".Translate());
        if (Telescopes.AimOf(one) is not { } aim) return;
        Vector2 at = Place(aim.Bearing, aim.Elevation);
        float size = 13f + Mathf.Sin(Time.realtimeSinceStartup * 2f) * 1.5f;
        for (int i = 0; i < 4; i++)
        {
            var way = new Vector2(i == 0 ? 1f : i == 1 ? -1f : 0f, i == 2 ? 1f : i == 3 ? -1f : 0f);
            Widgets.DrawLine(at + way * size, at + way * (size + 9f), Color.white, 2f);
        }
    }

    /// <summary>All that is known to be somewhere in the sky.</summary>
    static IEnumerable<(SkyJob Job, Vec3 There)> Things()
    {
        for (int i = 0; i < TelescopeSky.Clouds.Count; i++)
            if (TelescopeSky.CloudKnown(i)) yield return (new SkyJob(TelescopeSubject.Chemistry, i), TelescopeSky.Clouds[i].Direction);
        for (int i = 0; i < TelescopeSky.Galaxies.Count; i++)
            if (TelescopeSky.GalaxyKnown(i)) yield return (new SkyJob(TelescopeSubject.Galaxy, i), TelescopeSky.Galaxies[i].Direction);
        foreach (TelescopeFind find in TelescopeFinds.Book)
            if (find.kind == TelescopeFindKind.Pulsar && find.number >= 0 && find.number < TelescopeSky.Pulsars.Count)
                yield return (new SkyJob(TelescopeSubject.Pulsar, find.number), TelescopeSky.Pulsars[find.number].Direction);
        if (OddSignal.Stage != OddStage.None) yield return (new SkyJob(TelescopeSubject.Odd), OddSignal.Direction);
    }

    static Color InkOf(TelescopeSubject subject) => subject switch
    {
        TelescopeSubject.Pulsar => new Color(1f, 0.95f, 0.72f),
        TelescopeSubject.Chemistry => new Color(0.55f, 0.95f, 0.65f),
        TelescopeSubject.Galaxy => new Color(0.65f, 0.75f, 1f),
        TelescopeSubject.Odd => new Color(1f, 0.5f, 0.75f),
        _ => Color.white,
    };

    static string NameOf(SkyJob job) => job.Subject switch
    {
        TelescopeSubject.Pulsar => TelescopeSky.PulsarText(job.Target),
        TelescopeSubject.Chemistry => TelescopeSky.CloudText(job.Target),
        TelescopeSubject.Galaxy => TelescopeSky.GalaxyText(job.Target),
        _ => TelescopeSky.JobText(job),
    };

    /// <summary>A thing's mark: its own shape for each kind, so nobody needs the colours. Click to pick it.</summary>
    void Spot(Vector2 at, SkyJob job)
    {
        Color ink = InkOf(job.Subject);
        Shape(at, job.Subject, ink, 6f);
        var hit = new Rect(at.x - 10f, at.y - 10f, 20f, 20f);
        if (chosen == job) Ring(at, 12f, Color.white, 16);
        if (chosen == job || Mouse.IsOver(hit))
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, ink)) Widgets.Label(new Rect(at.x + 14f, at.y - 9f, 170f, 18f), NameOf(job));
        if (!Widgets.ButtonInvisible(hit)) return;
        chosen = job;
        SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
    }

    static void Shape(Vector2 at, TelescopeSubject subject, Color ink, float size)
    {
        switch (subject)
        {
            case TelescopeSubject.Pulsar:
                // A star of four points.
                Widgets.DrawLine(at + new Vector2(-size, 0f), at + new Vector2(size, 0f), ink, 1.5f);
                Widgets.DrawLine(at + new Vector2(0f, -size), at + new Vector2(0f, size), ink, 1.5f);
                Widgets.DrawBoxSolid(new Rect(at.x - 2f, at.y - 2f, 4f, 4f), ink);
                break;
            case TelescopeSubject.Chemistry:
                GUI.color = ink;
                Widgets.DrawBox(new Rect(at.x - size * 0.8f, at.y - size * 0.8f, size * 1.6f, size * 1.6f), 2);
                GUI.color = Color.white;
                break;
            case TelescopeSubject.Galaxy:
                Ring(at, size, ink, 14);
                Widgets.DrawBoxSolid(new Rect(at.x - 1f, at.y - 1f, 3f, 3f), ink);
                break;
            default:
                Vector2 top = at + new Vector2(0f, -size), left = at + new Vector2(-size, size * 0.8f), right = at + new Vector2(size, size * 0.8f);
                Widgets.DrawLine(top, left, ink, 1.5f);
                Widgets.DrawLine(left, right, ink, 1.5f);
                Widgets.DrawLine(right, top, ink, 1.5f);
                break;
        }
    }

    static void Ring(Vector2 middle, float radius, Color colour, int sides)
    {
        Vector2 last = middle + new Vector2(radius, 0f);
        for (int i = 1; i <= sides; i++)
        {
            float angle = Mathf.PI * 2f * i / sides;
            Vector2 next = middle + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            Widgets.DrawLine(last, next, colour, 1f);
            last = next;
        }
    }

    /// <summary>Beside the dome: what the telescope is, and what the marks are.</summary>
    static void SkyFacts(Rect rect, ITelescope one)
    {
        if (rect.width < 120f) return;
        InGroup(rect, inner =>
        {
            float y = 0f;
            const float High = 42f;
            float wide = Mathf.Min(inner.width, 230f);
            void Tile(string label, string value, string tip)
            {
                KitRows.Tile(new Rect(0f, y, wide, High), label, value, Color.white, tip);
                y += High + 6f;
            }
            TelescopeFigures figures = one.Figures;
            Tile("PhobosRadioTelescopeUi_TileLit".Translate(), "PhobosRadioTelescopeUi_Metres".Translate(figures.litMetres.ToString("0").Named("METRES")).Resolve(), "PhobosRadioTelescopeUi_TileLitTip".Translate());
            Tile("PhobosRadioTelescopeUi_TileSharp".Translate(), "PhobosRadioTelescopeUi_Degrees".Translate(TelescopeRule.BeamDegrees(figures.litMetres, SkySurveyRule.LineMHz).ToString("0.00").Named("DEGREES")).Resolve(),
                "PhobosRadioTelescopeUi_TileSharpTip".Translate());
            Tile("PhobosRadioTelescopeUi_TileSky".Translate(), ((float)Telescopes.ShareOfSky(one)).ToStringPercent(), "PhobosRadioTelescopeUi_TileSkyTip".Translate());
            Tile("PhobosRadioTelescopeUi_TileTop".Translate(), "PhobosRadioTelescopeUi_GHz".Translate((figures.topMHz / 1000f).ToString("0.0").Named("GHZ")).Resolve(), "PhobosRadioTelescopeUi_TileTopTip".Translate());
            y += 6f;
            void Legend(TelescopeSubject subject, string text)
            {
                Shape(new Vector2(10f, y + 10f), subject, InkOf(subject), 6f);
                using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft)) Widgets.Label(new Rect(26f, y, inner.width - 26f, 20f), text);
                y += 21f;
            }
            Legend(TelescopeSubject.Pulsar, "PhobosRadioTelescopeUi_LegendPulsar".Translate());
            Legend(TelescopeSubject.Chemistry, "PhobosRadioTelescopeUi_LegendCloud".Translate());
            Legend(TelescopeSubject.Galaxy, "PhobosRadioTelescopeUi_LegendGalaxy".Translate());
            if (OddSignal.Stage != OddStage.None) Legend(TelescopeSubject.Odd, "PhobosRadioTelescopeUi_LegendOdd".Translate());
        });
    }

    /// <summary>All of the sky, pole to pole, with the part the telescope ever sees. A strip may be picked to listen to.</summary>
    void WholeSky(Rect rect)
    {
        GUI.DrawTexture(rect, SkyMapPicture.Strength, ScaleMode.StretchToFill);
        float high = rect.height / SkySurveyRule.Rows, wide = rect.width / SkySurveyRule.Columns;
        if (telescope is { } one)
        {
            int first = -1, last = -1;
            for (int row = 0; row < SkySurveyRule.Rows; row++)
            {
                if (!Telescopes.StripInReach(one, row)) continue;
                if (first < 0) first = row;
                last = row;
            }
            if (first >= 0)
            {
                var dark = new Color(0f, 0f, 0f, 0.5f);
                Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width, first * high), dark);
                Widgets.DrawBoxSolid(new Rect(rect.x, rect.y + (last + 1) * high, rect.width, rect.height - (last + 1) * high), dark);
                Widgets.DrawBoxSolid(new Rect(rect.x, rect.y + first * high, rect.width, 1f), Ink);
                Widgets.DrawBoxSolid(new Rect(rect.x, rect.y + (last + 1) * high - 1f, rect.width, 1f), Ink);
            }
            if (one.State.now is { subject: TelescopeSubject.Survey } tape && one.Stopped == null)
                Widgets.DrawBoxSolid(new Rect(rect.x, rect.y + tape.target * high, rect.width * Mathf.Clamp01(tape.hours / TelescopeRulesDef.Current.tapeHours), Mathf.Max(2f, high)), new Color(Mark.r, Mark.g, Mark.b, 0.4f));
        }
        if (chosen is { Subject: TelescopeSubject.Survey } strip) Widgets.DrawBoxSolid(new Rect(rect.x, rect.y + strip.Target * high, rect.width, Mathf.Max(2f, high)), new Color(1f, 1f, 1f, 0.45f));
        foreach ((SkyJob job, Vec3 there) in Things())
        {
            (double column, double row) = SkySurveyRule.Spot(there);
            Spot(new Vector2(rect.x + (float)(column + 0.5) * wide, rect.y + (float)(row + 0.5) * high), job);
        }
        Frame(rect);
        Caption(rect, "PhobosRadioTelescopeUi_WholeCaption".Translate());
        TooltipHandler.TipRegion(rect, "PhobosRadioTelescopeUi_WholeTip".Translate());
        if (!Widgets.ButtonInvisible(rect)) return;
        chosen = new SkyJob(TelescopeSubject.Survey, Mathf.Clamp((int)((Event.current.mousePosition.y - rect.y) / high), 0, SkySurveyRule.Rows - 1));
        SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
    }

    void SkySide(Rect rect)
    {
        float y = KitRows.SectionBar(0f, rect.width, null, chosen is { } named ? NameOf(named).CapitalizeFirst() : "PhobosRadioTelescopeUi_PickTitle".Translate().Resolve());
        if (chosen is not { } job)
        {
            Say(ref y, rect.width, "PhobosRadioTelescopeUi_Pick".Translate(), Soft);
            ListenButtons(ref y, rect.width, null);
            return;
        }
        if (telescope is { } one) UpFacts(ref y, rect.width, one, job);
        switch (job.Subject)
        {
            case TelescopeSubject.Survey:
                float weight = SkySurvey.Weights[job.Target];
                Say(ref y, rect.width, weight <= 0f ? "PhobosRadioSky_StripUnknown".Translate().Resolve() : "PhobosRadioSky_StripKnown".Translate(SkySurveyRule.NoiseOf(weight).ToString("0.000").Named("KELVIN")).Resolve(), Soft);
                int here = 0;
                foreach ((SkyJob thing, Vec3 there) in Things())
                    if (thing.Subject == TelescopeSubject.Pulsar && SkySurveyRule.RowOf(there) == job.Target) here++;
                Say(ref y, rect.width, "PhobosRadioTelescopeUi_StripPulsars".Translate(here.Named("COUNT")).Resolve(), Soft);
                break;
            case TelescopeSubject.Pulsar:
                Pulsar pulsar = TelescopeSky.Pulsars[job.Target];
                Say(ref y, rect.width, "PhobosRadioTelescopeUi_PulsarShort".Translate(TelescopeFinds.BeatText(pulsar).Named("BEAT"), TelescopeFinds.FarText(pulsar.LightYears).Named("FAR")).Resolve(), Soft);
                if (ShowPage(ref y, rect.width, TelescopeScreen.Pulsars)) pulsarAt = job.Target;
                break;
            case TelescopeSubject.Chemistry:
                Say(ref y, rect.width, MoleculesText(job.Target), Soft);
                if (ShowPage(ref y, rect.width, TelescopeScreen.Chemistry)) cloudAt = job.Target;
                break;
            case TelescopeSubject.Galaxy:
                if (ShowPage(ref y, rect.width, TelescopeScreen.Galaxy)) galaxyAt = job.Target;
                break;
            case TelescopeSubject.Odd:
                ShowPage(ref y, rect.width, TelescopeScreen.Odd);
                break;
        }
        // A cloud is listened to for one molecule at a time: that is chosen on its own page.
        ListenButtons(ref y, rect.width, job.Subject == TelescopeSubject.Chemistry || job.Subject == TelescopeSubject.Odd && !OddSignal.Listening ? null : job);
    }

    bool ShowPage(ref float y, float width, TelescopeScreen page)
    {
        if (!Button(ref y, width, "PhobosRadioTelescopeUi_ShowPage".Translate())) return false;
        Go(page);
        return true;
    }

    /// <summary>When it is up: how many hours a day, and how long until it is.</summary>
    static void UpFacts(ref float y, float width, ITelescope one, SkyJob job)
    {
        if (TelescopeSky.DirectionOf(job) is not { } there)
        {
            Say(ref y, width, (Telescopes.StripInReach(one, job.Target) ? "PhobosRadioTelescopeUi_StripUp" : "PhobosRadioTelescopeUi_NeverUp").Translate());
            return;
        }
        double hours = Telescopes.ShareOfDay(one, there) * 24;
        int rises = hours <= 0 ? -1 : Telescopes.RisesIn(one, there);
        Say(ref y, width, rises < 0 ? "PhobosRadioTelescopeUi_NeverUp".Translate().Resolve()
            : rises == 0 ? "PhobosRadioTelescopeUi_UpNow".Translate(hours.ToString("0.#").Named("HOURS")).Resolve()
            : "PhobosRadioTelescopeUi_UpIn".Translate(rises.Named("IN"), hours.ToString("0.#").Named("HOURS")).Resolve());
    }

    static string MoleculesText(int cloud)
    {
        var names = new List<string>();
        foreach (TelescopeFind find in TelescopeFinds.Book)
            if (find.kind == TelescopeFindKind.Molecule && find.number == cloud && find.Molecule is { } molecule) names.Add(molecule.label);
        return names.Count == 0 ? "PhobosRadioTelescopeUi_CloudNothing".Translate().Resolve() : "PhobosRadioTelescopeUi_CloudHolds".Translate(names.ToCommaList(useAnd: true).Named("MOLECULES")).Resolve();
    }
}
