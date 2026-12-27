using System.Collections.Generic;
using Phobos.Framework.WorldMap;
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
/// <para>Radio 0.248.0 (slice 18; JAM3, JAM8, JAM9): every net is drawn at its place in its band, pirate and propaganda stations as red peaks
/// on their own band and place (bright in their evening hours), and a band jammer with the spot exciter fitted can jam a spot: S switches the
/// selected jammer between its bands and a spot on the band shown, Shift with left or right moves the spot, Shift with up or down widens or
/// narrows it, and buttons do the same for the mouse.</para>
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
    const float JammerRowHeight = 84f;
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
    /// <summary>The pirate and propaganda stations heard on this map, their band and place, and whether they are on the air now (Radio 0.248.0).</summary>
    readonly List<(BandDef Band, Physics.BandPlace Place, bool OnAir, int Hops)> pirates = new();
    const float SpotButtonsHeight = 24f;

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
        // Radio 0.248.0 (JAM3): Shift moves and widens the selected jammer's spot.
        if (e.shift && jammers.Count > 0 && e.keyCode is KeyCode.LeftArrow or KeyCode.RightArrow or KeyCode.UpArrow or KeyCode.DownArrow)
        {
            CompJammer chosen = jammers[selectedJammer];
            refusal = e.keyCode switch
            {
                KeyCode.LeftArrow => Jammers.MoveSpot(chosen, -1),
                KeyCode.RightArrow => Jammers.MoveSpot(chosen, 1),
                KeyCode.UpArrow => Jammers.WidenSpot(chosen, 1),
                _ => Jammers.WidenSpot(chosen, -1),
            };
            e.Use();
            panelsAt = -99f;
            return;
        }
        switch (e.keyCode)
        {
            case KeyCode.S:
                if (jammers.Count > 0) refusal = Jammers.ToggleSpot(jammers[selectedJammer], bands[band]);
                break;
            // Radio 0.263.0 (JAM4): F switches the selected jammer to follow, or back.
            case KeyCode.F:
                if (jammers.Count > 0) refusal = Jammers.ToggleFollow(jammers[selectedJammer]);
                break;
            // Radio 0.325.0 (JAM10, JAM6): O over-prints; Q and E turn an aimed beam.
            case KeyCode.O:
                if (jammers.Count > 0) refusal = Jammers.ToggleOverPrint(jammers[selectedJammer]);
                break;
            case KeyCode.Q:
                if (jammers.Count > 0) refusal = Jammers.TurnBeam(jammers[selectedJammer], -1);
                break;
            case KeyCode.E:
                if (jammers.Count > 0) refusal = Jammers.TurnBeam(jammers[selectedJammer], 1);
                break;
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
                panel.Peaks.Add(new KitPeak((float)BandPlaces.Of(station).Fraction, keyed ? 0.85f : 0.4f, KitColours.Good));
            }
            foreach (DrownedTown town in towns)
                if (town.Bands.Contains(b)) panel.Peaks.Add(new KitPeak((float)BandPlaces.OfTown(town.Town).Fraction, 0.6f, KitColours.Caution));
            foreach ((BandDef pirateBand, Physics.BandPlace place, bool onAir, int hops) in pirates)
                if (pirateBand == b) panel.Peaks.Add(new KitPeak(Across(place, hops), onAir ? 0.8f : 0.3f, KitColours.Bad));
            foreach (CompJammer jammer in jammers)
            {
                if (!Jammers.Covered(jammer).Contains(b)) continue;
                (float from, float to) = Across(jammer, b);
                panel.Bars.Add(jammer.Live ? new KitBar(from, to, KitColours.Bad, Jammers.Density(jammer)) : new KitBar(from, to, KitColours.Dim, 0f));
            }
        }
    }

    void RefreshDrowned(IReadOnlyList<CompJammer> jammers, float now)
    {
        drownedAt = now;
        towns = GameComponent_PhobosJammedAllies.Drowned(jammers);
        ours.Clear();
        foreach (CompRadio station in RadioNet.For(map).Stations)
        {
            Physics.BandPlace place = BandPlaces.Of(station);
            foreach (BandDef b in station.Bands)
            {
                if (b.Microwave) continue;
                double raise = Jammers.FloorRaiseDb(map, station.parent.Position, b, place);
                if (raise >= 1.0) ours.Add((station.parent.LabelShort, b, raise));
            }
        }
        ours.SortByDescending(static x => x.Raise);
        // Radio 0.248.0 (JAM9): the pirate and propaganda stations this home hears, every two seconds with the list.
        pirates.Clear();
        if (RadioPropaganda.On && WorldPlaces.PlayersPlace(map))
        {
            RadioRulesDef rules = RadioRulesDef.Current;
            bool onAir = RadioPropaganda.OnAirHours(map, rules);
            foreach (RadioPropaganda.Station station in RadioPropaganda.StationsFor(map, rules))
                if (RadioPropaganda.AirOf(station, map, rules) is ({ } pirateBand, var place))
                    pirates.Add((pirateBand, place, onAir, place.Known ? -1 : station.Faction.loadID));
        }
    }

    /// <summary>
    /// Where a pirate station stands across its band's panel: its place, or for a hopper not ridden (Radio 0.328.0, EW23) a place drawn afresh each
    /// game second from its faction, so its peak jumps about and the waterfall shows the staircase of its hops. A picture, not its real hops.
    /// </summary>
    static float Across(Physics.BandPlace place, int hops) => hops < 0 ? (float)place.Fraction
        : (uint)Gen.HashCombineInt(hops, Find.TickManager.TicksGame / 60) % 1000u / 1000f;

    /// <summary>Where a jammer's noise lies across a band's panel, from 0 to 1: all of it, or a spot's slice (Radio 0.248.0).</summary>
    static (float From, float To) Across(CompJammer jammer, BandDef b)
    {
        if (!jammer.Spot) return (0f, 1f);
        (double low, double high) = Jammers.SliceOf(jammer);
        float width = b.highMHz - b.lowMHz;
        float from = Mathf.Clamp01((float)(low - b.lowMHz) / width), to = Mathf.Clamp01((float)(high - b.lowMHz) / width);
        // A slice narrower than a pixel or two is still drawn, as a thin line.
        return to - from < 0.006f ? (Mathf.Max(0f, (from + to) / 2f - 0.003f), Mathf.Min(1f, (from + to) / 2f + 0.003f)) : (from, to);
    }

    void PushRow(BandDef shown, IReadOnlyList<CompJammer> jammers)
    {
        if (row.Length != fall.Bins) row = new float[fall.Bins];
        float sheet = 0f;
        foreach (CompJammer jammer in jammers)
            if (jammer.Live && !jammer.Spot && Jammers.Covered(jammer).Contains(shown)) sheet = Mathf.Max(sheet, 0.3f + 0.55f * Jammers.Density(jammer));
        for (int i = 0; i < row.Length; i++) row[i] = (float)grain.NextDouble() * 0.14f + (sheet > 0f ? sheet - 0.08f + (float)grain.NextDouble() * 0.16f : 0f);
        // Radio 0.248.0 (JAM3): a spot is a bright strip of its own width, at its place.
        foreach (CompJammer jammer in jammers)
        {
            if (!jammer.Live || !jammer.Spot || jammer.SpotBand != shown) continue;
            (float from, float to) = Across(jammer, shown);
            float bright = 0.45f + 0.5f * Jammers.Density(jammer);
            for (int i = Mathf.FloorToInt(from * (row.Length - 1)); i <= Mathf.CeilToInt(to * (row.Length - 1)); i++)
                row[i] = Mathf.Max(row[i], bright - 0.06f + (float)grain.NextDouble() * 0.12f);
        }
        RadioNet net = RadioNet.For(map);
        foreach (CompRadio station in net.Stations)
        {
            if (!station.Bands.Contains(shown) || !net.StationKeyed(station.parent)) continue;
            Streak((float)BandPlaces.Of(station).Fraction, 0.82f);
        }
        foreach ((BandDef pirateBand, Physics.BandPlace place, bool onAir, int hops) in pirates)
            if (onAir && pirateBand == shown) Streak(Across(place, hops), 0.7f);
        fall.Push(row);

        void Streak(float across, float strength)
        {
            int at = Mathf.RoundToInt(across * (row.Length - 1));
            for (int i = Mathf.Max(0, at - 1); i <= Mathf.Min(row.Length - 1, at + 1); i++) row[i] = Mathf.Max(row[i], strength);
        }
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
            Widgets.Label(new Rect(line.x + 6f, line.y + 2f, line.width - 220f, 24f), jammer.parent.LabelCap.Truncate(line.width - 220f));
        (string state, Color colour) = !jammer.HasPower ? ("PhobosJammer_PillNoPower".Translate().Resolve(), KitColours.Bad)
            : jammer.Live && jammer.Hot ? ("PhobosJammer_PillHot".Translate().Resolve(), KitColours.Caution)
            : jammer.Live ? ("PhobosJammer_PillSending".Translate().Resolve(), KitColours.Bad)
            : ("PhobosJammer_PillStandby".Translate().Resolve(), KitColours.Dim);
        float x = line.x + 6f;
        x += KitRows.Pill(x, line.y + 26f, state, colour) + 6f;
        string covers = jammer.Spot ? Jammers.SpotText(jammer) : jammer.Props.picksBands
            ? jammer.Bands.Count == 0 ? "PhobosJammer_NoBandsShort".Translate().Resolve() : Jammers.BandNames(jammer.Bands)
            : "PhobosJammer_EveryBand".Translate().Resolve();
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, KitColours.Quiet))
            Widgets.Label(new Rect(x, line.y + 26f, line.width - 200f - (x - line.x), 18f), covers.Truncate(line.width - 200f - (x - line.x)));
        KitRows.ThinBar(new Rect(line.x + 6f, line.yMax - 8f, line.width - 200f, 4f), jammer.Heat, jammer.Heat > 0.8f ? KitColours.Bad : jammer.Heat > 0.5f ? KitColours.Caution : KitColours.Good);
        TooltipHandler.TipRegion(new Rect(line.x, line.y, line.width - 190f, line.height), Jammers.InspectText(jammer, withHeat: true));

        var send = new Rect(line.xMax - 184f, line.y + 4f, 88f, 24f);
        if (KitButtons.Act(send, jammer.Sending ? "PhobosJammer_ToStandby".Translate() : "PhobosJammer_ToSend".Translate(), null))
            Jammers.SetSending(jammer, !jammer.Sending);
        var pick = new Rect(line.xMax - 92f, line.y + 4f, 88f, 24f);
        bool covered = jammer.Bands.Contains(shown);
        string? cannot = !jammer.Props.picksBands ? "PhobosJammer_CoversAll".Translate().Resolve()
            : !covered && jammer.Bands.Count >= jammer.Props.mostBands ? "PhobosJammer_MostBands".Translate(jammer.Props.mostBands.Named("COUNT")).Resolve() : null;
        if (KitButtons.Act(pick, covered ? "PhobosJammer_Free".Translate(shown.ShortLabel.Named("BAND")) : "PhobosJammer_Jam".Translate(shown.ShortLabel.Named("BAND")), cannot))
            ToggleBand(jammer, shown);
        if (jammer.Props.picksBands) DrawSpotButtons(new Rect(line.xMax - 184f, line.y + 32f, 180f, SpotButtonsHeight), jammer, shown);
        if (jammer.Aimed) DrawRose(new Rect(line.xMax - 214f, line.y + 4f, 24f, 24f), jammer);
    }

    /// <summary>Radio 0.325.0 (JAM6): the bearing rose, a ring with the beam's line, drawn only for an aimed jammer while the console is open.</summary>
    static void DrawRose(Rect rect, CompJammer jammer)
    {
        Vector2 centre = rect.center;
        float radius = rect.width / 2f;
        Widgets.DrawBoxSolid(rect, KitColours.Dim * new Color(1f, 1f, 1f, 0.25f));
        double radians = jammer.BeamBearing * System.Math.PI / 180.0;
        var tip = new Vector2(centre.x + radius * (float)System.Math.Sin(radians), centre.y - radius * (float)System.Math.Cos(radians));
        Widgets.DrawLine(centre, tip, jammer.Live ? KitColours.Bad : KitColours.Quiet, 2f);
        TooltipHandler.TipRegion(rect, Jammers.BearingText(jammer.BeamBearing));
    }

    /// <summary>Radio 0.248.0 (JAM3): the spot's buttons, for the mouse: switch to a spot or back, move it, widen or narrow it.</summary>
    void DrawSpotButtons(Rect rect, CompJammer jammer, BandDef shown)
    {
        string? noExciter = jammer.SpotFitted ? null : "PhobosJammer_SpotNeedsExciter".Translate().Resolve();
        var toggle = new Rect(rect.x, rect.y, 88f, rect.height);
        if (KitButtons.Act(toggle, jammer.Spot ? "PhobosJammer_SpotOff".Translate() : "PhobosJammer_SpotOn".Translate(shown.ShortLabel.Named("BAND")), jammer.Spot ? null : noExciter))
        {
            refusal = Jammers.ToggleSpot(jammer, shown);
            panelsAt = -99f;
        }
        string? noSpot = jammer.Spot ? null : noExciter ?? "PhobosJammer_NoSpot".Translate().Resolve();
        float x = rect.x + 92f;
        const float small = 20f;
        if (KitButtons.Act(new Rect(x, rect.y, small, rect.height), "PhobosJammer_SpotLower".Translate(), noSpot, "PhobosJammer_SpotLowerTip".Translate())) Spot(Jammers.MoveSpot(jammer, -1));
        if (KitButtons.Act(new Rect(x + small + 2f, rect.y, small, rect.height), "PhobosJammer_SpotHigher".Translate(), noSpot, "PhobosJammer_SpotHigherTip".Translate())) Spot(Jammers.MoveSpot(jammer, 1));
        if (KitButtons.Act(new Rect(x + 2f * (small + 2f), rect.y, small, rect.height), "PhobosJammer_SpotNarrower".Translate(), noSpot, "PhobosJammer_SpotNarrowerTip".Translate())) Spot(Jammers.WidenSpot(jammer, -1));
        if (KitButtons.Act(new Rect(x + 3f * (small + 2f), rect.y, small, rect.height), "PhobosJammer_SpotWider".Translate(), noSpot, "PhobosJammer_SpotWiderTip".Translate())) Spot(Jammers.WidenSpot(jammer, 1));

        // Radio 0.263.0 (JAM4): follow, left of the spot's buttons.
        string? noFollow = jammer.Following ? null : noExciter ?? (jammer.FollowerFitted ? null : "PhobosJammer_FollowNeedsReceiver".Translate().Resolve());
        if (KitButtons.Act(new Rect(rect.x - 92f, rect.y, 88f, rect.height), jammer.Following ? "PhobosJammer_FollowOff".Translate() : "PhobosJammer_FollowOn".Translate(),
            noFollow, "PhobosJammer_FollowTip".Translate()))
            Spot(Jammers.ToggleFollow(jammer));

        void Spot(string? why)
        {
            refusal = why;
            panelsAt = -99f;
        }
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
