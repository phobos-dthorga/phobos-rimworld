using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Radar contacts as marks on the world map (Radio 0.234.0; docs/development/radar-on-the-move.md, RMV10 to RMV15), through the world map
/// kit: every contact labelled (friends and hostiles always, the nearest first; the rest on hover or while their home is selected), rough
/// ones as a patch about a tile wide, real objects left to the game's own icon with our label beside, and a fading "last seen" mark for a
/// contact lost. A click selects a real object itself, and anything else through the kit's one selected mark, whose pane says what it is
/// and has two buttons: follow, and open the scope. Presentation only.
/// <para>Cost: one mark a contact a frame while the planet is shown, from the picture's contacts (worked out at most every 30 ticks); the
/// selected contact's pane only while it is selected.</para>
/// </summary>
public static class RadarMarks
{
    /// <summary>A blip's size on the world map, in pixels, and how plainly a lost contact's mark shows when just lost (authored).</summary>
    private const float BlipSize = 16f, LostAlpha = 0.6f;

    /// <summary>The mark for a contact a home's radars see.</summary>
    public static KitGlobeMark For(RadarContact contact, Map home) =>
        For(contact, home.Tile, home.Parent, new RadarContactSelection(contact, home));

    /// <summary>
    /// The mark for a contact whatever sees it (Radio 0.257.0): a home's radars, or a vehicle's own radar from <paramref name="from"/>, whose
    /// world object is <paramref name="owner"/> (its label shows while that is selected).
    /// </summary>
    public static KitGlobeMark For(RadarContact contact, PlanetTile from, WorldObject? owner, IKitGlobeSelection selection)
    {
        Vector3 at = RadarPlaces.Of(contact, from);
        var mark = new KitGlobeMark(contact.Key, at, TileOf(contact, from))
        {
            Label = contact.Title,
            Colour = RadarSymbols.ColourOf(contact.Identity),
            Size = BlipSize,
            Home = owner,
            Order = (float)contact.RangeMetres,
            LabelShow = contact.Identity is RadarIdentity.Friend or RadarIdentity.Hostile ? KitLabelShow.Always : KitLabelShow.ForSelectedHome,
            Hover = () => HoverOf(contact),
            Selection = selection,
        };
        if (contact.Rough)
        {
            // RMV11: placed to about a tile, so never a precise blip.
            mark.Shape = KitMarkShape.Patch;
            mark.Tiles = 1f;
        }
        else if (contact is { At: null, AgeTicks: 0, Key: WorldObject { Destroyed: false } thing })
        {
            // RMV14: a real object keeps the game's icon, and a click selects it, so its own buttons work.
            mark.Shape = KitMarkShape.Beside;
            mark.Real = new GlobalTargetInfo(thing);
        }
        else
        {
            mark.Icon = RadarSymbols.Blip(contact.Identity);
            mark.Colour = contact.AgeTicks > 0 ? new Color(1f, 1f, 1f, LostAlpha) : Color.white;
        }
        return mark;
    }

    /// <summary>RMV15: where a contact no radar sees any more was last seen, fading with how long ago (0 just lost, 1 gone).</summary>
    public static KitGlobeMark ForLost(RadarTrack track, Vector3 at, float age, Map home)
    {
        Color colour = RadarSymbols.ColourOf(track.identity);
        colour.a = Mathf.Lerp(LostAlpha, 0.1f, age);
        int ago = Find.TickManager.TicksGame - track.last;
        return new KitGlobeMark(track, at, home.Tile)
        {
            Label = "PhobosRadarMark_LastSeen".Translate(track.label.Named("WHAT"), ago.ToStringTicksToPeriod().Named("AGO")).Resolve(),
            Colour = colour,
            Size = BlipSize * 0.75f,
            Home = home.Parent,
            LabelShow = KitLabelShow.OnHover,
            Selection = new RadarLostSelection(track, home),
        };
    }

    /// <summary>
    /// RMV12: from the scope to the map. A thing over the colony is jumped to on its map and selected; anything else on the world map, selected
    /// as its mark is.
    /// </summary>
    public static void GoTo(RadarContact contact, Map home)
    {
        if (contact.Key is Thing { Spawned: true } thing)
        {
            CameraJumper.TryJumpAndSelect(thing);
            return;
        }
        KitGlobe.Select(For(contact, home));
        if (Seen.Wants("radio.radar-scope-goto")) Seen.Note("radio.radar-scope-goto", null, contact.Title, contact.Rough ? "rough" : contact.Key is WorldObject ? "object" : "mark");
    }

    /// <summary>The hover card: what it is, friend or foe, where and how high.</summary>
    public static string HoverOf(RadarContact contact) =>
        contact.Title + "\n" + "PhobosRadar_ContactLine".Translate(("PhobosRadar_Identity" + contact.Identity).Translate().Named("IDENTITY"),
            RadarWarning.CompassOf(contact.BearingDegrees).Named("BEARING"), AirDefence.Distance(contact.RangeMetres).Named("RANGE"),
            contact.HeightMetres.ToString("0").Named("HEIGHT")).Resolve();

    /// <summary>
    /// The tile the selected mark stands on: the contact's own, its world object's, or else its home's. The mark is drawn at its own point
    /// whatever the tile; the tile only gives the stand-in object a place on the globe.
    /// </summary>
    private static PlanetTile TileOf(RadarContact contact, PlanetTile from) =>
        contact.Tile.Valid ? contact.Tile : contact.Key is WorldObject { Destroyed: false } thing ? thing.Tile : from;
}

/// <summary>RMV13: what the selected mark shows for a contact: what it is, friend or foe, height, speed and heading, which radar, since when.</summary>
internal sealed class RadarContactSelection : IKitGlobeSelection
{
    private readonly RadarContact contact;
    private readonly Map home;

    public RadarContactSelection(RadarContact contact, Map home)
    {
        this.contact = contact;
        this.home = home;
    }

    public string Inspect()
    {
        var lines = new List<string>
        {
            "PhobosRadarMark_What".Translate(("PhobosRadarMark_Kind" + contact.Kind).Translate().Named("KIND"),
                ("PhobosRadar_Identity" + contact.Identity).Translate().Named("IDENTITY")).Resolve(),
            contact.Rough ? "PhobosRadarMark_HeightUnknown".Translate().Resolve()
                : "PhobosRadarMark_Height".Translate(contact.HeightMetres.ToString("0").Named("HEIGHT")).Resolve(),
        };
        if (RadarTracks.Of(home)?.MotionOf(contact.Key) is { } motion)
            lines.Add("PhobosRadarMark_Moving".Translate(motion.Kmh.ToString("0").Named("SPEED"), RadarWarning.CompassOf(motion.Heading).Named("HEADING")).Resolve());
        // LR53 (Radio 0.460.0): what a ship's AIS says of her.
        if (contact.Says is { } says) lines.Add(says);
        if (contact.ReportedBy is { } town)
        {
            lines.Add("PhobosRadarMark_ReportedBy".Translate(town.Named("TOWN"), contact.AgeTicks.ToStringTicksToPeriod().Named("AGO")).Resolve());
            // Test row 2062: the line a selected mark shows, and how old it says the report is.
            if (Seen.Wants("radio.town-radar-line")) Seen.Note("radio.town-radar-line", null, lines[lines.Count - 1], null, new[] { new KeyValuePair<string, double>("ageTicks", contact.AgeTicks) });
        }
        else if (contact.Ais)
        {
            lines.Add("PhobosRadarMark_HeardByAis".Translate(home.Parent.LabelCap.Named("HOME"), AirDefence.Distance(contact.RangeMetres).Named("RANGE"),
                RadarWarning.CompassOf(contact.BearingDegrees).Named("BEARING")).Resolve());
            if (Seen.Wants("radio.ais-chart")) Seen.Note("radio.ais-chart", null, contact.Title + " from " + home.Parent.LabelCap);
        }
        else if (contact.By is { } vehicle)
            lines.Add("PhobosRadarMark_SeenByVehicleLink".Translate(home.Parent.LabelCap.Named("HOME"), vehicle.Named("VEHICLE"),
                AirDefence.Distance(contact.RangeMetres).Named("RANGE"), RadarWarning.CompassOf(contact.BearingDegrees).Named("BEARING")).Resolve());
        else
            lines.Add((contact.Remote ? "PhobosRadarMark_SeenByLink" : contact.Rough ? "PhobosRadarMark_SeenOverHorizon" : "PhobosRadarMark_SeenBy")
                .Translate(home.Parent.LabelCap.Named("HOME"), AirDefence.Distance(contact.RangeMetres).Named("RANGE"),
                    RadarWarning.CompassOf(contact.BearingDegrees).Named("BEARING")).Resolve());
        if (RadarTracks.Of(home)?.FirstSeen(contact.Key) is { } first)
            lines.Add("PhobosRadarMark_Since".Translate((Find.TickManager.TicksGame - first).ToStringTicksToPeriod().Named("AGO")).Resolve());
        if (Seen.Wants("radio.radar-mark-selected")) Seen.Note("radio.radar-mark-selected", null, contact.Title, contact.Rough ? "rough" : "exact");
        return string.Join("\n", lines);
    }

    public IEnumerable<Gizmo> Gizmos() => RadarMarkButtons.For(home);
}

/// <summary>RMV15: what the selected mark shows for a contact lost.</summary>
internal sealed class RadarLostSelection : IKitGlobeSelection
{
    private readonly RadarTrack track;
    private readonly Map home;

    public RadarLostSelection(RadarTrack track, Map home)
    {
        this.track = track;
        this.home = home;
    }

    public string Inspect() => "PhobosRadarMark_LostPane".Translate(track.label.Named("WHAT"),
        (Find.TickManager.TicksGame - track.last).ToStringTicksToPeriod().Named("AGO"), home.Parent.LabelCap.Named("HOME")).Resolve();

    public IEnumerable<Gizmo> Gizmos() => RadarMarkButtons.For(home);
}

/// <summary>The selected contact's two buttons (RMV13): follow it, and open its home's scope.</summary>
public static class RadarMarkButtons
{
    /// <summary>Keep the camera on the selected contact (public since Radio 0.257.0, for a vehicle's own radar's marks).</summary>
    public static Gizmo Follow() => new Command_Toggle
    {
        defaultLabel = "PhobosRadarMark_Follow".Translate(),
        defaultDesc = "PhobosRadarMark_FollowDesc".Translate(),
        icon = KitGlobe.FollowIcon,
        isActive = () => KitGlobe.Following,
        toggleAction = () => KitGlobe.Following = !KitGlobe.Following,
    };

    internal static IEnumerable<Gizmo> For(Map home)
    {
        yield return Follow();
        var scope = new Command_Action
        {
            defaultLabel = "PhobosRadarMark_OpenScope".Translate(),
            defaultDesc = "PhobosRadarMark_OpenScopeDesc".Translate(home.Parent.LabelCap.Named("HOME")),
            icon = RadarSymbols.ScopeIcon,
            action = () => Dialog_RadarScope.Open(home),
        };
        if (!Find.Maps.Contains(home)) scope.Disable("PhobosRadarMark_HomeGone".Translate());
        yield return scope;
    }
}
