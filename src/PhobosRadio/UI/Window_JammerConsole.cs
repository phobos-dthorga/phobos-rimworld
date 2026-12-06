using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Radio.Services;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The jamming console (slice 14 of the 6 Dec 2026 round; JAM12 in docs/development/radio-jammers.md), its first form, built on the UI kit's
/// picture pieces (GAT11): the whole spectrum on one strip, every band a panel, the colony's stations as glowing peaks (bright while they send),
/// allied towns our jammers drown as amber peaks, each jammer's noise as a red bar as bright as its power per hertz, and the floor at the console
/// rising under it; a waterfall of the selected band; the jammers, each switched to send or to standby and (a band jammer) given its bands; and who
/// is drowned, ours and our allies'. <b>It works fully from the keyboard</b> (the owner prefers it): left and right pick a band, up and down a
/// jammer, space jams or frees the band on a band jammer, Enter switches a jammer to send or standby.
/// <para>Presentation only: every change goes to <see cref="Jammers"/>. <b>Cost:</b> nothing while shut. While open: the strip's panels are made
/// again twice a second, the drowned list every two seconds, and the waterfall gets a row four times a second while the game runs; drawing is a
/// few dozen boxes and one picture. Its list of jammers is kept, and filled again only when one is built or taken down (Radio 0.247.1).</para>
/// </summary>
public sealed class Window_JammerConsole : KitPanel
{
    const float RowsPerSecond = 4f;
    const float PanelsEvery = 0.5f;
    const float DrownedEvery = 2f;
    const float WaterfallHeight = 150f;
    const float JammerRowHeight = 58f;
    const float DrownedRowHeight = 26f;
    const float KeysHeight = 22f;
    /// <summary>How many dB of floor raise light one segment of a drowned radio's meter.</summary>
    const float DbPerSegment = 3f;
    const int Segments = 10;

    readonly Thing console;
    readonly Map map;
    readonly KitWaterfall fall = new();
    readonly List<KitSpectrumPanel> panels = new();
    readonly KitScroll jammerScroll = new(), drownedScroll = new();
    readonly System.Random grain = new();
    float[] row = new float[192];
    int band;
    int selectedJammer;
    float panelsAt = -99f, drownedAt = -99f, nextRow;
    List<DrownedTown> towns = new();
    readonly List<(string Station, BandDef Band, double Raise)> ours = new();
    string? refusal;
    readonly List<CompJammer> jammers = new();
    int jammersVersion = -1;

    Window_JammerConsole(Thing console)
    {
        this.console = console;
        map = console.Map;
        preventCameraMotion = true;
        IReadOnlyList<BandDef> all = Jammers.AllBands;
        BandDef? vhf = DefDatabase<BandDef>.GetNamedSilentFail("PhobosRadio_VHF");
        band = vhf == null ? 0 : Mathf.Max(0, all.ToList().IndexOf(vhf));
        if (Seen.Wants("radio.jammer-console", console)) Seen.Note("radio.jammer-console", console, Jammers.CountOn(map) + " jammers");
    }

    /// <summary>Opens the console of this desk, closing any other.</summary>
    public static void Open(Thing console) => KitWindow.Open(new Window_JammerConsole(console));

    protected override string Title => "PhobosJammer_ConsoleTitle".Translate();
    protected override Vector2 WantedSize => new(980f, 720f);

    public override void PostClose()
    {
        base.PostClose();
        fall.Dispose();
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        if (!console.Spawned || console.Map != map)
        {
            Close();
            return;
        }
        IReadOnlyList<BandDef> bands = Jammers.AllBands;
        if (bands.Count == 0) return;
        if (jammersVersion != Jammers.Version)
        {
            jammersVersion = Jammers.Version;
            Jammers.On(map, jammers);
        }
        if (selectedJammer >= jammers.Count) selectedJammer = Mathf.Max(0, jammers.Count - 1);
        Keys(bands, jammers);
        band = Mathf.Clamp(band, 0, bands.Count - 1);
        BandDef shown = bands[band];
        float now = Time.realtimeSinceStartup;
        if (now - drownedAt >= DrownedEvery || now < drownedAt) RefreshDrowned(jammers, now);
        if (now - panelsAt >= PanelsEvery || now < panelsAt) RefreshPanels(bands, jammers, now);

        float y = body.y;
        int clicked = KitSpectrum.Draw(new Rect(body.x, y, body.width, KitSpectrum.Height), panels, band);
        if (clicked >= 0) band = clicked;
        y += KitSpectrum.Height + 6f;

        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Quiet))
            Widgets.Label(new Rect(body.x, y, body.width, 18f), "PhobosJammer_FallLabel".Translate(shown.LabelCap.Named("BAND"),
                shown.lowMHz.ToString("0.###").Named("LOW"), shown.highMHz.ToString("0.###").Named("HIGH")));
        y += 18f;
        if (!Find.TickManager.Paused && now >= nextRow)
        {
            nextRow = now + 1f / RowsPerSecond;
            PushRow(shown, jammers);
        }
        fall.Draw(new Rect(body.x, y, body.width, WaterfallHeight));
        y += WaterfallHeight + 8f;

        float bottom = body.yMax - KeysHeight;
        float half = (body.width - 12f) / 2f;
        // The kit's section bars draw from the left edge of their group, so each column is a group of its own.
        var left = new Rect(body.x, y, half, bottom - y);
        Widgets.BeginGroup(left);
        try
        {
            DrawJammers(left.AtZero(), jammers, shown);
        }
        finally
        {
            Widgets.EndGroup();
        }
        var right = new Rect(body.x + half + 12f, y, half, bottom - y);
        Widgets.BeginGroup(right);
        try
        {
            DrawDrowned(right.AtZero());
        }
        finally
        {
            Widgets.EndGroup();
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, refusal != null ? KitColours.Caution : KitColours.Dim))
            Widgets.Label(new Rect(body.x, bottom, body.width, KeysHeight), refusal ?? "PhobosJammer_Keys".Translate().Resolve());
    }

    // ---- The keyboard ----

    void Keys(IReadOnlyList<BandDef> bands, IReadOnlyList<CompJammer> jammers)
    {
        Event e = Event.current;
        if (e.type != EventType.KeyDown) return;
        switch (e.keyCode)
        {
            case KeyCode.LeftArrow:
                band = (band - 1 + bands.Count) % bands.Count;
                break;
            case KeyCode.RightArrow:
                band = (band + 1) % bands.Count;
                break;
            case KeyCode.UpArrow:
                if (jammers.Count > 0) selectedJammer = (selectedJammer - 1 + jammers.Count) % jammers.Count;
                break;
            case KeyCode.DownArrow:
                if (jammers.Count > 0) selectedJammer = (selectedJammer + 1) % jammers.Count;
                break;
            case KeyCode.Space:
                if (jammers.Count > 0) ToggleBand(jammers[selectedJammer], bands[band]);
                break;
            case KeyCode.Return:
            case KeyCode.KeypadEnter:
                if (jammers.Count > 0) Jammers.SetSending(jammers[selectedJammer], !jammers[selectedJammer].Sending);
                break;
            default:
                return;
        }
        e.Use();
        panelsAt = -99f;
    }

    void ToggleBand(CompJammer jammer, BandDef which)
    {
        refusal = Jammers.ToggleBand(jammer, which);
        panelsAt = -99f;
    }

    // ---- The pictures ----

    void RefreshPanels(IReadOnlyList<BandDef> bands, IReadOnlyList<CompJammer> jammers, float now)
    {
        panelsAt = now;
        while (panels.Count < bands.Count) panels.Add(new KitSpectrumPanel());
        while (panels.Count > bands.Count) panels.RemoveAt(panels.Count - 1);
        RadioNet net = RadioNet.For(map);
        for (int i = 0; i < bands.Count; i++)
        {
            BandDef b = bands[i];
            KitSpectrumPanel panel = panels[i];
            panel.Label = b.ShortLabel;
            panel.Peaks.Clear();
            panel.Bars.Clear();
            double raise = Jammers.FloorRaiseDb(map, console.Position, b);
            panel.Floor = 0.12f + Mathf.Clamp((float)raise / 40f, 0f, 0.7f);
            foreach (CompRadio station in net.Stations)
            {
                if (!station.Bands.Contains(b)) continue;
                bool keyed = net.StationKeyed(station.parent);
                panel.Peaks.Add(new KitPeak(Spot(station.parent.thingIDNumber), keyed ? 0.85f : 0.4f, KitColours.Good));
            }
            foreach (DrownedTown town in towns)
                if (town.Bands.Contains(b)) panel.Peaks.Add(new KitPeak(Spot(town.Town.ID), 0.6f, KitColours.Caution));
            foreach (CompJammer jammer in jammers)
            {
                if (!Jammers.Covered(jammer).Contains(b)) continue;
                panel.Bars.Add(jammer.Live ? new KitBar(0f, 1f, KitColours.Bad, Jammers.Density(jammer)) : new KitBar(0f, 1f, KitColours.Dim, 0f));
            }
        }
    }

    void RefreshDrowned(IReadOnlyList<CompJammer> jammers, float now)
    {
        drownedAt = now;
        towns = GameComponent_PhobosJammedAllies.Drowned(jammers);
        ours.Clear();
        foreach (CompRadio station in RadioNet.For(map).Stations)
        foreach (BandDef b in station.Bands)
        {
            if (b.Microwave) continue;
            double raise = Jammers.FloorRaiseDb(map, station.parent.Position, b);
            if (raise >= 1.0) ours.Add((station.parent.LabelShort, b, raise));
        }
        ours.SortByDescending(static x => x.Raise);
    }

    /// <summary>Where a net is drawn across its band's panel: a fixed spot from its number, until nets have places of their own (JAM8).</summary>
    static float Spot(int id) => 0.1f + 0.8f * Mathf.Repeat(id * 0.6180339f, 1f);

    void PushRow(BandDef shown, IReadOnlyList<CompJammer> jammers)
    {
        if (row.Length != fall.Bins) row = new float[fall.Bins];
        float sheet = 0f;
        foreach (CompJammer jammer in jammers)
            if (jammer.Live && Jammers.Covered(jammer).Contains(shown)) sheet = Mathf.Max(sheet, 0.3f + 0.55f * Jammers.Density(jammer));
        for (int i = 0; i < row.Length; i++) row[i] = (float)grain.NextDouble() * 0.14f + (sheet > 0f ? sheet - 0.08f + (float)grain.NextDouble() * 0.16f : 0f);
        RadioNet net = RadioNet.For(map);
        foreach (CompRadio station in net.Stations)
        {
            if (!station.Bands.Contains(shown) || !net.StationKeyed(station.parent)) continue;
            int at = Mathf.RoundToInt(Spot(station.parent.thingIDNumber) * (row.Length - 1));
            for (int i = Mathf.Max(0, at - 1); i <= Mathf.Min(row.Length - 1, at + 1); i++) row[i] = Mathf.Max(row[i], 0.82f);
        }
        fall.Push(row);
    }

    // ---- The lists ----

    void DrawJammers(Rect rect, IReadOnlyList<CompJammer> jammers, BandDef shown)
    {
        float y = KitRows.SectionBar(rect.y, rect.width, null, "PhobosJammer_Jammers".Translate(), jammers.Count.ToString());
        var list = new Rect(rect.x, y, rect.width, rect.yMax - y);
        if (jammers.Count == 0)
        {
            KitText.Empty(list, "PhobosJammer_NoJammers".Translate());
            return;
        }
        Rect view = jammerScroll.Begin(list);
        float at = 0f;
        for (int i = 0; i < jammers.Count; i++, at += JammerRowHeight)
        {
            if (!jammerScroll.InView(at, JammerRowHeight)) continue;
            CompJammer jammer = jammers[i];
            var line = new Rect(0f, at, view.width, JammerRowHeight - 2f);
            KitRows.Row(line, i, i == selectedJammer);
            if (Widgets.ButtonInvisible(new Rect(line.x, line.y, line.width - 190f, line.height), doMouseoverSound: false)) selectedJammer = i;
            DrawJammer(line, jammer, shown);
        }
        jammerScroll.End(at);
    }

    void DrawJammer(Rect line, CompJammer jammer, BandDef shown)
    {
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, Color.white))
            Widgets.Label(new Rect(line.x + 6f, line.y + 2f, line.width - 200f, 24f), jammer.parent.LabelCap.Truncate(line.width - 200f));
        (string state, Color colour) = jammer.Resting ? ("PhobosJammer_PillResting".Translate().Resolve(), KitColours.Caution)
            : !jammer.HasPower ? ("PhobosJammer_PillNoPower".Translate().Resolve(), KitColours.Bad)
            : jammer.Live ? ("PhobosJammer_PillSending".Translate().Resolve(), KitColours.Bad)
            : ("PhobosJammer_PillStandby".Translate().Resolve(), KitColours.Dim);
        float x = line.x + 6f;
        x += KitRows.Pill(x, line.y + 26f, state, colour) + 6f;
        string covers = jammer.Props.picksBands
            ? jammer.Bands.Count == 0 ? "PhobosJammer_NoBandsShort".Translate().Resolve() : Jammers.BandNames(jammer.Bands)
            : "PhobosJammer_EveryBand".Translate().Resolve();
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, KitColours.Quiet))
            Widgets.Label(new Rect(x, line.y + 26f, line.width - 200f - (x - line.x), 18f), covers.Truncate(line.width - 200f - (x - line.x)));
        KitRows.ThinBar(new Rect(line.x + 6f, line.yMax - 8f, line.width - 200f, 4f), jammer.Heat, jammer.Heat > 0.8f ? KitColours.Bad : jammer.Heat > 0.5f ? KitColours.Caution : KitColours.Good);
        TooltipHandler.TipRegion(new Rect(line.x, line.y, line.width - 190f, line.height), Jammers.InspectText(jammer));

        var send = new Rect(line.xMax - 184f, line.y + 4f, 88f, 24f);
        if (KitButtons.Act(send, jammer.Sending ? "PhobosJammer_ToStandby".Translate() : "PhobosJammer_ToSend".Translate(), null))
            Jammers.SetSending(jammer, !jammer.Sending);
        var pick = new Rect(line.xMax - 92f, line.y + 4f, 88f, 24f);
        bool covered = jammer.Bands.Contains(shown);
        string? cannot = !jammer.Props.picksBands ? "PhobosJammer_CoversAll".Translate().Resolve()
            : !covered && jammer.Bands.Count >= jammer.Props.mostBands ? "PhobosJammer_MostBands".Translate(jammer.Props.mostBands.Named("COUNT")).Resolve() : null;
        if (KitButtons.Act(pick, covered ? "PhobosJammer_Free".Translate(shown.ShortLabel.Named("BAND")) : "PhobosJammer_Jam".Translate(shown.ShortLabel.Named("BAND")), cannot))
            ToggleBand(jammer, shown);
    }

    void DrawDrowned(Rect rect)
    {
        float y = KitRows.SectionBar(rect.y, rect.width, null, "PhobosJammer_Drowned".Translate(), (ours.Count + towns.Count).ToString());
        var list = new Rect(rect.x, y, rect.width, rect.yMax - y);
        if (ours.Count == 0 && towns.Count == 0)
        {
            KitText.Empty(list, "PhobosJammer_NobodyDrowned".Translate());
            return;
        }
        Rect view = drownedScroll.Begin(list);
        float at = 0f;
        int index = 0;
        foreach ((string station, BandDef b, double raise) in ours)
        {
            if (drownedScroll.InView(at, DrownedRowHeight))
            {
                var line = new Rect(0f, at, view.width, DrownedRowHeight - 2f);
                KitRows.Row(line, index);
                KitRows.Edge(line, KitColours.Good);
                using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Color.white))
                    Widgets.Label(new Rect(line.x + 8f, line.y, line.width - 200f, line.height), "PhobosJammer_OurStation".Translate(station.Named("STATION"), b.ShortLabel.Named("BAND")).Resolve().Truncate(line.width - 200f));
                int lit = Mathf.Clamp(Mathf.CeilToInt((float)raise / DbPerSegment), 0, Segments);
                int warn = Mathf.CeilToInt(RadioRulesDef.Current.jammingRaisesFloorDb / DbPerSegment);
                KitRows.SegmentMeter(new Rect(line.xMax - 190f, line.y + 4f, 80f, line.height - 8f), lit, Segments, warn, KitColours.Good, KitColours.Bad, new Color(1f, 1f, 1f, 0.08f));
                bool drowned = Jammers.Drowns(raise);
                KitRows.Pill(new Rect(line.xMax - 100f, line.y + 3f, 96f, line.height - 6f),
                    drowned ? "PhobosJammer_PillDrowned".Translate().Resolve() : "PhobosJammer_PillNoisier".Translate().Resolve(), drowned ? KitColours.Bad : KitColours.Caution);
                // The Plain mode never shows a decibel (docs/development/player-language.md).
                TooltipHandler.TipRegion(line, RadioMod.Settings.displayMode == DisplayMode.Plain
                    ? (drowned ? "PhobosJammer_OurStationTipPlainDrowned".Translate() : "PhobosJammer_OurStationTipPlain".Translate()).Resolve()
                    : "PhobosJammer_OurStationTip".Translate(raise.ToString("0.#").Named("DB")).Resolve());
            }
            at += DrownedRowHeight;
            index++;
        }
        int warnHours = RadioRulesDef.Current.jammerAlliesWarnHours;
        foreach (DrownedTown town in towns)
        {
            if (drownedScroll.InView(at, DrownedRowHeight))
            {
                var line = new Rect(0f, at, view.width, DrownedRowHeight - 2f);
                KitRows.Row(line, index);
                KitRows.Edge(line, KitColours.Caution);
                using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Color.white))
                    Widgets.Label(new Rect(line.x + 8f, line.y, line.width - 112f, line.height),
                        "PhobosJammer_AlliedTown".Translate(town.Town.LabelCap.Named("TOWN"), town.Town.Faction.Name.Named("FACTION"), Jammers.BandNames(town.Bands).Named("BANDS")).Resolve().Truncate(line.width - 112f));
                bool told = town.Hours >= warnHours;
                KitRows.Pill(new Rect(line.xMax - 100f, line.y + 3f, 96f, line.height - 6f),
                    told ? "PhobosJammer_PillOffended".Translate(town.Hours.Named("HOURS")).Resolve() : "PhobosJammer_PillHours".Translate(town.Hours.Named("HOURS")).Resolve(),
                    told ? KitColours.Bad : KitColours.Caution);
                TooltipHandler.TipRegion(line, RadioMod.Settings.alliesResentJamming
                    ? "PhobosJammer_AlliedTownTip".Translate(warnHours.Named("WARN"), RadioRulesDef.Current.jammerAlliesHoursPerGoodwill.Named("EVERY")).Resolve()
                    : "PhobosJammer_AlliedTownTipOff".Translate().Resolve());
            }
            at += DrownedRowHeight;
            index++;
        }
        drownedScroll.End(at);
    }
}
