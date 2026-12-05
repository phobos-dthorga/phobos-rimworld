using System;
using System.Collections.Generic;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A pulsar: its ridge, all its slices added, and its notes one under another. Two dials bring it out of the noise, or the astronomer does. Its beat is a light as well as a sound.
/// </summary>
public partial class Window_Telescope
{
    const float ListWide = 170f;

    int pulsarAt = -1, pulsarFor = -1;
    /// <summary>How far the ridge leans over a whole tape, in turns, and the dispersion that is taken out.</summary>
    float lean, takenOut;
    readonly float[] added = new float[SkyPainter.Places];
    Vector2 pulsarScroll;

    readonly List<int> pulsarList = new();

    Pulsar? PulsarNow()
    {
        pulsarList.Clear();
        foreach (TelescopeFind find in TelescopeFinds.Book)
            if (find.kind == TelescopeFindKind.Pulsar && find.number >= 0 && find.number < TelescopeSky.Pulsars.Count) pulsarList.Add(find.number);
        if (!pulsarList.Contains(pulsarAt)) pulsarAt = pulsarList.Count > 0 ? pulsarList[0] : -1;
        if (pulsarAt < 0) return null;
        Pulsar pulsar = TelescopeSky.Pulsars[pulsarAt];
        if (pulsarFor == pulsarAt) return pulsar;
        // The dials begin off their places, the same way each time.
        pulsarFor = pulsarAt;
        lean = Mathf.Round((pulsar.Number % 2 == 0 ? 1f : -1f) * (1.4f + pulsar.Number % 5 * 0.35f) * 20f) / 20f;
        float wide = SmearRange(pulsar);
        takenOut = Mathf.Clamp((float)pulsar.Dispersion + wide * (pulsar.Number % 3 == 0 ? 0.45f : -0.4f), 0f, 999f);
        Hush();
        return pulsar;
    }

    /// <summary>How much dispersion draws the pulse out to three turns, or a round figure for the slow ones.</summary>
    static float SmearRange(Pulsar pulsar) => Mathf.Min(120f, (float)(3 * pulsar.PeriodMs / PulsarRule.SmearMs(1, PulsarRule.LowMHz, PulsarRule.HighMHz)));

    static double SmearTurns(Pulsar pulsar, float out_) => PulsarRule.SmearMs(pulsar.Dispersion - out_, PulsarRule.LowMHz, PulsarRule.HighMHz) / pulsar.PeriodMs;

    static float StandsOf(Pulsar pulsar) => Mathf.Max(PulsarFigure(pulsar), (float)PulsarRule.Stands(pulsar, TelescopeFinds.Weights[SkySurveyRule.RowOf(pulsar.Direction)]));
    static float PulsarFigure(Pulsar pulsar) => TelescopeFinds.Of(TelescopeFindKind.Pulsar, pulsar.Number)?.figure ?? (float)PulsarRule.Sure;

    void PulsarPicture(Rect rect)
    {
        if (PulsarNow() is not { } pulsar)
        {
            Empty(rect, "PhobosRadioTelescopeUi_PulsarNone".Translate());
            return;
        }
        Pick(new Rect(0f, 0f, ListWide, rect.height), pulsarList, one => one == pulsarAt, PulsarRow, one => pulsarAt = one, ref pulsarScroll);
        float x = ListWide + PictureGap, wide = rect.width - x, low = 104f;
        var ridge = new Rect(x, 0f, wide, rect.height - 2f * (low + PictureGap));
        var sum = new Rect(x, ridge.yMax + PictureGap, wide, low);
        var sweep = new Rect(x, sum.yMax + PictureGap, wide, low);

        double smear = SmearTurns(pulsar, takenOut);
        float stands = StandsOf(pulsar);
        int of = Gen.HashCombineInt(Gen.HashCombineInt(pulsar.Number, lean.GetHashCode()), Gen.HashCombineInt(takenOut.GetHashCode(), stands.GetHashCode()));
        PixelSheet ridgeSheet = Sheet("ridge", 480, 320), sumSheet = Sheet("sum", 480, 76), sweepSheet = Sheet("sweep", 240, 60);
        if (Event.current.type == EventType.Repaint && Changed("ridge", of))
        {
            SkyPainter.Ridge(ridgeSheet, pulsar, stands, lean, smear, added);
            SkyPainter.Added(sumSheet, added, Focused(pulsar) ? SkyPainter.Gold : SkyPainter.Blue, 0.18f * SkyPainter.Slices * AddedPeak(pulsar, stands));
            SkyPainter.Sweep(sweepSheet, pulsar, stands, pulsar.Dispersion - takenOut);
            ridgeSheet.Show();
            sumSheet.Show();
            sweepSheet.Show();
        }
        GUI.DrawTexture(ridge, ridgeSheet.Texture, ScaleMode.StretchToFill);
        GUI.DrawTexture(sum, sumSheet.Texture, ScaleMode.StretchToFill);
        GUI.DrawTexture(sweep, sweepSheet.Texture, ScaleMode.StretchToFill);
        Frame(ridge);
        Frame(sum);
        Frame(sweep);
        Caption(ridge, "PhobosRadioTelescopeUi_RidgeCaption".Translate());
        Caption(sum, "PhobosRadioTelescopeUi_SumCaption".Translate());
        Caption(sweep, "PhobosRadioTelescopeUi_SweepCaption".Translate(), colour: Color.white);
        TooltipHandler.TipRegion(ridge, "PhobosRadioTelescopeUi_RidgeTip".Translate());
        TooltipHandler.TipRegion(sweep, "PhobosRadioTelescopeUi_SweepTip".Translate());
        Lamp(new Rect(ridge.xMax - 92f, ridge.y + 8f, 84f, 84f), pulsar);
    }

    /// <summary>What the added line's peak would be with both dials right, in the ridge's own heights.</summary>
    static float AddedPeak(Pulsar pulsar, float stands)
    {
        double mean = 0;
        for (int i = 0; i < 200; i++) mean += PulsarRule.Pulse(pulsar, i / 200.0) / 200;
        double noise = mean * Math.Sqrt(SkyPainter.Slices * SkyPainter.Places) / (Math.Max(0.5, stands) * Math.Sqrt(pulsar.Width));
        return (float)(1 / Math.Max(1, noise * 4.2));
    }

    bool Focused(Pulsar pulsar) => Mathf.Abs(lean) < 0.06f && Math.Abs(SmearTurns(pulsar, takenOut)) < pulsar.Width * 1.2;

    (string, string, Color) PulsarRow(int number) => (TelescopeSky.PulsarText(number), TelescopeFinds.Timed(number) >= 0.999f ? "●" : TelescopeFinds.Timed(number) > 0f ? "◐" : "○", Ink);

    /// <summary>The beat as a light: so it is there for those who do not hear it.</summary>
    static void Lamp(Rect rect, Pulsar pulsar)
    {
        int slowed = PulsarRule.ShownSlower(pulsar);
        double turn = Time.realtimeSinceStartupAsDouble * 1000 / pulsar.PeriodMs / slowed;
        float bright = Mathf.Clamp01((float)PulsarRule.Pulse(pulsar, turn - Math.Floor(turn)));
        Vector2 middle = rect.center;
        for (int i = 5; i >= 1; i--)
        {
            float size = i * 14f;
            GUI.color = new Color(1f, 0.86f, 0.5f, bright * (0.5f - i * 0.085f) + 0.02f);
            GUI.DrawTexture(new Rect(middle.x - size / 2f, middle.y - size / 2f, size, size), LampDisc, ScaleMode.StretchToFill);
        }
        GUI.color = Color.white;
        TooltipHandler.TipRegion(rect, slowed == 1 ? "PhobosRadioTelescopeUi_LampTip".Translate().Resolve() : "PhobosRadioTelescopeUi_LampSlowedTip".Translate(slowed.Named("TIMES")).Resolve());
    }

    static Texture2D? lampDisc;

    /// <summary>A round spot that fades to its edge.</summary>
    static Texture2D LampDisc
    {
        get
        {
            if (lampDisc != null) return lampDisc;
            const int Size = 48;
            var points = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float r = Mathf.Sqrt((x - 23.5f) * (x - 23.5f) + (y - 23.5f) * (y - 23.5f)) / 24f;
                    points[y * Size + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(1f - r * r)));
                }
            lampDisc = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "PhobosRadioTelescopeLamp" };
            lampDisc.SetPixels32(points);
            lampDisc.Apply(false);
            return lampDisc;
        }
    }

    void PulsarSide(Rect rect)
    {
        if (PulsarNow() is not { } pulsar)
        {
            float top = KitRows.SectionBar(0f, rect.width, null, "PhobosRadioTelescopeUi_TabPulsars".Translate());
            Say(ref top, rect.width, "PhobosRadioTelescopeUi_PulsarNoneSide".Translate(), Soft);
            return;
        }
        float y = KitRows.SectionBar(0f, rect.width, null, TelescopeSky.PulsarText(pulsar.Number));
        Say(ref y, rect.width, "PhobosRadioTelescopeUi_PulsarShort".Translate(TelescopeFinds.BeatText(pulsar).Named("BEAT"), TelescopeFinds.FarText(pulsar.LightYears).Named("FAR")).Resolve());
        // A whole tape of slices: one turn more or less over all of it is a tiny part of the beat.
        double folded = pulsar.PeriodMs * (1 + lean * pulsar.PeriodMs / (TelescopeRulesDef.Current.tapeHours * 3600000.0));
        lean = Dial(ref y, rect.width, "PhobosRadioTelescopeUi_DialFold".Translate(), "PhobosRadioTelescopeUi_Milliseconds".Translate(folded.ToString(pulsar.Fast ? "0.00000000" : "0.00000").Named("MS")).Resolve(),
            lean, -4f, 4f, 0.05f, "PhobosRadioTelescopeUi_DialFoldTip".Translate());
        float range = SmearRange(pulsar), least = Mathf.Max(0f, (float)pulsar.Dispersion - range), most = (float)pulsar.Dispersion + range * 0.8f;
        takenOut = Dial(ref y, rect.width, "PhobosRadioTelescopeUi_DialSmear".Translate(), takenOut.ToString(pulsar.Fast ? "0.00" : "0.0"), takenOut, least, most, Mathf.Max(0.01f, range / 120f),
            "PhobosRadioTelescopeUi_DialSmearTip".Translate());
        if (Button(ref y, rect.width, "PhobosRadioTelescopeUi_Astronomer".Translate(), "PhobosRadioTelescopeUi_AstronomerTip".Translate())) (lean, takenOut) = (0f, (float)pulsar.Dispersion);
        if (Button(ref y, rect.width, (sound == null ? "PhobosRadioTelescopeUi_Hear" : "PhobosRadioTelescopeUi_HearStop").Translate(), "PhobosRadioTelescopeUi_HearTip".Translate()))
        {
            if (sound == null) Beat(pulsar);
            else Hush();
        }
        float timed = TelescopeFinds.Timed(pulsar.Number);
        Say(ref y, rect.width, TelescopeFinds.ClockMade
            ? (TelescopeFinds.ClockRuns ? "PhobosRadioTelescopeUi_ClockRuns" : "PhobosRadioTelescopeUi_ClockStands").Translate().Resolve()
            : "PhobosRadioTelescopeUi_ClockSoFar".Translate(TelescopeFinds.PulsarsTimed.Named("DONE"), TelescopeRulesDef.Current.clockPulsars.Named("ALL")).Resolve(), Soft, GameFont.Tiny);
        if (!TelescopeFinds.ClockMade)
        {
            KitRows.ThinBar(new Rect(4f, y, rect.width - 8f, 5f), timed, Ink);
            TooltipHandler.TipRegion(new Rect(0f, y - 4f, rect.width, 14f), "PhobosRadioTelescopeUi_TimedTip".Translate(timed.ToStringPercent().Named("DONE")));
            y += 12f;
        }
        ListenButtons(ref y, rect.width, new SkyJob(TelescopeSubject.Pulsar, pulsar.Number));
    }

    // ---- Its sound ----

    GameObject? sound;
    AudioClip? clip;

    /// <summary>The pulsar's beat made as sound: a rush of noise in the shape of its pulse, or for a fast one its own note.</summary>
    void Beat(Pulsar pulsar)
    {
        Hush();
        const int Rate = 22050;
        int turns = Math.Max(1, (int)Math.Round(2000 / pulsar.PeriodMs)), length = Math.Max(1, (int)(turns * pulsar.PeriodMs / 1000 * Rate));
        var wave = new float[length];
        for (int i = 0; i < length; i++)
        {
            double turn = i * (double)turns / length;
            float strong = (float)PulsarRule.Pulse(pulsar, turn - Math.Floor(turn));
            wave[i] = Mathf.Clamp(pulsar.Fast ? strong - 0.2f : strong * PixelSheet.Grain(i, pulsar.Number, 77) * 0.4f, -1f, 1f) * 0.5f;
        }
        clip = AudioClip.Create("PhobosRadioPulsar", length, 1, Rate, false);
        clip.SetData(wave, 0);
        // Of this game's own scene, so leaving for the menu with the window open ends it too.
        sound = new GameObject("PhobosRadioPulsar");
        AudioSource source = sound.AddComponent<AudioSource>();
        (source.clip, source.loop, source.spatialBlend, source.volume) = (clip, true, 0f, Prefs.VolumeGame * 0.6f);
        source.Play();
    }

    void Hush()
    {
        if (sound != null) UnityEngine.Object.Destroy(sound);
        if (clip != null) UnityEngine.Object.Destroy(clip);
        (sound, clip) = (null, null);
    }
}
