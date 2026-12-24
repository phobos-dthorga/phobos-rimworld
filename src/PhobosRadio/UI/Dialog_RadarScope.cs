using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Sea;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The radar scope (Radio 0.74.0; docs/development/radar-and-air-defence.md, row RD6): a plan-position picture, north up, a sweep turning
/// once every four seconds of real time, range rings in kilometres, and each contact as a diamond in its identity's colour, brightest just
/// after the sweep passes it. Two scales: the sky around the colony, between world tiles; and over the colony itself, the map. A list of
/// the contacts beside it says what each is. It only reads the colony's radar picture; nothing is worked out here.
/// <para>Radio 0.213.0 (docs/development/history-views.md, HV2; the owner's card, "Trails and rewind"): a fading trail behind each contact, the last 24 hours wound back with a slider or its buttons, and
/// a strip of the last fifteen days below. The world map shows the same moment while this is open.</para>
/// <para>Cost: nothing while closed. Open, it asks the picture for its contacts, which works them out at most every 30 ticks, and the trails with them.</para>
/// </summary>
public class Dialog_RadarScope : KitPanel
{
    private const float LargestScope = 460f, SideWidth = 330f;
    private const float ButtonsHeight = 34f, WindHeight = 28f, StripHeight = 146f, Gap = 8f;

    /// <summary>How much of the past goes by in a second of real time while it plays (authored).</summary>
    private const float PlayTicksPerSecond = GenDate.TicksPerHour;

    private readonly Map map;
    private bool overColony;
    private Vector2 listScroll;
    private readonly List<OtherRadar> others = new();
    private readonly RadarStrip strip;
    private bool playing;
    private float played;

    public static void Open(Map map)
    {
        if (Find.WindowStack.Windows.OfType<Dialog_RadarScope>().FirstOrDefault(w => w.map == map) is { } open)
        {
            Find.WindowStack.Notify_ClickedInsideWindow(open);
            return;
        }
        Find.WindowStack.Add(new Dialog_RadarScope(map));
        if (Seen.Wants("radio.radar-scope")) Seen.Note("radio.radar-scope", null, map.Parent.LabelCap);
    }

    private Dialog_RadarScope(Map map)
    {
        this.map = map;
        strip = new RadarStrip(map);
    }

    /// <summary>All of it, or as much as the screen has room for: the scope itself gives way.</summary>
    protected override Vector2 WantedSize => new(LargestScope + SideWidth, Margin * 2f + KitText.TitleHeight + KitText.TitleGap + ButtonsHeight + LargestScope + Gap + WindHeight + Gap + StripHeight);

    protected override string? Title => Find.Maps.Contains(map) ? "PhobosRadar_ScopeTitle".Translate(map.Parent.LabelCap.Named("COLONY")).Resolve() : null;

    /// <summary>The world map shows now again once nobody looks at the scope.</summary>
    public override void PostClose()
    {
        base.PostClose();
        if (map != null && Find.Maps.Contains(map) && RadarTracks.Of(map) is { } tracks) tracks.Live();
    }

    protected override void DrawBody(Rect inRect, Rect whole)
    {
        if (map == null || !Find.Maps.Contains(map))
        {
            Close();
            return;
        }
        var picture = MapComponent_PhobosRadar.For(map);
        RadarTracks? tracks = RadarTracks.Of(map);
        int? then = overColony ? null : tracks?.Wound;
        float size = Mathf.Min(LargestScope, inRect.height - ButtonsHeight - Gap - WindHeight - Gap - StripHeight);
        Rect buttons = new(inRect.x, inRect.y, size, 28f);
        if (Widgets.ButtonText(buttons.LeftHalf().ContractedBy(2f, 0f), "PhobosRadar_ScaleSky".Translate(), active: overColony)) overColony = false;
        if (Widgets.ButtonText(buttons.RightHalf().ContractedBy(2f, 0f), "PhobosRadar_ScaleColony".Translate(), active: !overColony)) overColony = true;

        List<RadarContact> contacts = overColony ? picture.OverMap() : then is { } past ? tracks!.Then(past) : picture.Contacts();
        float maxKm = overColony ? ColonyRadiusKm() : SkyRadiusKm(picture, contacts, then == null ? 0f : tracks!.FarthestKm);
        Rect scope = new(inRect.x, buttons.yMax + 6f, size, size);
        DrawScope(scope, contacts, maxKm, overColony || tracks == null ? null : tracks.Trails(then ?? Find.TickManager.TicksGame, then == null ? contacts : null), then);

        Rect side = new(scope.xMax + 12f, buttons.y, inRect.width - scope.width - 12f, scope.yMax - buttons.y);
        DrawSide(side, picture, contacts, then);
        if (tracks == null) return;
        Rect wind = new(inRect.x, scope.yMax + Gap, inRect.width, WindHeight);
        if (overColony)
        {
            using (new TextBlock(KitColours.Quiet)) Widgets.Label(wind, "PhobosRadar_WindSkyOnly".Translate());
        }
        else DrawWind(wind, tracks, then);
        if (strip.Draw(new Rect(inRect.x, wind.yMax + Gap, inRect.width, inRect.yMax - wind.yMax - Gap), tracks) is { } clicked) WindTo(tracks, clicked);
    }

    // ---- Winding back ----

    private void WindTo(RadarTracks tracks, int tick)
    {
        playing = false;
        if (!tracks.WindTo(tick))
        {
            Messages.Message("PhobosRadar_WindTooFar".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        overColony = false;
        if (Seen.Wants("radio.radar-rewind")) Seen.Note("radio.radar-rewind", null, Ago(tick));
    }

    private static string Ago(int tick) => (Find.TickManager.TicksGame - tick).ToStringTicksToPeriod(allowSeconds: false);

    /// <summary>An hour back, the slider, an hour on, play, and now.</summary>
    private void DrawWind(Rect row, RadarTracks tracks, int? then)
    {
        const float step = 52f, icon = 28f;
        int now = Find.TickManager.TicksGame, at = then ?? now;
        if (playing && then == null) playing = false;
        if (playing && Event.current.type == EventType.Repaint)
        {
            played += Time.deltaTime * PlayTicksPerSecond;
            at += (int)played;
            tracks.WindTo(at);
            played -= (int)played;
        }
        if (Widgets.ButtonText(new Rect(row.x, row.y, step, row.height), "PhobosRadar_WindBack".Translate())) WindTo(tracks, Mathf.Max(at - GenDate.TicksPerHour, now - RadarTracks.RewindTicks));
        Rect onward = new(row.xMax - step - icon * 2f - 8f, row.y, step, row.height);
        if (Widgets.ButtonText(onward, "PhobosRadar_WindOn".Translate(), active: then != null)) WindTo(tracks, at + GenDate.TicksPerHour);
        Rect play = new(onward.xMax + 4f, row.y, icon, icon), live = new(play.xMax + 4f, row.y, icon, icon);
        TooltipHandler.TipRegion(play, "PhobosRadar_WindPlayTip".Translate());
        if (Widgets.ButtonImage(play, playing ? TexButton.SpeedButtonTextures[0] : TexButton.SpeedButtonTextures[1]))
        {
            // From now there is nothing to play: it begins a day ago.
            if (then == null) WindTo(tracks, now - RadarTracks.RewindTicks);
            playing = !playing;
            played = 0f;
        }
        TooltipHandler.TipRegion(live, "PhobosRadar_WindNowTip".Translate());
        if (Widgets.ButtonImage(live, TexButton.SpeedButtonTextures[3]))
        {
            playing = false;
            tracks.Live();
        }
        Rect slide = new(row.x + step + 6f, row.y, onward.x - row.x - step - 12f, row.height);
        TooltipHandler.TipRegion(slide, "PhobosRadar_WindTip".Translate());
        float hours = (at - now) / (float)GenDate.TicksPerHour, least = -RadarTracks.RewindTicks / (float)GenDate.TicksPerHour;
        float to = Widgets.HorizontalSlider(slide, hours, least, 0f, middleAlignment: false, then is { } tick ? "PhobosRadar_WindAgo".Translate(Ago(tick).Named("TIME")).Resolve() : "PhobosRadar_WindLive".Translate().Resolve(), null, null, 0.1f);
        if (Mathf.Abs(to - hours) < 0.06f) return;
        playing = false;
        if (to > -0.05f) tracks.Live();
        else WindTo(tracks, now + Mathf.RoundToInt(to * GenDate.TicksPerHour));
    }

    /// <summary>The sky scale: the next ring step past the farthest contact, or past what the best radar sees of a fighter.</summary>
    private static float SkyRadiusKm(MapComponent_PhobosRadar picture, List<RadarContact> contacts, float farthestKm)
    {
        float want = Mathf.Max(farthestKm, contacts.Count == 0 ? 0f : (float)(contacts.Max(c => c.RangeMetres) / 1000.0)) * 1.1f;
        foreach (CompRadar radar in picture.Watching())
            if (radar.parent.Map == picture.map) want = Mathf.Max(want, (float)(radar.SeesMetres(5.0, 3000.0) / 1000.0));
        if (picture.OverHorizonPictures.Any(static far => far.Coming)) want = Mathf.Max(want, RadioRulesDef.Current.passiveRadarFarthestMetres / 1000f);
        if (picture.Passive.Count > 0) want = Mathf.Max(want, RadioRulesDef.Current.passiveRadarFarthestMetres / 1000f);
        return RadarPlanDisplay.ScaleKm(want);
    }

    private float ColonyRadiusKm() => Mathf.Max(map.Size.x, map.Size.z) * 0.5f * RadioMod.Settings.metresPerCell / 1000f;

    private void DrawScope(Rect rect, List<RadarContact> contacts, float maxKm, IReadOnlyList<RadarTrail>? trails, int? then)
    {
        // Slice 11 of the 6 Dec 2026 round: the plan display is RadarPlanDisplay's, shared with a vehicle's own scope; the trails and the
        // moment wound back to are this scope's, drawn over its rings.
        RadarContact? clicked = RadarPlanDisplay.Draw(rect, contacts, maxKm, then != null, (centre, radius) =>
        {
            // ACM6 (Radio 0.259.0): chaff over the colony, as the cluttered patch it makes on a radar.
            if (overColony && Event.current.type == EventType.Repaint) DrawChaff(MapComponent_PhobosRadar.For(map).ChaffOverMap(), centre, radius, maxKm);
            // Radio 0.499.0 (SF13): the player's sonar bearings at sea and the places they fix, on the sky's scale.
            if (!overColony && then == null && Event.current.type == EventType.Repaint) DrawSonar(centre, radius, maxKm);
            // Radio 0.443.0: our own missiles in flight over the colony, each with a thin line to its target.
            if (overColony && then == null && Event.current.type == EventType.Repaint) DrawMissiles(centre, radius, maxKm);
            if (trails is { Count: > 0 })
            {
                if (Event.current.type == EventType.Repaint) DrawTrails(trails, centre, radius, maxKm);
                if (Seen.Wants("radio.radar-trails")) Seen.Note("radio.radar-trails", null, map.Parent.LabelCap);
            }
            if (then is { } past)
            {
                // Nothing turns in a picture of the past.
                Text.Font = GameFont.Small;
                GUI.color = RadarSymbols.ColourOf(RadarIdentity.Unknown);
                Widgets.Label(new Rect(rect.x + 8f, rect.yMax - 26f, rect.width - 16f, 24f), LastHeard.DayAndHour(GenDate.TickGameToAbs(past), map.Tile));
                GUI.color = Color.white;
                Text.Font = GameFont.Tiny;
            }
        });
        if (clicked != null) GoTo(clicked);
    }

    /// <summary>Speckles a chaff cloud makes on the scope: how many, and their size in pixels (authored).</summary>
    private const int ChaffSpeckles = 16;
    private const float SpeckleSize = 3f;

    /// <summary>
    /// Each chaff cloud as a patch of flickering speckles, as wide as the cloud (never under a few pixels) and as bright as it is dense
    /// (ACM6). Presentation only.
    /// </summary>
    private static void DrawChaff(List<RadarClutter> clouds, Vector2 centre, float radius, float maxKm)
    {
        if (clouds.Count == 0) return;
        float flicker = Time.realtimeSinceStartup * 7f;
        for (int c = 0; c < clouds.Count; c++)
        {
            RadarClutter cloud = clouds[c];
            Vector2 at = centre + RadarPlanDisplay.Direction(cloud.BearingDegrees) * (Mathf.Min(1f, (float)(cloud.RangeMetres / 1000.0 / maxKm)) * radius);
            float spread = Mathf.Max(4f, (float)(cloud.WidthMetres / 2.0 / 1000.0 / maxKm) * radius);
            for (int i = 0; i < ChaffSpeckles; i++)
            {
                // Spread evenly over the disc by the golden angle, each flickering on its own.
                float angle = i * 137.5f + c * 41f, distance = Mathf.Sqrt((i + 0.5f) / ChaffSpeckles) * spread;
                Vector2 speck = at + RadarPlanDisplay.Direction(angle) * distance;
                float alpha = cloud.Density * (0.35f + 0.35f * Mathf.PerlinNoise(i * 1.7f + c * 3.1f, flicker));
                Widgets.DrawBoxSolid(new Rect(speck.x - SpeckleSize / 2f, speck.y - SpeckleSize / 2f, SpeckleSize, SpeckleSize),
                    new Color(RadarSymbols.Phosphor.r, RadarSymbols.Phosphor.g, RadarSymbols.Phosphor.b, alpha));
            }
        }
    }

    /// <summary>A sonar bearing's lines and a fix's diamond on the scope: their alpha, and the least half-width of a diamond in pixels [authored].</summary>
    private const float BearingAlpha = 0.55f, FixLeast = 4f;

    /// <summary>
    /// The player's sonar bearings at sea and the places they fix (Radio 0.499.0; SF13 of docs/development/submarine-finding-and-depth.md, the owner's
    /// answer to sf-radio-rows: one picture of contacts). Each bearing is a wedge from where it was heard, as wide as its error either way, out to the
    /// scope's rim; each fix a diamond as wide as it may be off. The bearings are D'thorga Framework's finding service's (<see cref="SeaFinding.Bearings"/>),
    /// a few for each listener at sea, so this is a few lines a frame while the scope is open, and nothing otherwise. Presentation only.
    /// </summary>
    private void DrawSonar(Vector2 centre, float radius, float maxKm)
    {
        IReadOnlyList<SeaBearing> bearings = SeaFinding.Bearings;
        IReadOnlyList<SeaFix> fixes = SeaFinding.Fixes;
        if ((bearings.Count == 0 && fixes.Count == 0) || maxKm <= 0f) return;
        Color colour = RadarSymbols.ColourOf(RadarIdentity.Unknown), faint = new(colour.r, colour.g, colour.b, BearingAlpha);
        for (int i = 0; i < bearings.Count; i++)
        {
            SeaBearing bearing = bearings[i];
            if (bearing.Faction != Faction.OfPlayer) continue;
            Vector2 from = OnSky(bearing.From, centre, radius, maxKm);
            // Each edge of the wedge ends at the scope's rim, not past it onto the window (the fault-read of 16 Dec 2026, C9).
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 way = RadarPlanDisplay.Direction((float)(bearing.Heading + side * bearing.ErrorDegrees));
                Widgets.DrawLine(from, from + way * ToRim(from - centre, way, radius), faint, 1f);
            }
        }
        for (int i = 0; i < fixes.Count; i++)
        {
            SeaFix fix = fixes[i];
            if (fix.Faction != Faction.OfPlayer) continue;
            Vector2 at = OnSky(fix.Tile, centre, radius, maxKm);
            float half = Mathf.Max(FixLeast, (float)(fix.SpreadKm / maxKm) * radius);
            Widgets.DrawLine(at + new Vector2(0f, -half), at + new Vector2(half, 0f), colour, 1.5f);
            Widgets.DrawLine(at + new Vector2(half, 0f), at + new Vector2(0f, half), colour, 1.5f);
            Widgets.DrawLine(at + new Vector2(0f, half), at + new Vector2(-half, 0f), colour, 1.5f);
            Widgets.DrawLine(at + new Vector2(-half, 0f), at + new Vector2(0f, -half), colour, 1.5f);
        }
    }

    /// <summary>How far a line from a point on or inside the scope runs along a unit direction before it meets the rim, in pixels: where
    /// |offset + t·way| = radius, the larger root, never below 0.</summary>
    private static float ToRim(Vector2 offset, Vector2 way, float radius)
    {
        float along = Vector2.Dot(offset, way);
        float inside = radius * radius - offset.sqrMagnitude;
        return Mathf.Max(0f, -along + Mathf.Sqrt(Mathf.Max(0f, along * along + inside)));
    }

    /// <summary>A world tile's place on the sky's scale: its bearing and distance from the colony, held to the rim.</summary>
    private Vector2 OnSky(RimWorld.Planet.PlanetTile tile, Vector2 centre, float radius, float maxKm)
    {
        if (tile == map.Tile) return centre;
        float heading = Find.WorldGrid.GetHeadingFromTo(map.Tile, tile);
        float km = (float)WorldDistance.Km(map.Tile, tile);
        return centre + RadarPlanDisplay.Direction(heading) * (Mathf.Min(1f, km / maxKm) * radius);
    }

    /// <summary>A missile's mark on the scope, pixels, and its guidance line's alpha [authored].</summary>
    private const float MissileMark = 5f;
    private const float GuidanceAlpha = 0.45f;

    /// <summary>
    /// The colony's own surface-to-air missiles in flight over its map (Radio 0.443.0; the owner's card of 13 Dec 2026: "Own missiles on scope"): a
    /// small diamond where each is with a stroke along its heading, and a thin line to what it flies at. The battery guides them, so they are
    /// shown whether a radar sees them or not. Presentation only: it reads <see cref="MissilesInFlight"/>.
    /// </summary>
    private void DrawMissiles(Vector2 centre, float radius, float maxKm)
    {
        List<PhobosSamMissile> missiles = MissilesInFlight.On(map);
        if (missiles.Count == 0 || maxKm <= 0f) return;
        Vector3 middle = map.Center.ToVector3Shifted();
        float perCell = RadioMod.Settings.metresPerCell / 1000f / maxKm * radius;
        Color colour = RadarSymbols.ColourOf(RadarIdentity.Friend), line = new(colour.r, colour.g, colour.b, GuidanceAlpha);
        int shown = 0;
        foreach (PhobosSamMissile missile in missiles)
        {
            if (missile.Side != Faction.OfPlayer) continue;
            Vector2 at = OnScope(missile.At);
            if (missile.Target is { Spawned: true } target && target.Map == map) Widgets.DrawLine(at, OnScope(target.DrawPos), line, 1f);
            Vector2 ahead = new(missile.Heading.x, -missile.Heading.z);
            if (ahead.sqrMagnitude > 0f) Widgets.DrawLine(at, at + ahead.normalized * MissileMark * 2f, colour, 1.5f);
            Widgets.DrawLine(at + new Vector2(0f, -MissileMark), at + new Vector2(MissileMark, 0f), colour, 1.5f);
            Widgets.DrawLine(at + new Vector2(MissileMark, 0f), at + new Vector2(0f, MissileMark), colour, 1.5f);
            Widgets.DrawLine(at + new Vector2(0f, MissileMark), at + new Vector2(-MissileMark, 0f), colour, 1.5f);
            Widgets.DrawLine(at + new Vector2(-MissileMark, 0f), at + new Vector2(0f, -MissileMark), colour, 1.5f);
            shown++;
        }
        if (shown > 0 && Seen.Wants("radio.scope-missiles", null, map.Parent.LabelCap)) Seen.Note("radio.scope-missiles", null, shown + " shown", map.Parent.LabelCap,
            new[] { new KeyValuePair<string, double>("missiles", shown) });

        // A cell's place on the scope: north up, so a cell further north is higher; held to the scope's rim.
        Vector2 OnScope(Vector3 cell)
        {
            Vector2 off = new((cell.x - middle.x) * perCell, -(cell.z - middle.z) * perCell);
            return off.magnitude > radius ? centre + off.normalized * radius : centre + off;
        }
    }

    /// <summary>From the scope to the contact (Radio 0.234.0, RMV12): on the world map, selected; the scope closes, and the contact's buttons open it again.</summary>
    private void GoTo(RadarContact contact)
    {
        Close();
        RadarMarks.GoTo(contact, map);
    }

    private void DrawTrails(IReadOnlyList<RadarTrail> trails, Vector2 centre, float radius, float maxKm)
    {
        Vector3 home = Find.WorldGrid.GetTileCenter(map.Tile);
        foreach (RadarTrail trail in trails)
        {
            (float fromBearing, float fromTiles) = RadarPlaces.From(home, trail.From);
            (float toBearing, float toTiles) = RadarPlaces.From(home, trail.To);
            float perTile = RadioRulesDef.Current.radarMetresPerWorldTile / 1000f / maxKm, from = fromTiles * perTile, to = toTiles * perTile;
            if (from > 1f && to > 1f) continue;
            Color colour = RadarSymbols.ColourOf(trail.Identity);
            colour.a = RadarSymbols.TrailAlpha(trail.Age);
            Widgets.DrawLine(centre + Direction(fromBearing) * (Mathf.Min(1f, from) * radius), centre + Direction(toBearing) * (Mathf.Min(1f, to) * radius), colour, 2f);
        }
    }

    private void DrawSide(Rect rect, MapComponent_PhobosRadar picture, List<RadarContact> contacts, int? then)
    {
        float y = rect.y;
        int own = picture.WorkingRadarCount;
        int linked = picture.LinkedRadarCount;
        Widgets.Label(new Rect(rect.x, y, rect.width, 24f), "PhobosRadar_ScopeRadars".Translate(own.Named("OWN"), linked.Named("LINKED")));
        y += 24f;
        foreach (FarRadarPicture sent in picture.Far)
        {
            if (sent.RefreshTicks <= 0) continue;
            Rect line = new(rect.x, y, rect.width, 20f);
            Text.Font = GameFont.Tiny;
            Widgets.Label(line, (sent.Live ? "PhobosRadar_FarLive".Translate(sent.Home.Parent.LabelCap.Named("COLONY"))
                : "PhobosRadar_FarEvery".Translate(sent.Home.Parent.LabelCap.Named("COLONY"), Minutes(sent.RefreshTicks).Named("MINUTES"))).Resolve());
            // Test row 1177: what the scope says of a far colony's picture, by what it comes over.
            string over = sent.AsData ? "data" : "speech";
            if (sent.Bps > 0 && Seen.Wants("radio.far-picture-every", null, over))
                Seen.Note("radio.far-picture-every", null, sent.Home.Parent.LabelCap, over, new[] { new KeyValuePair<string, double>("minutes", sent.RefreshTicks / (GenDate.TicksPerHour / 60.0)), new KeyValuePair<string, double>("bps", sent.Bps) });
            Text.Font = GameFont.Small;
            TooltipHandler.TipRegion(line, (sent.Bps > 0 ? "PhobosRadar_FarTip".Translate(RadioData.Speed(sent.Bps).Named("SPEED")) : "PhobosRadar_FarTipPlots".Translate()).Resolve());
            y += 20f;
        }
        int passive = picture.Passive.Count;
        if (passive > 0)
        {
            Widgets.Label(new Rect(rect.x, y, rect.width, 24f), "PhobosRadar_ScopePassive".Translate(passive.Named("COUNT")));
            y += 24f;
        }
        foreach (OverHorizonPicture sent in picture.OverHorizonPictures)
        {
            Rect line = new(rect.x, y, rect.width, 20f);
            Text.Font = GameFont.Tiny;
            Widgets.Label(line, OverHorizonLine(sent).Truncate(line.width - 22f));
            if (sent.Reaches) RadarJobView.Small(new Rect(line.xMax - 20f, line.y, 18f, 18f), sent.Receiver);
            Text.Font = GameFont.Small;
            TooltipHandler.TipRegion(line, () => OverHorizonLine(sent) + "\n\n" + OverHorizon.NextStep(sent.Receiver), 61740198 + sent.Receiver.ID);
            y += 20f;
        }
        int? skill = picture.WatchSkill();
        Widgets.Label(new Rect(rect.x, y, rect.width, 24f),
            skill == null ? "PhobosRadar_ScopeNoWatch".Translate() : "PhobosRadar_ScopeWatch".Translate(skill.Value.Named("SKILL")));
        y += 24f;
        others.Clear();
        RadarTargets.Others(map, others);
        foreach (OtherRadar other in others)
        {
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(rect.x, y, rect.width, 20f), "PhobosRadar_OtherRadar".Translate(other.Thing.LabelShortCap.Named("RADAR"),
                (other.Working ? "PhobosRadar_OtherWorking" : "PhobosRadar_OtherOff").Translate().Named("STATE"), other.Note.Named("NOTE")).Resolve());
            Text.Font = GameFont.Small;
            y += 20f;
        }
        y += 6f;
        if (then is { } past)
        {
            GUI.color = RadarSymbols.ColourOf(RadarIdentity.Unknown);
            Widgets.Label(new Rect(rect.x, y, rect.width, 24f), "PhobosRadar_WindSky".Translate(Ago(past).Named("TIME")));
            GUI.color = Color.white;
            y += 24f;
        }
        else if (own == 0 && linked == 0 && passive == 0 && picture.OverHorizonPictures.Count == 0)
        {
            Widgets.Label(new Rect(rect.x, y, rect.width, 60f), "PhobosRadar_ScopeNoRadar".Translate());
            return;
        }
        if (contacts.Count == 0)
        {
            Widgets.Label(new Rect(rect.x, y, rect.width, 40f), "PhobosRadar_ScopeEmpty".Translate());
            return;
        }
        Rect outer = new(rect.x, y, rect.width, rect.yMax - y);
        Rect inner = new(0f, 0f, outer.width - 16f, contacts.Count * 46f);
        Widgets.BeginScrollView(outer, ref listScroll, inner);
        float row = 0f;
        RadarContact? goTo = null;
        foreach (RadarContact contact in contacts.OrderBy(c => c.RangeMetres))
        {
            Rect line = new(0f, row, inner.width, 44f);
            GUI.color = RadarSymbols.ColourOf(contact.Identity);
            GUI.DrawTexture(new Rect(line.x, line.y + 4f, 12f, 12f), RadarSymbols.Blip(contact.Identity));
            GUI.color = Color.white;
            Rect name = new(line.x + 16f, line.y, line.width - 16f, 22f);
            string title = contact.Title;
            // Test row 1796: a flight somebody heard on the air is named with its towns. One still unknown, or a missile, says neither.
            if (Seen.On && contact.Key is SkyFlight { heard: true, fromName.Length: > 0 } heard && contact.Label == heard.Label(places: true) && Seen.Wants("radio.scope-town-names"))
                Seen.Note("radio.scope-town-names", null, title);
            Widgets.Label(name, title.Truncate(name.width));
            if (Mouse.IsOver(line))
            {
                Widgets.DrawHighlight(line);
                TooltipHandler.TipRegion(line, title + "\n\n" + "PhobosRadarMark_ScopeClickTip".Translate());
            }
            Text.Font = GameFont.Tiny;
            string where = (contact.Rough ? "PhobosRadar_ContactLineRough" : "PhobosRadar_ContactLine").Translate(("PhobosRadar_Identity" + contact.Identity).Translate().Named("IDENTITY"),
                RadarWarning.CompassOf(contact.BearingDegrees).Named("BEARING"), Distance(contact.RangeMetres).Named("RANGE"),
                contact.HeightMetres.ToString("0").Named("HEIGHT")).Resolve();
            if (contact.Rough) where += " " + (Minutes(contact.AgeTicks) is > 0 and var old
                ? "PhobosRadarSite_ContactAged".Translate(old.Named("MINUTES")) : "PhobosRadarSite_Contact".Translate());
            if (contact.Remote) where += " " + (Minutes(contact.AgeTicks) is > 0 and var minutes
                ? "PhobosRadar_ByDataLinkAged".Translate(minutes.Named("MINUTES")) : "PhobosRadar_ByDataLink".Translate());
            Widgets.Label(new Rect(line.x + 16f, line.y + 20f, line.width - 16f, 22f), where);
            Text.Font = GameFont.Small;
            row += 46f;
            if (Widgets.ButtonInvisible(line)) goTo = contact;
        }
        Widgets.EndScrollView();
        if (goTo != null) GoTo(goTo);
    }

    /// <summary>How an over-the-horizon radar's picture stands, in a line.</summary>
    private static string OverHorizonLine(OverHorizonPicture sent) => (sent.LossDb == null ? "PhobosRadarSite_ScopeSilent".Translate(sent.Receiver.LabelCap.Named("SITE"))
        : sent.By == RadarWayHome.None ? "PhobosRadarSite_ScopeNoWay".Translate(sent.Receiver.LabelCap.Named("SITE"))
        : !sent.Receiver.Does(RadarJob.Air) ? (sent.Receiver.ChangingTicks > 0 ? "PhobosRadarJob_ScopeChanging" : "PhobosRadarJob_ScopeBands").Translate(sent.Receiver.LabelCap.Named("SITE"))
        : OverHorizon.Reach(sent.Receiver, OverHorizon.AirlinerSquareMetres).Km <= 0f ? "PhobosRadarSite_ScopeBlind".Translate(sent.Receiver.LabelCap.Named("SITE"))
        : Minutes(sent.RefreshTicks) > 0 ? "PhobosRadarSite_ScopeEvery".Translate(sent.Receiver.LabelCap.Named("SITE"), Minutes(sent.RefreshTicks).Named("MINUTES"))
        : "PhobosRadarSite_ScopeLive".Translate(sent.Receiver.LabelCap.Named("SITE"))).Resolve();

    /// <summary>Ticks as minutes of the game's day.</summary>
    private static int Minutes(int ticks) => Mathf.RoundToInt(ticks * 60f / GenDate.TicksPerHour);

    private static string Distance(double metres) => RadioUnits.Distance(metres);

    private static Vector2 Direction(float bearing) => RadarPlanDisplay.Direction(bearing);
}
