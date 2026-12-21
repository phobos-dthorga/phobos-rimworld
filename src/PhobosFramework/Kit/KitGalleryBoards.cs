using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// The gallery's samples of the pieces for a board of machines (LC32 to LC36 in docs/development/launch-control.md, Framework 0.843.0). Each
/// uses only the kit's public calls, so a modder can copy one. The machines and their figures are made up. In a running game the sample times
/// count in its own ticks, and start again when they have run out; at the main menu, where no time passes, they stand still.
/// </summary>
static class KitGalleryBoards
{
    public const float BoardHeight = 2f * (KitRows.SectionHeight + 4f) + 3f * KitPadTile.Height + KitTiles.Gap + 10f;
    public const float LampsHeight = 5f * KitLamps.LineHeight + 14f;
    public const float LanesHeight = KitTimeLanes.HeadHeight + 3f * KitTimeLanes.LaneHeight + 8f + KitViews.Height;
    public const float CountdownHeight = KitCountdown.LargeHeight + 4f * KitCountdown.LineHeight;
    public const float EdgeHeight = 180f;

    /// <summary>How long the samples run before they start again.</summary>
    const int SampleTicks = 6 * GenDate.TicksPerHour;

    static int start = -1;

    /// <summary>The tick the samples count from: when one was first drawn, or drawn again after they ran out.</summary>
    static int Start
    {
        get
        {
            int now = KitCountdown.NowTick;
            if (start < 0 || now < start || now > start + SampleTicks) start = now;
            return start;
        }
    }

    // ---- The lamps ----

    static List<KitLamp> SampleLamps(KitLampState weather, KitLampState fuel) => new()
    {
        new("PhobosKit_SampleLampLoaded".Translate(), KitLampState.Good),
        new("PhobosKit_SampleLampFuel".Translate(), fuel, fuel == KitLampState.Good ? null : (string)"PhobosKit_SampleLampFuelWhy".Translate()),
        new("PhobosKit_SampleLampPower".Translate(), KitLampState.Good),
        new("PhobosKit_SampleLampRoof".Translate(), KitLampState.Good),
        new("PhobosKit_SampleLampWeather".Translate(), weather, weather == KitLampState.Good ? null : (string)"PhobosKit_SampleLampWeatherWhy".Translate()),
        new("PhobosKit_SampleLampTrack".Translate(), KitLampState.NotModelled),
    };

    static List<KitLamp>? lampSample;

    public static void Lamps(Rect rect)
    {
        lampSample ??= SampleLamps(KitLampState.Waiting, KitLampState.Bad);
        float used = KitLamps.Row(new Rect(rect.x, rect.y, rect.width, rect.height), lampSample);
        KitLamps.Row(new Rect(rect.x, rect.y + used + 14f, 200f, rect.height), lampSample);
    }

    // ---- The board ----

    static readonly KitScroll boardScroll = new();
    static KitBoardPlace? chosen = new KitBoardPlace(0, 0);
    static List<KitBoardGroup>? board;
    static int boardStart = -1;

    public static void Board(Rect rect)
    {
        if (board == null || boardStart != Start) board = MakeBoard(boardStart = Start);
        KitBoardEvent did = KitBoard.Draw(rect, board, boardScroll, chosen);
        // A real screen would also jump to the machine on KitBoardAct.Jump.
        if (did.Act == KitBoardAct.Selected) chosen = did.Place;
    }

    static List<KitBoardGroup> MakeBoard(int from) => new()
    {
        new("PhobosKit_SampleBoardHome".Translate(), new[]
        {
            new KitPadTile("PhobosKit_SamplePad".Translate(1.Named("NUMBER")), Lamps: SampleLamps(KitLampState.Good, KitLampState.Good).GetRange(0, 5),
                Meters: new[] { Fuel(0.9f, KitColours.Good) }, Foot: "PhobosKit_SamplePadServes".Translate()) { Countdown = new KitCountdown(from + 3 * GenDate.TicksPerHour) },
            new KitPadTile("PhobosKit_SamplePad".Translate(2.Named("NUMBER")), Lamps: SampleLamps(KitLampState.Good, KitLampState.Bad),
                Meters: new[] { Fuel(0.2f, KitColours.Bad) }, Foot: "PhobosKit_SamplePadIdle".Translate()),
        }),
        new("PhobosKit_SampleBoardRoad".Translate(), new[]
        {
            new KitPadTile("PhobosKit_SampleTruck".Translate(), Lamps: SampleLamps(KitLampState.Good, KitLampState.Good).GetRange(0, 3),
                Meters: new[] { Fuel(0.6f, KitColours.Good), new KitTileMeter("PhobosKit_SampleMeterPart".Translate(), 0.45f, KitColours.Caution) },
                Pills: new KitTilePill[] { new("PhobosKit_SamplePillCrew".Translate(), KitColours.Quiet) }, Foot: "PhobosKit_SampleTruckDoes".Translate()),
            new KitPadTile("PhobosKit_SampleTrailer".Translate(), Lamps: SampleLamps(KitLampState.Good, KitLampState.Good).GetRange(0, 1),
                Pills: new KitTilePill[] { new("PhobosKit_SamplePillPulled".Translate(), KitColours.Quiet) }) { Companion = true },
            new KitPadTile("PhobosKit_SampleLost".Translate(), Foot: "PhobosKit_SampleLostWhere".Translate()) { Dimmed = true },
        }),
    };

    static KitTileMeter Fuel(float share, Color colour) => new("PhobosKit_SampleLampFuel".Translate(), share, colour);

    // ---- The lanes ----

    static readonly KitScroll lanesScroll = new();
    static List<KitLane>? lanes;
    static int lanesStart = -1, lanesDays = 1;

    public static void Lanes(Rect rect)
    {
        if (lanes == null || lanesStart != Start) lanes = MakeLanes(lanesStart = Start);
        float height = KitTimeLanes.HeightOf(lanes.Count);
        KitTimeLanes.Draw(new Rect(rect.x, rect.y, rect.width, height), lanes, lanesStart, lanesDays * GenDate.TicksPerDay, lanesScroll);
        KitTimeLanes.SpanChoice(new Rect(rect.x, rect.y + height + 8f, rect.width, KitViews.Height), ref lanesDays);
    }

    static List<KitLane> MakeLanes(int from)
    {
        int At(float hours) => from + (int)(hours * GenDate.TicksPerHour);
        return new()
        {
            new("PhobosKit_SampleLaneMissions".Translate(), Marks: new KitTimeMark[]
            {
                new(At(3f), Color.white, "PhobosKit_SampleLaneMission".Translate(), At(8f)),
                new(At(20f), Color.white, "PhobosKit_SampleLaneMission".Translate()),
            }),
            new("PhobosKit_SampleLaneHolds".Translate(), Holds: new KitTimeHold[] { new(At(9f), At(15f), "PhobosKit_SampleHold".Translate()) }),
            new("PhobosKit_SampleLaneCover".Translate(), Spans: new KitTimeStretch[]
            {
                new(At(1f), At(4f), KitColours.Good), new(At(7f), At(10f), KitColours.Good), new(At(17f), At(20f), KitColours.Good), new(At(30f), At(40f), KitColours.Good),
            }),
        };
    }

    // ---- The countdown ----

    public static void Countdown(Rect rect)
    {
        int from = Start;
        string hold = "PhobosKit_SampleHold".Translate();
        var toCome = new KitCountdown(from + 3 * GenDate.TicksPerHour);
        var line = new Rect(rect.x, rect.y, rect.width, KitCountdown.LargeHeight);
        KitCountdown.Draw(line, toCome, large: true);
        line = new Rect(rect.x, line.yMax, rect.width, KitCountdown.LineHeight);
        foreach (KitCountdown each in new[]
                 {
                     toCome,
                     new KitCountdown(from, hold, from),
                     new KitCountdown(from, hold, from, from + 5 * GenDate.TicksPerHour),
                     new KitCountdown(from, hold, from, from, "PhobosKit_SamplePastLimit".Translate()),
                 })
        {
            KitCountdown.Draw(line, each);
            line.y += line.height;
        }
    }

    // ---- The window at the screen's edge, on a screen drawn small ----

    static readonly Color SmallScreen = new(1f, 1f, 1f, 0.05f), SmallKept = new(1f, 1f, 1f, 0.14f), SmallPanel = new(0.36f, 0.72f, 0.36f, 0.35f);

    public static void Edge(Rect rect)
    {
        var screen = new Vector2(1280f, 720f);
        const float clockTop = 560f;
        float scale = rect.height / screen.y;
        Rect Small(float x, float y, float width, float height) => new(rect.x + x * scale, rect.y + y * scale, width * scale, height * scale);

        Widgets.DrawBoxSolid(Small(0f, 0f, screen.x, screen.y), SmallScreen);
        float bar = screen.y - KitEdgePanel.MainBar;
        Rect alerts = Small(screen.x - KitEdgePanel.AlertColumn, 0f, KitEdgePanel.AlertColumn, clockTop);
        Rect clock = Small(screen.x - KitEdgePanel.ClockWidth, clockTop, KitEdgePanel.ClockWidth, bar - clockTop);
        Widgets.DrawBoxSolid(alerts, SmallKept);
        Widgets.DrawBoxSolid(clock, SmallKept);
        Widgets.DrawBoxSolid(Small(0f, bar, screen.x, KitEdgePanel.MainBar), SmallKept);
        Rect at = KitEdgePanel.Place(screen, 420f, KitEdge.Right, clockTop);
        Rect panel = Small(at.x, at.y, at.width, at.height);
        Widgets.DrawBoxSolid(panel, SmallPanel);
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, KitColours.Quiet))
        {
            Widgets.Label(panel, "PhobosKit_SampleEdgePanel".Translate());
            Widgets.Label(alerts, "PhobosKit_SampleEdgeAlerts".Translate());
            Widgets.Label(clock, "PhobosKit_SampleEdgeClock".Translate());
        }
        float right = rect.x + screen.x * scale + 12f;
        KitText.Quiet(new Rect(right, rect.y, rect.xMax - right, rect.height), "PhobosKit_SampleEdgeAbout".Translate());
    }
}
