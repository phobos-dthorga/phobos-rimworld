using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The radar on the world map (Radio 0.74.0, row RD8): while a colony with a working radar is selected, a ring for how far its best radar
/// sees a fighter at height, and a line to each contact it sees. Held raids are their own world objects
/// (<see cref="WorldObject_PhobosRadarContact"/>), drawn by the game.
/// <para>Radio 0.213.0 (docs/development/living-region.md, LR7; docs/development/history-views.md, HV2): whatever else the colony's radars see, as blips with fading trails, whenever the planet is shown.
/// What each is shows under the mouse, and for all of them while that home is selected. Wound back on a home's scope, the map shows that moment too.</para>
/// <para>Cost: nothing unless the planet is shown and a home has a radar; then at most eight short lines and a blip for each contact a frame, a ring for a selected home, and the
/// picture's contacts and trails at most every 30 ticks.</para>
/// </summary>
public class WorldComponent_PhobosRadarView : WorldComponent
{
    private const float BlipSize = 16f, TrailWidth = 0.5f;

    private static Material? lineMat;

    /// <summary>What is drawn this frame: each thing once, whichever home sees it.</summary>
    private readonly List<(RadarContact Contact, Vector3 At, Map Home)> shown = new();
    private readonly HashSet<object> keys = new();

    public WorldComponent_PhobosRadarView(World world) : base(world) { }

    public override void WorldComponentUpdate()
    {
        shown.Clear();
        if (!WorldRendererUtility.WorldSelected) return;
        Map? selected = Find.WorldSelector.FirstSelectedObject is MapParent { HasMap: true, Map.IsPlayerHome: true } parent ? parent.Map : null;
        keys.Clear();
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || !WorldPlaces.OnSurface(map.Tile) || map.GetComponent<MapComponent_PhobosRadar>() is not { } picture || RadarTracks.Of(map) is not { } tracks) continue;
            int? then = tracks.Wound;
            if (then == null && !picture.AnyEyes) continue;
            List<RadarContact> contacts = then is { } past ? tracks.Then(past) : picture.Contacts();
            foreach (RadarTrail trail in tracks.Trails(then ?? Find.TickManager.TicksGame, then == null ? contacts : null))
                KitGlobe.Arc(trail.From, trail.To, RadarSymbols.TrailMaterial(trail.Identity, trail.Age), TrailWidth);
            foreach (RadarContact contact in contacts)
                // What stands on the map as a thing of its own is drawn by the game.
                if (contact.At is { } at && keys.Add(contact.Key)) shown.Add((contact, at, map));
            if (map == selected && then == null) Reach(map, picture, contacts);
        }
    }

    /// <summary>The ring of the best radar, and a line to each contact.</summary>
    private static void Reach(Map map, MapComponent_PhobosRadar picture, List<RadarContact> contacts)
    {
        var rules = RadioRulesDef.Current;
        double best = 0.0;
        foreach (CompRadar radar in picture.Radars)
            if (radar.Working) best = System.Math.Max(best, radar.SeesMetres(5.0, 3000.0));
        if (best <= 0.0 && picture.Passive.Count == 0) return;
        // A passive radar (Radio 0.192.0) has no ring: how far it sees is another thing on every bearing.
        if (best > 0.0) GenDraw.DrawWorldRadiusRing(map.Tile, Mathf.Max(1, Mathf.RoundToInt((float)(best / rules.radarMetresPerWorldTile))));
        // 3590: as the game draws its own lines there. Any lower, and the planet is painted over them.
        lineMat ??= MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.WorldOverlayTransparent, new Color(0.35f, 1f, 0.45f, 0.6f), 3590);
        Vector3 home = Find.WorldGrid.GetTileCenter(map.Tile);
        foreach (RadarContact contact in contacts)
        {
            // Radio 0.173.0: what only another colony's last picture holds is where it was then.
            if (contact.AgeTicks > 0 && contact.Tile.Valid) KitGlobe.Arc(home, Find.WorldGrid.GetTileCenter(contact.Tile), lineMat, 0.25f);
            else if (contact.Key is WorldObject { Destroyed: false } || contact.At != null) KitGlobe.Arc(home, RadarPlaces.Of(contact, map), lineMat, 0.5f);
        }
    }

    public override void WorldComponentOnGUI()
    {
        if (shown.Count == 0 || !WorldRendererUtility.WorldSelected || Event.current.type != EventType.Repaint) return;
        Map? selected = (Find.WorldSelector.FirstSelectedObject as MapParent)?.Map;
        Vector2 mouse = Event.current.mousePosition;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft))
        {
            foreach ((RadarContact contact, Vector3 place, Map home) in shown)
            {
                if (WorldRendererUtility.HiddenBehindTerrainNow(place)) continue;
                Vector2 at = GenWorldUI.WorldToUIPosition(place);
                var blip = new Rect(at.x - BlipSize / 2f, at.y - BlipSize / 2f, BlipSize, BlipSize);
                GUI.DrawTexture(blip, RadarSymbols.Blip(contact.Identity));
                if (home != selected && !blip.ExpandedBy(4f).Contains(mouse)) continue;
                string text = contact.Title;
                Vector2 size = Text.CalcSize(text);
                var label = new Rect(blip.xMax + 2f, at.y - size.y / 2f, size.x + 6f, size.y);
                GUI.DrawTexture(label, TexUI.GrayTextBG);
                Widgets.Label(new Rect(label.x + 3f, label.y, label.width, label.height), text);
            }
        }
        if (Seen.Wants("radio.sky-world-map")) Seen.Note("radio.sky-world-map", null, shown[0].Contact.Title);
    }
}
