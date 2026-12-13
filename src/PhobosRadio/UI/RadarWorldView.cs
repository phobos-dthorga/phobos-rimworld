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
/// <para>Radio 0.213.0 (docs/development/living-region.md, LR7; docs/development/history-views.md, HV2): whatever else the colony's radars see, with fading trails, whenever the planet is shown.
/// Wound back on a home's scope, the map shows that moment too.</para>
/// <para>Radio 0.234.0 (docs/development/radar-on-the-move.md, RMV10 to RMV15): every contact is a mark of the world map kit
/// (<see cref="RadarMarks"/>), labelled and clickable, rough ones as a patch, real objects beside the game's own icon, and a contact lost
/// keeps a fading "last seen" mark for as long as its trail lasts.</para>
/// <para>Cost: nothing unless the planet is shown and a home has a radar; then a mark for each contact and each contact lost a frame, a
/// ring and at most eight short lines for a selected home, and the picture's contacts, trails and losses at most every 30 ticks.</para>
/// </summary>
public class WorldComponent_PhobosRadarView : WorldComponent
{
    private const float TrailWidth = 0.5f;

    private static Material? lineMat;

    /// <summary>What is marked this frame: each thing once, whichever home sees it.</summary>
    private readonly HashSet<object> keys = new();

    /// <summary>
    /// What else marks radar contacts after the homes (Radio 0.257.0; RMV7 in docs/development/radar-on-the-move.md): the vehicles' own radars,
    /// from the vehicles tie-in. Each is handed the keys marked so far, adds its own, and marks only what is not there yet.
    /// </summary>
    public static event System.Action<HashSet<object>>? MarkOthers;

    public WorldComponent_PhobosRadarView(World world) : base(world) { }

    public override void WorldComponentUpdate()
    {
        if (!WorldRendererUtility.WorldSelected) return;
        Map? selected = Find.WorldSelector.FirstSelectedObject is MapParent { HasMap: true } parent && WorldPlaces.PlayersPlace(parent.Map) ? parent.Map : null;
        keys.Clear();
        int marked = 0;
        foreach (Map map in Find.Maps)
        {
            if (!WorldPlaces.PlayersPlace(map) || !WorldPlaces.OnSurface(map.Tile) || map.GetComponent<MapComponent_PhobosRadar>() is not { } picture || RadarTracks.Of(map) is not { } tracks) continue;
            int? then = tracks.Wound;
            if (then == null && !picture.AnyPicture) continue;
            List<RadarContact> contacts = then is { } past ? tracks.Then(past) : picture.Contacts();
            foreach (RadarTrail trail in tracks.Trails(then ?? Find.TickManager.TicksGame, then == null ? contacts : null))
                KitGlobe.Arc(trail.From, trail.To, RadarSymbols.TrailMaterial(trail.Identity, trail.Age), TrailWidth);
            foreach (RadarContact contact in contacts)
            {
                if (!keys.Add(contact.Key)) continue;
                KitGlobe.Mark(RadarMarks.For(contact, map));
                marked++;
            }
            if (then == null)
                foreach ((RadarTrack track, Vector3 at, float age) in tracks.Lost(contacts))
                    if (keys.Add(track)) KitGlobe.Mark(RadarMarks.ForLost(track, at, age, map));
            if (map == selected && then == null) Reach(map, picture, contacts);
        }
        if (marked > 0 && Seen.Wants("radio.sky-world-map")) Seen.Note("radio.sky-world-map", null, marked + " contacts marked");
        MarkOthers?.Invoke(keys);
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
        if (best > 0.0) KitGlobe.TileRing(map.Tile, Mathf.Max(1, Mathf.RoundToInt((float)(best / rules.radarMetresPerWorldTile))));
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
}
