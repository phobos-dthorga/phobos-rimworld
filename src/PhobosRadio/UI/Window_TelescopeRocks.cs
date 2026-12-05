using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>A rock on its way as the radar draws it, and another galaxy speed by speed.</summary>
public partial class Window_Telescope
{
    // ---- Rocks ----

    const int EchoSize = 160;
    /// <summary>The rock that is looked at: one on its way, or one from the book by its own number.</summary>
    int rockAt = -1, rockFor = -1;
    RockPoint[] rockShape = Array.Empty<RockPoint>();
    Vector2 rockScroll;
    readonly List<int> rockList = new();

    static SkyRock? Coming(int shape) => SkyRocks.Coming.FirstOrDefault(rock => rock.shape == shape);

    int RockNow()
    {
        rockList.Clear();
        foreach (SkyRock rock in SkyRocks.Coming) rockList.Add(rock.shape);
        for (int i = TelescopeFinds.Book.Count - 1; i >= 0; i--)
            if (TelescopeFinds.Book[i].kind == TelescopeFindKind.Rock && !rockList.Contains(TelescopeFinds.Book[i].number)) rockList.Add(TelescopeFinds.Book[i].number);
        if (!rockList.Contains(rockAt)) rockAt = rockList.Count > 0 ? rockList[0] : -1;
        if (rockAt >= 0 && rockFor != rockAt) (rockShape, rockFor) = (SkyRockRule.Shape(rockAt), rockAt);
        return rockAt;
    }

    void RockPicture(Rect rect)
    {
        float barsHigh = Mathf.Min(34f + Telescopes.All.Count * 30f, rect.height * 0.4f);
        var upper = new Rect(0f, 0f, rect.width, rect.height - barsHigh - PictureGap);
        RockBars(new Rect(0f, upper.yMax + PictureGap, rect.width, barsHigh));
        if (RockNow() < 0)
        {
            Empty(upper, "PhobosRadioTelescopeUi_RockNone".Translate());
            return;
        }
        Pick(new Rect(0f, 0f, ListWide, upper.height), rockList, one => one == rockAt, RockRow, one => rockAt = one, ref rockScroll);
        float x = ListWide + PictureGap, side = Mathf.Min((upper.width - x - PictureGap) / 2f, upper.height);
        var echo = new Rect(x, 0f, side, side);
        var shape = new Rect(echo.xMax + PictureGap, 0f, side, side);
        SkyRock? coming = Coming(rockAt);
        double stands = coming == null ? 60 : TelescopeRule.EchoStands(coming.reachKm, coming.KmNow);
        PixelSheet echoSheet = Sheet("echo", EchoSize, EchoSize), shapeSheet = Sheet("rock", EchoSize, EchoSize);
        if (moves)
        {
            double turns = Time.realtimeSinceStartupAsDouble * 0.5;
            SkyPainter.Echo(echoSheet, rockShape, turns, stands, (int)(Time.realtimeSinceStartup * 12f));
            shapeSheet.Clear(SkyPainter.Night);
            SkyPainter.Rock(shapeSheet, rockShape, turns, Known(stands), EchoSize / 2f, EchoSize / 2f, EchoSize * 0.34f);
            echoSheet.Show();
            shapeSheet.Show();
        }
        GUI.DrawTexture(echo, echoSheet.Texture, ScaleMode.StretchToFill);
        GUI.DrawTexture(shape, shapeSheet.Texture, ScaleMode.StretchToFill);
        Frame(echo);
        Frame(shape);
        Caption(echo, "PhobosRadioTelescopeUi_EchoCaption".Translate(), colour: Color.white);
        Caption(shape, "PhobosRadioTelescopeUi_ShapeCaption".Translate());
        TooltipHandler.TipRegion(echo, "PhobosRadioTelescopeUi_EchoTip".Translate());
        if (coming == null) return;
        using (new TextBlock(GameFont.Medium, TextAnchor.MiddleCenter, Ink))
            Widgets.Label(new Rect(x, echo.yMax + 4f, 2f * side + PictureGap, 34f), "PhobosRadioTelescopeUi_RockLandsIn".Translate(coming.TicksLeft.ToStringTicksToPeriod().Named("TIME")));
    }

    /// <summary>How much of its shape an echo so strong has shown.</summary>
    static float Known(double stands) => Mathf.Clamp01((float)Math.Log10(Math.Max(1, stands / TelescopeRule.RadarSure)) / 1.6f + 0.06f);

    (string, string, Color) RockRow(int shape)
    {
        if (Coming(shape) is { } rock) return (rock.name, "▼", PhobosWidgets.Caution);
        return (TelescopeFinds.Of(TelescopeFindKind.Rock, shape)?.RenamableLabel ?? "?", "●", Soft);
    }

    /// <summary>How long ahead each of the colony's telescopes sees a rock coming: a small one, an ordinary one, a large one.</summary>
    static void RockBars(Rect rect)
    {
        Widgets.DrawBoxSolid(rect, Back);
        Frame(rect);
        InGroup(rect, inner =>
        {
            Caption(inner, "PhobosRadioTelescopeUi_BarsCaption".Translate());
            float most = TelescopeRulesDef.Current.rockMostHours, y = 26f, from = 190f, wide = inner.width - from - 110f;
            foreach (ITelescope one in Telescopes.All)
            {
                if (y + 26f > inner.height) break;
                bool on = one.State.radar && one.Stopped == null;
                using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, on ? Color.white : Soft)) Widgets.Label(new Rect(8f, y, from - 12f, 24f), one.TelescopeLabel.CapitalizeFirst().Truncate(from - 12f));
                float hours = 0f;
                for (int i = 0; i < 3; i++)
                {
                    double seen = Math.Min(most, TelescopeRule.WarningHours(SkyRocks.RadarKm(one, TelescopeRule.RockM2(i == 0 ? 1.5 : i == 1 ? 3 : 9))));
                    if (i == 1) hours = (float)seen;
                    // By the root, so an hour can be told from six while two and a half days still fit.
                    Widgets.DrawBoxSolid(new Rect(from, y + 3f + i * 6f, Mathf.Max(1f, wide * Mathf.Sqrt((float)seen / most)), 4f), on ? i == 1 ? Ink : new Color(Ink.r, Ink.g, Ink.b, 0.45f) : PhobosWidgets.Off);
                }
                using (new TextBlock(GameFont.Small, TextAnchor.MiddleRight, on ? Ink : Soft))
                    Widgets.Label(new Rect(inner.width - 112f, y, 104f, 24f), on ? Mathf.RoundToInt(hours * GenDate.TicksPerHour).ToStringTicksToPeriod(allowSeconds: false) : "PhobosRadioTelescopeUi_BarOff".Translate().Resolve());
                y += 30f;
            }
        });
        TooltipHandler.TipRegion(rect, "PhobosRadioTelescopeUi_BarsTip".Translate());
    }

    void RockSide(Rect rect)
    {
        float y = KitRows.SectionBar(0f, rect.width, null, "PhobosRadioTelescopeUi_TabRocks".Translate());
        if (RockNow() < 0)
        {
            Say(ref y, rect.width, "PhobosRadioTelescopeUi_RockNoneSide".Translate(), Soft);
            return;
        }
        if (Coming(rockAt) is { } rock)
        {
            double stands = TelescopeRule.EchoStands(rock.reachKm, rock.KmNow);
            Say(ref y, rect.width, rock.name.CapitalizeFirst(), Ink);
            Row(ref y, rect.width, "PhobosRadioTelescopeUi_RockWide".Translate(), "PhobosRadioTelescopeUi_Metres".Translate(rock.across.ToString("0.#").Named("METRES")).Resolve());
            Row(ref y, rect.width, "PhobosRadioTelescopeUi_RockFar".Translate(), "PhobosRadioTelescopeUi_Km".Translate(rock.KmNow.ToString("N0").Named("KM")).Resolve());
            Row(ref y, rect.width, "PhobosRadioTelescopeUi_RockStuff".Translate(), rock.Stuff?.LabelCap.Resolve() ?? "?");
            Row(ref y, rect.width, "PhobosRadioTelescopeUi_RockShape".Translate(), Known(stands).ToStringPercent(), tip: "PhobosRadioTelescopeUi_RockShapeTip".Translate());
            y += 4f;
            if (rock.map is { } map && Button(ref y, rect.width, "PhobosRadioTelescopeUi_RockWhere".Translate(), "PhobosRadioTelescopeUi_RockWhereTip".Translate())) CameraJumper.TryJump(rock.cell, map);
            return;
        }
        if (TelescopeFinds.Of(TelescopeFindKind.Rock, rockAt) is { } find) Page(ref y, rect.width, find);
    }

    // ---- Another galaxy ----

    const int GalaxyPlaces = 120;
    int galaxyAt = -1, seenOf = -1;
    SkyPainter.GalaxyView galaxyView = SkyPainter.GalaxyView.OneSpeed;
    float galaxySpeed = 8f;
    Task<GalaxySeen>? making;
    Vector2 galaxyScroll;
    readonly List<int> galaxyList = new();

    void DropGalaxy() => (making, seenOf) = (null, -1);

    FarGalaxy? GalaxyNow()
    {
        galaxyList.Clear();
        for (int i = 0; i < TelescopeSky.Galaxies.Count; i++)
            if (TelescopeSky.GalaxyKnown(i)) galaxyList.Add(i);
        if (!galaxyList.Contains(galaxyAt)) galaxyAt = galaxyList.Count > 0 ? galaxyList[0] : -1;
        return galaxyAt < 0 ? null : TelescopeSky.Galaxies[galaxyAt];
    }

    /// <summary>The galaxy as the sharpest telescope that has listened to it sees it, worked out beside the game. Null while it is being made, or where nobody has listened.</summary>
    GalaxySeen? SeenNow(FarGalaxy galaxy)
    {
        if (!TelescopeFinds.Has(TelescopeFindKind.Galaxy, galaxy.Number)) return null;
        bool arms = TelescopeFinds.Of(TelescopeFindKind.Arms, galaxy.Number) is not null;
        float lit = TelescopeFinds.Of(TelescopeFindKind.Arms, galaxy.Number)?.figure ?? 13f;
        int of = galaxy.Number * 2 + (arms ? 1 : 0);
        if (seenOf != of || making == null)
        {
            seenOf = of;
            int seed = SkySurvey.GalaxySeed;
            // The picture holds 1.22 times the galaxy's width.
            double spots = GalaxyPlaces * TelescopeRule.BeamDegrees(lit, SkySurveyRule.LineMHz) / (1.22 * galaxy.AcrossDegrees);
            making = Task.Run(() => GalaxySeen.Make(seed, galaxy, GalaxyPlaces, Math.Min(spots, GalaxyPlaces / 2.0)));
            drawn.Remove("galaxy");
        }
        if (making.IsFaulted) throw new InvalidOperationException("the galaxy could not be worked out", making.Exception);
        return making.IsCompletedSuccessfully ? making.Result : null;
    }

    void GalaxyPicture(Rect rect)
    {
        if (GalaxyNow() is not { } galaxy)
        {
            Empty(rect, "PhobosRadioTelescopeUi_GalaxyNone".Translate());
            return;
        }
        Pick(new Rect(0f, 0f, ListWide, rect.height), galaxyList, one => one == galaxyAt,
            one => (TelescopeSky.GalaxyText(one).CapitalizeFirst(), TelescopeFinds.Has(TelescopeFindKind.Arms, one) ? "●" : TelescopeFinds.Has(TelescopeFindKind.Galaxy, one) ? "◐" : "○", InkOf(TelescopeSubject.Galaxy)),
            one => galaxyAt = one, ref galaxyScroll);
        float x = ListWide + PictureGap, wide = rect.width - x, low = 130f, side = Mathf.Min(wide, rect.height - low - PictureGap);
        var square = new Rect(x + (wide - side) / 2f, 0f, side, side);
        var plots = new Rect(x, square.yMax + PictureGap, wide, low);
        Widgets.DrawBoxSolid(new Rect(x, 0f, wide, side), Back);
        if (!TelescopeFinds.Has(TelescopeFindKind.Galaxy, galaxy.Number))
        {
            Empty(new Rect(x, 0f, wide, rect.height), "PhobosRadioTelescopeUi_GalaxyNotListened".Translate());
            return;
        }
        if (SeenNow(galaxy) is not { } seen)
        {
            Empty(new Rect(x, 0f, wide, rect.height), "PhobosRadioTelescopeUi_GalaxyWorking".Translate());
            return;
        }
        PixelSheet sheet = Sheet("galaxy", 240, 240);
        int speed = Mathf.Clamp(Mathf.RoundToInt(galaxySpeed), 0, FarGalaxyRule.Speeds - 1);
        if (Event.current.type == EventType.Repaint && Changed("galaxy", Gen.HashCombineInt(seenOf * 10 + (int)galaxyView, galaxyView == SkyPainter.GalaxyView.OneSpeed ? speed : -1)))
        {
            SkyPainter.Galaxy(sheet, seen, galaxyView, speed);
            sheet.Show();
        }
        GUI.DrawTexture(square, sheet.Texture, ScaleMode.StretchToFill);
        Frame(new Rect(x, 0f, wide, side));
        Caption(new Rect(x, 0f, wide, side), galaxyView switch
        {
            SkyPainter.GalaxyView.OneSpeed => "PhobosRadioTelescopeUi_GalaxyOne".Translate(SpeedText(FarGalaxyRule.SpeedOf(speed)).Named("SPEED")).Resolve(),
            SkyPainter.GalaxyView.TowardAndAway => "PhobosRadioTelescopeUi_GalaxyTurning".Translate().Resolve(),
            _ => "PhobosRadioTelescopeUi_GalaxyAll".Translate().Resolve(),
        });
        float half = (plots.width - PictureGap) / 2f;
        SpeedBars(new Rect(plots.x, plots.y, half, plots.height), seen, speed);
        Turning(new Rect(plots.x + half + PictureGap, plots.y, half, plots.height), galaxy);
    }

    /// <summary>How much gas there is at each speed. Click one to see it alone.</summary>
    void SpeedBars(Rect rect, GalaxySeen seen, int speed)
    {
        Widgets.DrawBoxSolid(rect, Back);
        Frame(rect);
        Caption(rect, "PhobosRadioTelescopeUi_BySpeed".Translate());
        float most = 1e-6f;
        foreach (float here in seen.BySpeed) most = Mathf.Max(most, here);
        float wide = (rect.width - 8f) / seen.BySpeed.Length, foot = rect.yMax - 6f, tall = rect.height - 32f;
        for (int i = 0; i < seen.BySpeed.Length; i++)
        {
            var slot = new Rect(rect.x + 4f + i * wide, rect.y + 22f, wide, rect.height - 24f);
            float high = seen.BySpeed[i] / most * tall;
            bool lit = galaxyView == SkyPainter.GalaxyView.OneSpeed && i == speed;
            Widgets.DrawBoxSolid(new Rect(slot.x + 1f, foot - high, wide - 2f, high), lit ? Color.white : (Color)PixelSheet.Speed(FarGalaxyRule.SpeedOf(i) / 200, 0.85));
            if (lit) Widgets.DrawBoxSolid(new Rect(slot.x + 1f, foot + 1f, wide - 2f, 3f), Ink);
            if (Widgets.ButtonInvisible(slot, doMouseoverSound: false)) (galaxyView, galaxySpeed) = (SkyPainter.GalaxyView.OneSpeed, i);
        }
    }

    /// <summary>How fast it turns from the middle out, and how fast it would if the stars were all there is.</summary>
    static void Turning(Rect rect, FarGalaxy galaxy)
    {
        Widgets.DrawBoxSolid(rect, Back);
        Frame(rect);
        Caption(rect, "PhobosRadioTelescopeUi_TurningCaption".Translate());
        TooltipHandler.TipRegion(rect, "PhobosRadioTelescopeUi_TurningTip".Translate());
        var plot = new Rect(rect.x + 8f, rect.y + 24f, rect.width - 16f, rect.height - 44f);
        float most = (float)galaxy.SpinKms * 1.12f;
        for (int line = 0; line < 2; line++)
        {
            Vector2 last = default;
            for (int i = 0; i <= 40; i++)
            {
                double share = i / 40.0, speed = line == 0 ? FarGalaxyRule.StarsOnlyAt(galaxy, share) : FarGalaxyRule.SpinAt(galaxy, share);
                var next = new Vector2(plot.x + (float)share * plot.width, plot.yMax - (float)speed / most * plot.height);
                // The one that is not so is broken.
                if (i > 0 && (line == 1 || i % 3 != 0)) Widgets.DrawLine(last, next, line == 1 ? Ink : Soft, line == 1 ? 2f : 1f);
                last = next;
            }
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.LowerLeft, Ink)) Widgets.Label(rect.ContractedBy(8f, 2f), "PhobosRadioTelescopeUi_TurningHeard".Translate());
        using (new TextBlock(GameFont.Tiny, TextAnchor.LowerRight, Soft)) Widgets.Label(rect.ContractedBy(8f, 2f), "PhobosRadioTelescopeUi_TurningStars".Translate());
    }

    void GalaxySide(Rect rect)
    {
        if (GalaxyNow() is not { } galaxy)
        {
            float top = KitRows.SectionBar(0f, rect.width, null, "PhobosRadioTelescopeUi_TabGalaxy".Translate());
            Say(ref top, rect.width, "PhobosRadioTelescopeUi_GalaxyNoneSide".Translate(), Soft);
            return;
        }
        float y = KitRows.SectionBar(0f, rect.width, null, TelescopeSky.GalaxyText(galaxy.Number).CapitalizeFirst());
        if (TelescopeFinds.Has(TelescopeFindKind.Galaxy, galaxy.Number))
        {
            Row(ref y, rect.width, "PhobosRadioTelescopeUi_GalaxyFar".Translate(), "PhobosRadioTelescopeUi_MillionLightYears".Translate(galaxy.MillionLightYears.ToString("0.#").Named("FAR")).Resolve());
            Row(ref y, rect.width, "PhobosRadioTelescopeUi_GalaxySpin".Translate(), SkyKms(galaxy.SpinKms));
            Row(ref y, rect.width, "PhobosRadioTelescopeUi_GalaxyAway".Translate(), SkyKms(galaxy.AwayKms));
            bool arms = TelescopeFinds.Has(TelescopeFindKind.Arms, galaxy.Number);
            Row(ref y, rect.width, "PhobosRadioTelescopeUi_GalaxyArms".Translate(), arms ? galaxy.Arms.ToString() : "?", tip: arms ? null : "PhobosRadioTelescopeUi_GalaxyArmsTip".Translate().Resolve());
            y += 6f;
            float wide = (rect.width - 16f) / 3f;
            void View(int at, SkyPainter.GalaxyView view, string label, string tip)
            {
                if (KitRows.Toggle(new Rect(4f + at * (wide + 4f), y, wide, 26f), label, galaxyView == view, tip)) galaxyView = view;
            }
            View(0, SkyPainter.GalaxyView.OneSpeed, "PhobosRadioTelescopeUi_ViewOne".Translate(), "PhobosRadioTelescopeUi_ViewOneTip".Translate());
            View(1, SkyPainter.GalaxyView.TowardAndAway, "PhobosRadioTelescopeUi_ViewTurning".Translate(), "PhobosRadioTelescopeUi_ViewTurningTip".Translate());
            View(2, SkyPainter.GalaxyView.All, "PhobosRadioTelescopeUi_ViewAll".Translate(), "PhobosRadioTelescopeUi_ViewAllTip".Translate());
            y += 32f;
            float before = galaxySpeed;
            galaxySpeed = Dial(ref y, rect.width, "PhobosRadioTelescopeUi_DialSpeed".Translate(), SpeedText(FarGalaxyRule.SpeedOf(Mathf.RoundToInt(galaxySpeed))), galaxySpeed, 0f, FarGalaxyRule.Speeds - 1, 1f,
                "PhobosRadioTelescopeUi_DialSpeedTip".Translate());
            if (galaxySpeed != before) galaxyView = SkyPainter.GalaxyView.OneSpeed;
        }
        else if (telescope is { } one) UpFacts(ref y, rect.width, one, new SkyJob(TelescopeSubject.Galaxy, galaxy.Number));
        ListenButtons(ref y, rect.width, new SkyJob(TelescopeSubject.Galaxy, galaxy.Number));
    }

    static string SkyKms(double kms) => "PhobosRadioSky_Kms".Translate(kms.ToString("0").Named("SPEED")).Resolve();
}
