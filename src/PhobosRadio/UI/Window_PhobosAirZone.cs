using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A home's air defence zone (Radio 0.483.0; docs/development/air-zones-and-identification.md, AZ8; the owner: "a strikingly visual UI for the display of all this too ... Make use of the
/// UI Kit wherever you can"). A scope of the zone with its band and a sweep, every flight of the last day placed by bearing and distance and coloured by what it did, beside today's
/// figures, the flight plans filed and the zone's log. Presentation only: declaring is <see cref="AirZones.SetDeclared"/>.
/// <para>Cost: while open, a few dozen lines and blips a frame; the log's rows only where they show.</para>
/// </summary>
public sealed class Window_PhobosAirZone : KitPanel
{
    const float Gap = 10f, RowHeight = 22f, SwitchWidth = 230f, SwitchHeight = 28f;

    /// <summary>How far the scope reaches, in bands: the band's ring sits at half its radius (authored).</summary>
    const double ScopeBands = 2.0;

    /// <summary>How long a flight stays on the scope after it came in (authored).</summary>
    const int ScopeTicks = GenDate.TicksPerDay;

    static readonly Color ScopeFill = new(0.03f, 0.07f, 0.06f), ScopeGrid = new(0.2f, 0.45f, 0.35f, 0.45f), BandRing = new(0.45f, 0.8f, 1f, 0.85f),
        Sweep = new(0.4f, 1f, 0.6f, 0.9f), Home = new(0.9f, 0.95f, 1f);

    readonly CompRadio station;
    readonly KitScroll logScroll = new();

    Window_PhobosAirZone(CompRadio station)
    {
        this.station = station;
        resizeable = true;
    }

    protected override Vector2 WantedSize => new(860f, 580f);

    protected override string? Title => "PhobosAirZone_WindowTitle".Translate((station.parent.Map?.Parent.LabelCap ?? "").Named("HOME")).Resolve();

    /// <summary>The button's picture: the owner's pick of night 35 (try 3525); the radar scope if it is ever missing.</summary>
    static readonly Texture2D AirZoneIcon = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/AirDefenceZone", false) ?? RadarSymbols.ScopeIcon;

    public static Command_Action Button(CompRadio station)
    {
        var button = new Command_Action
        {
            defaultLabel = "PhobosAirZone_Button".Translate(),
            defaultDesc = "PhobosAirZone_ButtonDesc".Translate(),
            icon = AirZoneIcon,
            action = () =>
            {
                Open(new Window_PhobosAirZone(station));
                if (Seen.Wants("radio.air-zone-window", station.parent)) Seen.Note("radio.air-zone-window", station.parent);
            },
        };
        // F5 (fault-read 16 Dec 2026): only declaring needs a guard band. A home whose zone stands must always be able to open the window and lift it.
        if (station.parent.Map is { } map && !AirZones.Declared(map) && AirZones.WhyNot(station) is { } why) button.Disable(why);
        return button;
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        if (!station.parent.Spawned || station.parent.Map is not { } map || WorldComponent_PhobosAirZones.Current is not { } zones)
        {
            Close();
            return;
        }
        bool declared = zones.Declared(map);
        var switchRect = new Rect(body.x, body.y, SwitchWidth, SwitchHeight);
        if (!declared && AirZones.WhyNot(station) is { } why) KitRows.Unusable(switchRect, "PhobosAirZone_Declare".Translate(), why);
        else if (KitRows.Switch(switchRect, (declared ? "PhobosAirZone_Declared" : "PhobosAirZone_Declare").Translate(), declared, "PhobosAirZone_DeclareTip".Translate()))
            AirZones.SetDeclared(station, !declared);
        string watch = (GuardWatch.Keeps(map) ? "PhobosAirZone_WatchKept" : "PhobosAirZone_WatchNone").Translate().Resolve();
        if (zones.Defiant is { } defiant) watch += " " + "PhobosAirZone_DefiesNow".Translate(defiant.Name.Named("FACTION")).Resolve();
        KitText.Quiet(new Rect(switchRect.xMax + Gap, body.y, body.width - SwitchWidth - Gap, SwitchHeight), watch, GameFont.Tiny);

        float top = body.y + SwitchHeight + Gap;
        float side = Mathf.Min(body.height - SwitchHeight - Gap, body.width * 0.45f);
        int now = Find.TickManager.TicksGame;
        Gather(zones, map, now);
        DrawScope(new Rect(body.x, top, side, side), recent, declared, now);
        DrawSide(new Rect(body.x + side + Gap, top, body.width - side - Gap, body.yMax - top), zones, map);
    }

    // F11 (fault-read 16 Dec 2026): what the window lists, gathered again only when the zones change, the home changes, or a few seconds have
    // passed (for the day's window on the scope); until then every list and every tile's words were made again every frame.
    readonly List<AirZoneEntry> recent = new(), log = new();
    readonly List<AirZonePlan> plans = new();
    List<KitTile> tiles = new();
    int gatheredVersion = -1, gatheredMap = -1, gatheredAt = int.MinValue;

    /// <summary>How long the lists stand while nothing changes, in ticks (an agent default: the day's window moves on slowly).</summary>
    const int GatherTicks = 250;

    void Gather(WorldComponent_PhobosAirZones zones, Map map, int now)
    {
        if (zones.Version == gatheredVersion && map.uniqueID == gatheredMap && now >= gatheredAt && now - gatheredAt < GatherTicks) return;
        (gatheredVersion, gatheredMap, gatheredAt) = (zones.Version, map.uniqueID, now);
        recent.Clear();
        log.Clear();
        foreach (AirZoneEntry entry in zones.Log)
        {
            if (entry.map != map.uniqueID) continue;
            log.Add(entry);
            if (now - entry.tick <= ScopeTicks) recent.Add(entry);
        }
        log.Reverse();
        plans.Clear();
        foreach (AirZonePlan plan in zones.Plans)
            if (plan.map == map.uniqueID) plans.Add(plan);
        tiles = new List<KitTile>
        {
            new("PhobosAirZone_TileFlights".Translate(), recent.Count.ToString(), Color.white, "PhobosAirZone_TileFlightsTip".Translate()),
            new("PhobosAirZone_TileCalls".Translate(), recent.Count(static e => e.entry == ZoneEntry.Called).ToString(), KitColours.Good, "PhobosAirZone_TileCallsTip".Translate()),
            new("PhobosAirZone_TileSilent".Translate(), recent.Count(static e => e.entry is ZoneEntry.Silent or ZoneEntry.Unheard).ToString(), KitColours.Caution, "PhobosAirZone_TileSilentTip".Translate()),
            new("PhobosAirZone_TileShot".Translate(), recent.Count(static e => e.fired).ToString(), KitColours.Bad, "PhobosAirZone_TileShotTip".Translate()),
        };
    }

    void DrawScope(Rect rect, List<AirZoneEntry> recent, bool declared, int now)
    {
        Widgets.DrawBoxSolid(rect, ScopeFill);
        Vector2 centre = rect.center;
        float radius = rect.width / 2f - 6f;
        // Grid: north-south and east-west, and rings at each quarter of the reach.
        Widgets.DrawLine(new Vector2(centre.x, centre.y - radius), new Vector2(centre.x, centre.y + radius), ScopeGrid, 1f);
        Widgets.DrawLine(new Vector2(centre.x - radius, centre.y), new Vector2(centre.x + radius, centre.y), ScopeGrid, 1f);
        for (int ring = 1; ring <= 4; ring++) Circle(centre, radius * ring / 4f, ScopeGrid, 1f);
        if (declared) Circle(centre, radius / (float)ScopeBands, BandRing, 2f);
        // The sweep: one turn every four seconds of real time, with a short fading trail (presentation only).
        float turn = Time.realtimeSinceStartup * 90f % 360f;
        for (int i = 0; i < 6; i++)
        {
            Color fade = Sweep;
            fade.a *= 1f - i / 6f;
            Widgets.DrawLine(centre, centre + Along(turn - i * 4f, radius), fade, i == 0 ? 2f : 1f);
        }
        Widgets.DrawBoxSolid(new Rect(centre.x - 3f, centre.y - 3f, 6f, 6f), Home);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperCenter, KitColours.Quiet))
            Widgets.Label(new Rect(centre.x - 20f, rect.y + 2f, 40f, 18f), "PhobosAirZone_North".Translate());
        double reach = AirZoneRule.BandTiles * ScopeBands;
        foreach (AirZoneEntry entry in recent)
        {
            float at = (float)(Mathf.Min(entry.tiles, (float)reach) / reach) * radius;
            Vector2 spot = centre + Along(entry.bearing, at);
            Color colour = AirZones.ColourOf(entry);
            colour.a = Mathf.Lerp(1f, 0.35f, (now - entry.tick) / (float)ScopeTicks);
            var blip = new Rect(spot.x - 4f, spot.y - 4f, 8f, 8f);
            Widgets.DrawBoxSolid(blip, colour);
            AirZoneEntry kept = entry;
            TooltipHandler.TipRegion(blip.ExpandedBy(3f), new TipSignal(() => Card(kept), kept.flight));
        }
        KitText.Quiet(new Rect(rect.x + 6f, rect.yMax - 20f, rect.width - 12f, 18f),
            "PhobosAirZone_ScopeKey".Translate(AirZoneRule.BandTiles.ToString("0").Named("BAND"), reach.ToString("0").Named("REACH")).Resolve(), GameFont.Tiny);
    }

    void DrawSide(Rect rect, WorldComponent_PhobosAirZones zones, Map map)
    {
        Widgets.BeginGroup(rect);
        try
        {
            float y = KitTiles.Grid(new Rect(0f, 0f, rect.width, KitTiles.Height), tiles, 4) + Gap;

            y = KitRows.SectionBar(y, rect.width, null, "PhobosAirZone_Plans".Translate(), plans.Count.ToString());
            if (plans.Count == 0) y += KitText.Quiet(new Rect(6f, y, rect.width - 12f, RowHeight), "PhobosAirZone_NoPlans".Translate().Resolve(), GameFont.Tiny);
            int now = Find.TickManager.TicksGame;
            foreach (AirZonePlan plan in plans.Take(4))
            {
                var row = new Rect(0f, y, rect.width, RowHeight);
                KitRows.Row(row, 0);
                KitRows.Edge(row, KitColours.Good);
                KitText.Quiet(new Rect(8f, y, rect.width - 12f, RowHeight), "PhobosAirZone_PlanRow".Translate(plan.faction!.Name.Named("FACTION"),
                    (plan.until - now).ToStringTicksToPeriod().Named("LEFT")).Resolve(), GameFont.Tiny);
                y += RowHeight;
            }
            y += Gap;

            y = KitRows.SectionBar(y, rect.width, null, "PhobosAirZone_LogTitle".Translate(), log.Count.ToString());
            var outRect = new Rect(0f, y, rect.width, rect.height - y);
            if (log.Count == 0)
            {
                KitText.Empty(outRect, (zones.Declared(map) ? "PhobosAirZone_LogEmpty" : "PhobosAirZone_LogUndeclared").Translate().Resolve());
                return;
            }
            Rect view = logScroll.Begin(outRect);
            float ly = 0f;
            for (int i = 0; i < log.Count; i++)
            {
                if (logScroll.InView(ly, RowHeight))
                {
                    AirZoneEntry entry = log[i];
                    var row = new Rect(0f, ly, view.width, RowHeight);
                    KitRows.Row(row, i);
                    KitRows.Edge(row, AirZones.ColourOf(entry));
                    KitText.Spread(new Rect(8f, ly + 3f, view.width - 12f, RowHeight - 3f), "PhobosAirZone_LogWho".Translate(entry.label.CapitalizeFirst().Named("CRAFT"),
                        entry.faction.Named("FACTION")).Resolve(), AirZones.Said(entry), (now - entry.tick).ToStringTicksToPeriod(), KitColours.Quiet);
                    // F11: the card's words are made only when the tip shows.
                    TooltipHandler.TipRegion(row, new TipSignal(() => Card(entry), entry.flight));
                }
                ly += RowHeight;
            }
            logScroll.End(ly);
        }
        finally
        {
            Widgets.EndGroup();
        }
    }

    static string Card(AirZoneEntry entry) => "PhobosAirZone_Card".Translate(entry.label.CapitalizeFirst().Named("CRAFT"), entry.faction.Named("FACTION"), AirZones.Said(entry).Named("DID"),
        (Find.TickManager.TicksGame - entry.tick).ToStringTicksToPeriod().Named("AGO")).Resolve();

    /// <summary>A step on the screen this far along a bearing, degrees clockwise from north (the screen's y runs down).</summary>
    static Vector2 Along(float bearing, float length) => new(Mathf.Sin(bearing * Mathf.Deg2Rad) * length, -Mathf.Cos(bearing * Mathf.Deg2Rad) * length);

    static void Circle(Vector2 centre, float radius, Color colour, float width)
    {
        const int Steps = 48;
        Vector2 previous = centre + Along(0f, radius);
        for (int i = 1; i <= Steps; i++)
        {
            Vector2 next = centre + Along(i * 360f / Steps, radius);
            Widgets.DrawLine(previous, next, colour, width);
            previous = next;
        }
    }
}
