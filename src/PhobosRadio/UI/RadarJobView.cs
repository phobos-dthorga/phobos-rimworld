using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using System.Linq;
using System.Text;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// An over-the-horizon radar's job as the player gives it (Radio 0.205.0; docs/development/radio-over-the-horizon.md, OH4): a button at the receiver, at a radar console and beside the radar's line on the
/// scope, with what each job gives and what goes unwatched said first. Presentation only: <see cref="RadarJobs"/> and the receiver decide.
/// </summary>
[StaticConstructorOnStartup]
public static class RadarJobView
{
    static readonly Texture2D Air = Get("RadarJobAir"), Bands = Get("RadarJobBands");

    static Texture2D Get(string name) => ContentFinder<Texture2D>.Get("Phobos/Radio/UI/" + name, reportFailure: false) ?? RadioTextures.Signal;

    static Texture2D IconOf(RadarJob job) => job == RadarJob.Bands ? Bands : Air;

    /// <summary>The button at a finished receiver; null elsewhere.</summary>
    public static Gizmo? Button(WorldObject_PhobosRadarSite site)
    {
        if (site.Role != RadarSiteRole.Receiver) return null;
        var command = new Command_Action
        {
            defaultLabel = "PhobosRadarJob_Button".Translate(RadarJobs.Name(site.Job).Named("JOB")),
            defaultDesc = Describe(site),
            icon = IconOf(site.Job),
            action = () => Find.WindowStack.Add(Menu(site)),
        };
        // Radio 0.248.1: before the site is finished, greyed out, saying so (phobos-modkit rules/designs.md, "What is possible stays in view").
        if (!site.Finished) command.Disable("PhobosRadarJob_NotFinished".Translate().Resolve());
        else if (RadarJobs.Refusal(site) is { } why) command.Disable(why);
        return command;
    }

    static string Describe(WorldObject_PhobosRadarSite site) => site.LabelCap + "\n\n" + (RadarJobs.Instead(site) ?? RadarJobs.Tip(RadarJob.Air)) + "\n\n" + "PhobosRadarJob_ButtonDesc".Translate().Resolve();

    static FloatMenu Menu(WorldObject_PhobosRadarSite site) => new(RadarJobs.Choices(site).Select(choice => new FloatMenuOption(
        RadarJobs.IsNow(site, choice) ? "PhobosRadarJob_Already".Translate(RadarJobs.Words(choice).Named("JOB")).Resolve() : RadarJobs.Words(choice),
        RadarJobs.IsNow(site, choice) ? null : () => site.Take(choice.Job, choice.Hours), IconOf(choice.Job), Color.white) { tooltip = RadarJobs.Tip(choice.Job) }).ToList());

    /// <summary>The buttons at a radar console: one for each radar whose picture comes to this home.</summary>
    public static IEnumerable<Gizmo> AtConsole(Map home)
    {
        foreach (OverHorizonPicture picture in MapComponent_PhobosRadar.For(home).OverHorizonPictures)
            if (picture.Reaches && Button(picture.Receiver) is { } button) yield return button;
    }

    /// <summary>A small button to the menu, in a row of the scope or the HF bands tab.</summary>
    public static void Small(Rect rect, WorldObject_PhobosRadarSite site)
    {
        string? why = RadarJobs.Refusal(site);
        if (Widgets.ButtonImage(rect, IconOf(site.Job), why == null ? Color.white : Color.gray, tooltip: why ?? Describe(site)) && why == null) Find.WindowStack.Add(Menu(site));
    }
}

/// <summary>
/// The HF bands as they truly are, on the HF bands tab and the world map (Radio 0.205.0; docs/development/radio-over-the-horizon.md, OH9). Presentation only: <see cref="RadarBands"/> decides.
/// <para>Cost: nothing unless the tab is open or such a receiver is selected on the world map; then one place worked out a frame until all are, and some forty short lines for the map.</para>
/// </summary>
public static class RadarBandsView
{
    const float NameWidth = 176f, RowHeight = 22f;
    static readonly Color Shut = new(0.09f, 0.11f, 0.13f);
    static readonly Color Sky = new(0.45f, 0.75f, 1f);
    static Material? skyLine;

    /// <summary>The page under the forecast: a row for each place whose path the radar knows, a cell for each band. Where a radar comes home but watches the air, a line that says what it could do.</summary>
    public static float Panel(Map home, float width, float y)
    {
        List<WorldObject_PhobosRadarSite> here = MapComponent_PhobosRadar.For(home).OverHorizonPictures.Where(static picture => picture.Reaches).Select(static picture => picture.Receiver).ToList();
        if (here.Count == 0) return y;
        SkyPage? page = RadarBands.Of(home);
        y = KitRows.SectionBar(y + 2f, width, RadioLogIcons.Reach, "PhobosRadarBands_Title".Translate(),
            page == null ? null : "PhobosRadarBands_Count".Translate(page.Places.Count(static place => SkyOpeningRule.Best(place.Openings) >= 0).Named("OPEN"), page.Places.Count.Named("ALL")));
        foreach (WorldObject_PhobosRadarSite radar in here) y = Radar(radar, width, y);
        if (page == null) return y + 4f;
        if (page.Places.Count == 0) return StationPanel.DimLine(width, y, "PhobosRadarBands_None".Translate());
        if (Event.current.type == EventType.Repaint) RadarBands.Work(home, page);

        float cell = (width - NameWidth) / Mathf.Max(1, page.Bands.Count);
        for (int i = 0; i < page.Bands.Count; i++)
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, HfRose.ColorOf(i)))
                Widgets.Label(new Rect(NameWidth + i * cell, y, cell, 18f), page.Bands[i].ShortLabel.Truncate(cell));
        y += 19f;
        for (int row = 0; row < page.Places.Count; row++, y += RowHeight) Place(page, page.Places[row], row, cell, width, y);
        if (page.Done && Seen.Wants("radio.radar-bands-page", null))
            Seen.Note("radio.radar-bands-page", null, home.Parent.LabelCap, null, new[] { new KeyValuePair<string, double>("places", page.Places.Count),
                new KeyValuePair<string, double>("open", page.Places.Count(static place => SkyOpeningRule.Best(place.Openings) >= 0)) });
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, ColoredText.SubtleGrayColor))
        {
            string key = "PhobosRadarBands_Key".Translate(OverHorizonRulesDef.Current.clearChannelDb.ToString("0.#").Named("DB")).Resolve();
            float height = Text.CalcHeight(key, width - 8f);
            Widgets.Label(new Rect(4f, y + 2f, width - 8f, height), key);
            return y + height + 8f;
        }
    }

    /// <summary>One radar's line: what it does now, and the button to its job.</summary>
    static float Radar(WorldObject_PhobosRadarSite radar, float width, float y)
    {
        string text = RadarJobs.Instead(radar) ?? "PhobosRadarBands_WatchesAir".Translate().Resolve();
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Color.white))
        {
            float height = Mathf.Max(28f, Text.CalcHeight(text, width - 52f) + 6f);
            var strip = new Rect(0f, y, width, height);
            Widgets.DrawBoxSolid(strip, new Color(Sky.r, Sky.g, Sky.b, 0.10f));
            KitRows.Edge(strip, Sky);
            Widgets.Label(new Rect(10f, y, width - 52f, height), text);
            RadarJobView.Small(new Rect(width - 32f, y + (height - 26f) / 2f, 26f, 26f), radar);
            return y + height + 4f;
        }
    }

    static void Place(SkyPage page, SkyPlace place, int row, float cell, float width, float y)
    {
        var line = new Rect(0f, y, width, RowHeight);
        if (row % 2 == 1) Widgets.DrawAltRect(line);
        var name = new Rect(0f, y, NameWidth - 4f, RowHeight);
        Widgets.DrawHighlightIfMouseover(name);
        StationPanel.FactionIcon(place.Place.Faction, new Rect(4f, y + 3f, 16f, 16f));
        string km = "PhobosRadioHf_KmAway".Translate(place.Km.ToString("N0").Named("KM"));
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft))
        {
            float kmWidth = Text.CalcSize(km).x + 4f;
            Widgets.Label(new Rect(24f, y, name.width - 24f - kmWidth, RowHeight), place.Name.Truncate(name.width - 28f - kmWidth));
            GUI.color = ColoredText.SubtleGrayColor;
            Widgets.Label(new Rect(name.xMax - kmWidth, y, kmWidth, RowHeight), km);
            GUI.color = Color.white;
        }
        if (Widgets.ButtonInvisible(name) && !place.Place.Destroyed) CameraJumper.TryJumpAndSelect(place.Place);
        for (int i = 0; i < place.Openings.Count && i < page.Bands.Count; i++)
            Cell(place, page.Bands[i], place.Openings[i], HfRose.ColorOf(i), new Rect(NameWidth + i * cell + 1f, y + 1f, cell - 2f, RowHeight - 2f));
    }

    /// <summary>Filled for speech, outlined for Morse, dark when shut; the number is for how many hours yet, or after a plus in how many it opens.</summary>
    static void Cell(SkyPlace place, BandDef band, SkyOpening opening, Color colour, Rect box)
    {
        Color glow = Color.Lerp(Shut, colour, 0.82f);
        Widgets.DrawBoxSolid(box, opening.Now == HfCarry.Speech ? glow : opening.Now == HfCarry.Morse ? Color.Lerp(Shut, colour, 0.14f) : Shut);
        if (opening.Now == HfCarry.Morse)
        {
            GUI.color = glow;
            Widgets.DrawBox(box);
            GUI.color = Color.white;
        }
        string text = opening.IsOpen ? opening.HoursLeft + (opening.ToTheEnd ? "+" : "") : opening.OpensIn > 0 ? "+" + opening.OpensIn : "–";
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, opening.IsOpen ? Color.white : new Color(1f, 1f, 1f, opening.OpensIn > 0 ? 0.55f : 0.25f)))
            Widgets.Label(box, opening.IsOpen ? "<b>" + text + "</b>" : text);
        if (!Mouse.IsOver(box)) return;
        Widgets.DrawHighlight(box);
        TooltipHandler.TipRegion(box, Tip(place, band, opening));
    }

    static NamedArgument Time(int hours) => (hours * GenDate.TicksPerHour).ToStringTicksToPeriod().Named("TIME");

    static string Tip(SkyPlace place, BandDef band, SkyOpening opening)
    {
        var tip = new StringBuilder("PhobosRadarBands_TipTitle".Translate(band.LabelCap.Named("BAND"), place.Name.Named("PLACE")).Resolve().Colorize(ColoredText.TipSectionTitleColor)).Append('\n');
        if (opening.IsOpen)
        {
            tip.Append((opening.Now == HfCarry.Speech ? "PhobosRadarBands_TipSpeech" : "PhobosRadarBands_TipMorse").Translate().Resolve()).Append(' ');
            tip.Append((opening.ToTheEnd ? "PhobosRadarBands_TipToTheEnd" : "PhobosRadarBands_TipLeft").Translate(Time(opening.HoursLeft)).Resolve());
        }
        else if (opening.OpensIn > 0)
            tip.Append((opening.Then == HfCarry.Speech ? "PhobosRadarBands_TipOpensSpeech" : "PhobosRadarBands_TipOpensMorse").Translate(Time(opening.OpensIn)).Resolve());
        else tip.Append("PhobosRadarBands_TipShut".Translate(Time(OverHorizonRulesDef.Current.bandsHoursAhead)).Resolve());
        return tip.ToString();
    }

    // ---- The world map ----

    /// <summary>For a receiver on this job: the sky it listens to, and from each home it serves a line to every place open now, in the colour of the band to call on.</summary>
    public static void OnWorld(WorldObject_PhobosRadarSite receiver)
    {
        skyLine ??= MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.WorldOverlayTransparent, new Color(Sky.r, Sky.g, Sky.b, 0.7f), 3590);
        var rules = OverHorizonRulesDef.Current;
        WorldComponent_PhobosRadarSiteView.Sector(receiver.Tile, receiver.Facing, rules.nearestKm / 2f, rules.farthestKm / 2f, skyLine);
        int lines = 0;
        foreach (Map home in Find.Maps)
        {
            if (!WorldPlaces.PlayersPlace(home) || home.IsPocketMap || RadarBands.Of(home) is not { } page || !page.By.Contains(receiver)) continue;
            RadarBands.Work(home, page);
            Vector3 from = Find.WorldGrid.GetTileCenter(home.Tile);
            foreach (SkyPlace place in page.Places)
            {
                int best = SkyOpeningRule.Best(place.Openings);
                if (best < 0 || !place.Place.Tile.Valid) continue;
                KitGlobe.Arc(from, Find.WorldGrid.GetTileCenter(place.Place.Tile), HfRose.ColourFor(best), place.Openings[best].Now == HfCarry.Speech ? 1f : 0.6f);
                lines++;
            }
        }
        if (lines > 0 && Seen.Wants("radio.radar-bands-map", null)) Seen.Note("radio.radar-bands-map", null, receiver.LabelCap, null, new[] { new KeyValuePair<string, double>("lines", lines) });
    }
}
