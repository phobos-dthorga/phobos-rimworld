using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Radio.UI;

/// <summary>
/// The over-the-horizon radar's noise as the player sees and sets it (Radio 0.202.0; docs/development/radio-over-the-horizon.md, OH10 and OH11): the switch at its sites, and on the HF bands tab
/// what it spoils, whose it is, and the sound itself, which is drawn as well as heard. Presentation only: <see cref="RadarNoise"/> decides.
/// </summary>
[StaticConstructorOnStartup]
public static class RadarNoiseView
{
    static readonly Texture2D AnyFrequency = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/RadarSiteAnyFrequency", reportFailure: false) ?? RadioTextures.Signal;
    static readonly Texture2D Listen = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/RadarNoiseListen", reportFailure: false) ?? RadioTextures.Signal;
    public static readonly Color Ink = new(1f, 0.62f, 0.25f);
    const int SweepWide = 32, SweepHigh = 24;
    static Texture2D? sweep;

    /// <summary>The switch, at a finished sender and at a receiver that has one; null where there is nothing to switch.</summary>
    public static Gizmo? Switch(WorldObject_PhobosRadarSite site)
    {
        if (!RadarNoise.On || !site.Finished || (site.Role == RadarSiteRole.Sender ? site : OverHorizon.SenderOf(site)) is not { Finished: true } sender) return null;
        var rules = OverHorizonRulesDef.Current;
        return new Command_Toggle
        {
            defaultLabel = "PhobosRadarNoise_Switch".Translate(),
            defaultDesc = "PhobosRadarNoise_SwitchDesc".Translate(rules.politeDb.ToString("0.#").Named("DB"), rules.noiseInViewDb.ToString("0.#").Named("INVIEW"),
                rules.noiseElsewhereDb.ToString("0.#").Named("ELSEWHERE"), rules.noiseNearTiles.ToString("0.#").Named("TILES")),
            icon = AnyFrequency,
            isActive = () => sender.AnyFrequency,
            toggleAction = () =>
            {
                sender.SendOnAny(!sender.AnyFrequency);
                string now = sender.AnyFrequency ? "any" : "clear";
                if (Seen.Wants("radio.radar-any-frequency", null, now)) Seen.Note("radio.radar-any-frequency", null, sender.LabelCap, now);
            },
        };
    }

    /// <summary>Over a band's name: that a radar is heard there, and how far it raises the noise.</summary>
    public static void Mark(Rect name, RadarHeard radar)
    {
        if (radar.Sender == null) return;
        Sweeps(new Rect(name.xMax - 14f, name.y + 2f, 12f, name.height - 4f), 1f, moving: false);
    }

    /// <summary>What a band's tooltip says of it, or nothing.</summary>
    public static string Tip(RadarHeard radar) =>
        radar.Sender == null ? "" : "\n\n" + ("PhobosRadarNoise_Tip".Translate(radar.Db.ToString("0").Named("DB")).Resolve() + " " + RadarNoise.Culprit(radar)).Colorize(Ink);

    /// <summary>Under the board: the bands a radar spoils here now and whose fault it is, with its sound drawn and a button to hear it.</summary>
    public static float Panel(Thing station, IReadOnlyList<HfBoardBand> bands, float width, float y)
    {
        List<HfBoardBand> spoilt = bands.Where(static band => band.Radar.Sender != null).ToList();
        if (spoilt.Count == 0) return y;
        const float Picture = 92f, Button = 30f;
        string text = "PhobosRadarNoise_Panel".Translate(spoilt.Select(static band => "PhobosRadarNoise_PanelBand".Translate(band.Band.ShortLabel.Named("BAND"), band.Radar.Db.ToString("0").Named("DB")).Resolve())
            .ToCommaList(useAnd: true).Named("BANDS")).Resolve();
        foreach (IGrouping<(WorldObject_PhobosRadarSite, RadarSpill), HfBoardBand> by in spoilt.GroupBy(static band => (band.Radar.Sender!, band.Radar.Spill)))
            text += "\n" + RadarNoise.Culprit(by.First().Radar);
        float textWidth = width - Picture - Button - 22f;
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Color.white))
        {
            float height = Mathf.Max(38f, Text.CalcHeight(text, textWidth) + 8f);
            var row = new Rect(0f, y, width, height);
            Widgets.DrawBoxSolid(row, new Color(Ink.r, Ink.g, Ink.b, 0.10f));
            KitRows.Edge(row, Ink);
            Widgets.Label(new Rect(10f, y + 4f, textWidth, height - 6f), text);
            var picture = new Rect(width - Picture - Button - 8f, y + (height - 30f) / 2f, Picture, 30f);
            Widgets.DrawBoxSolid(picture, new Color(0.03f, 0.04f, 0.06f));
            Sweeps(picture, 12f, moving: true);
            TooltipHandler.TipRegion(picture, "PhobosRadarNoise_PictureTip".Translate());
            var button = new Rect(width - Button - 2f, y + (height - Button) / 2f, Button, Button);
            if (Widgets.ButtonImage(button, Listen, tooltip: "PhobosRadarNoise_Listen".Translate()))
            {
                RadioSoundDefOf.PhobosRadio_RadarSweepsListen.PlayOneShotOnCamera();
                if (Seen.Wants("radio.radar-noise-listen", station)) Seen.Note("radio.radar-noise-listen", station);
            }
            if (Seen.Wants("radio.radar-noise-band", null, spoilt[0].Radar.Spill.ToString()))
                Seen.Note("radio.radar-noise-band", null, text, spoilt[0].Radar.Spill.ToString(), new[] { new KeyValuePair<string, double>("db", spoilt[0].Radar.Db) });
            return y + height + 6f;
        }
    }

    /// <summary>The sound as a waterfall has it: one slanting stroke for each sweep, twelve across for a second of it, drifting by slowly while the game runs.</summary>
    static void Sweeps(Rect rect, float strokes, bool moving)
    {
        if (sweep == null)
        {
            sweep = new Texture2D(SweepWide, SweepHigh, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < SweepHigh; y++)
                for (int x = 0; x < SweepWide; x++)
                {
                    // From the top of the band to its foot across most of the stroke's width, then at once back up.
                    float off = Mathf.Abs(x - Mathf.Lerp(SweepWide - 6f, 5f, y / (SweepHigh - 1f)));
                    sweep.SetPixel(x, y, new Color(Ink.r, Ink.g, Ink.b, Mathf.Clamp01(1.5f - off / 2.6f)));
                }
            sweep.Apply(false);
        }
        float drift = moving && !Find.TickManager.Paused ? Time.realtimeSinceStartup * 0.8f % 1f : 0f;
        GUI.DrawTextureWithTexCoords(rect, sweep, new Rect(drift, 0f, strokes, 1f));
    }
}
