using System.Collections.Generic;
using System.Linq;
using Outposts;
using Phobos.Framework.Kit;
using Phobos.Framework.PowerLines;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>The radar sites' buttons (Radio 0.200.0), each with a picture of its own and a plain one behind it.</summary>
[StaticConstructorOnStartup]
public static class RadarSiteTextures
{
    public static readonly Texture2D Found = Get("FoundRadarSite") ?? RadioTextures.Signal;
    public static readonly Texture2D HandOver = Get("RadarSiteHandOver") ?? Found;
    public static readonly Texture2D Generator = Get("RadarSiteGenerator") ?? Found;
    public static readonly Texture2D TakeGenerator = Get("RadarSiteTakeGenerator") ?? Generator;

    static Texture2D? Get(string name) => ContentFinder<Texture2D>.Get("Phobos/Radio/UI/" + name, reportFailure: false);
}

/// <summary>Puts the founding button on a caravan (Radio 0.200.0). It saves nothing and does nothing each tick.</summary>
public class WorldObjectComp_PhobosRadarFounder : WorldObjectComp
{
    public override IEnumerable<Gizmo> GetGizmos()
    {
        // Radio 0.248.1: shown before the research too; its refusals name it (phobos-modkit rules/designs.md, "What is possible stays in view").
        if (parent is Caravan { IsPlayerControlled: true } caravan && RadarSites.Kinds.Count > 0 && Find.WorldSelector.SingleSelectedObject == caravan) yield return RadarFounding.Button(caravan);
    }
}

public class WorldObjectCompProperties_PhobosRadarFounder : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosRadarFounder() => compClass = typeof(WorldObjectComp_PhobosRadarFounder);
}

/// <summary>Gives every kind of caravan, the game's and other mods', the founding button. Once, at start-up.</summary>
[StaticConstructorOnStartup]
public static class RadarFounderStartup
{
    static RadarFounderStartup()
    {
        foreach (WorldObjectDef def in DefDatabase<WorldObjectDef>.AllDefsListForReading)
            if (def.worldObjectClass != null && typeof(Caravan).IsAssignableFrom(def.worldObjectClass) && !def.comps.Exists(static comp => comp is WorldObjectCompProperties_PhobosRadarFounder))
                def.comps.Add(new WorldObjectCompProperties_PhobosRadarFounder());
        RadarTargets.Register(new TravellingPodTargets());
        // Radio 0.212.0 (docs/development/faction-dispatches.md, FD24): the radar sum for other factions' radars near the player's aircraft.
        EnemyRadars.Register();
        RadarTargets.Register(new SkyTrafficTargets());
        // Radio 0.206.0 (docs/development/remote-power.md): what a finished site would take from a power line, and talking to a town about one by radio.
        PowerLinePlaces.Register(static place => place is WorldObject_PhobosRadarSite site ? site.WantsFromLine : 0f);
        PowerTowns.RegisterCaller(static town => Find.Maps.Exists(map => WorldPlaces.PlayersPlace(map) && RadioDiplomacy.InReach(map).Any(link => link.Faction == town.Faction)));
        CaravanHands.Elsewhere = static place => place is Outpost outpost ? outpost.AllPawns : null;
        PowerTowns.ConsoleCounts = static () => !RadioMod.Settings.consoleNeedsReach;
    }
}

/// <summary>
/// Founding a radar site, as the player does it (Radio 0.200.0; OH3): which half, and for a receiver which way it looks, with the part of the planet it would watch shown on the world map while
/// the choice is under the mouse, and what lies there said beside it. All it costs is said before anything is paid. <see cref="RadarSites"/> decides.
/// </summary>
public static class RadarFounding
{
    public static Command_Action Button(Caravan caravan)
    {
        var command = new Command_Action
        {
            defaultLabel = "PhobosRadarSite_FoundButton".Translate(),
            defaultDesc = "PhobosRadarSite_FoundButtonDesc".Translate(),
            icon = RadarSiteTextures.Found,
            action = () => Find.WindowStack.Add(new FloatMenu(RadarSites.Kinds.Select(kind => Kind(caravan, kind)).ToList())),
        };
        // What stops both stops the button; what stops one is said in its own line.
        List<string?> refusals = RadarSites.Kinds.Select(kind => RadarSites.FoundRefusal(caravan, kind)).ToList();
        if (refusals.Count > 0 && refusals.TrueForAll(why => why != null && why == refusals[0])) command.Disable(refusals[0]);
        return command;
    }

    static FloatMenuOption Kind(Caravan caravan, WorldObjectDef kind)
    {
        if (RadarSites.FoundRefusal(caravan, kind) is { } why) return new FloatMenuOption(kind.LabelCap + ": " + why, null);
        var site = kind.GetModExtension<PhobosRadarSiteExtension>();
        return new FloatMenuOption(kind.LabelCap + " (" + site.stages[0].CostText + ")", () =>
        {
            if (site.role == RadarSiteRole.Sender) Confirm(caravan, kind, 0f, null);
            else Find.WindowStack.Add(new FloatMenu(Enumerable.Range(0, 8).Select(point => Side(caravan, kind, point * 45f)).ToList()));
        });
    }

    static FloatMenuOption Side(Caravan caravan, WorldObjectDef kind, float facing)
    {
        string side = RadarWarning.CompassOf(facing), seen = Watches(caravan.Tile, facing);
        return new FloatMenuOption(side.CapitalizeFirst() + " (" + seen + ")", () => Confirm(caravan, kind, facing, "PhobosRadarSite_FoundSide".Translate(side.Named("SIDE"), seen.Named("SEEN")).Resolve()))
        {
            mouseoverGuiAction = _ => WorldComponent_PhobosRadarSiteView.Preview(caravan.Tile, facing),
        };
    }

    /// <summary>What lies in the part of the planet it would watch: known enemy towns, and which homes.</summary>
    static string Watches(PlanetTile tile, float facing)
    {
        int hostile = Find.WorldObjects.Settlements.Count(town => town.Faction is { IsPlayer: false } faction && faction.HostileTo(Faction.OfPlayer) && WorldPlaces.SameLayer(tile, town.Tile)
            && OverHorizon.InView(tile, facing, Find.WorldGrid.GetTileCenter(town.Tile)));
        List<string> homes = Find.Maps.Where(map => WorldPlaces.PlayersPlace(map) && !map.IsPocketMap && WorldPlaces.SameLayer(tile, map.Tile) && OverHorizon.InView(tile, facing, Find.WorldGrid.GetTileCenter(map.Tile)))
            .Select(static map => (string)map.Parent.LabelCap).ToList();
        string text = "PhobosRadarSite_SideTowns".Translate(hostile.Named("COUNT")).Resolve();
        return homes.Count == 0 ? text : text + ", " + homes.ToCommaList(useAnd: true);
    }

    static void Confirm(Caravan caravan, WorldObjectDef kind, float facing, string? side)
    {
        var site = kind.GetModExtension<PhobosRadarSiteExtension>();
        var rules = OverHorizonRulesDef.Current;
        var text = new System.Text.StringBuilder("PhobosRadarSite_FoundConfirm".Translate(kind.label.Named("KIND"), caravan.LabelCap.Named("CARAVAN")).Resolve());
        if (side != null) text.Append("\n\n").Append(side);
        text.Append("\n\n").Append("PhobosRadarSite_FoundStages".Translate().Resolve());
        text.Append(SiteBuild.StagesText(site.stages));
        text.Append("\n\n").Append("PhobosRadarSite_FoundPower".Translate(site.leastWatts.ToString("0").Named("LEAST"), site.fullWatts.ToString("0").Named("FULL")).Resolve());
        // Slice 35 of the 6 Dec 2026 round (GAT12): a receiver says before anything is paid whether a town beside it will be heard.
        if (site.role == RadarSiteRole.Receiver && RadarSiteNoise.On)
            text.Append("\n\n").Append((RadarSiteNoise.TownBeside(caravan.Tile) ? "PhobosRadarSite_FoundTownNoise" : "PhobosRadarSite_FoundQuiet").Translate().Resolve());
        // Slice 36 (GAT13): the sea in front, for the quarter chosen; the gain at 10 MHz half-way out [A: a figure to show, the sum runs per look].
        if (RadarSeaFront.Faces(caravan.Tile, facing))
        {
            double km = (rules.nearestKm + rules.farthestKm) / 2.0;
            double gain = Phobos.Radio.Physics.SeaFrontRule.GainDb(10.0, Phobos.Radio.Physics.Skywave.TakeoffDegrees(km));
            text.Append("\n\n").Append("PhobosRadarSite_FoundSeaFront".Translate(gain.ToString("0").Named("DB")).Resolve());
        }
        text.Append("\n\n").Append(RadarSites.FoundWarning(caravan.Tile, kind) ?? "PhobosRadarSite_FoundApart".Translate(rules.leastTilesApart.ToString("0.#").Named("LEAST"),
            rules.mostTilesApart.ToString("0.#").Named("MOST")).Resolve());
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(text.ToString(), () => RadarSites.Found(caravan, kind, facing)));
    }
}

/// <summary>
/// The over-the-horizon radar on the world map (Radio 0.200.0, OH3): for a receiver, a home its picture comes to, or a choice being made, the part of the planet it watches: two sides, its near
/// and its far edge. For a site with no other half, or one being founded, the two rings between which the other half may stand.
/// <para>Cost: nothing unless the world map is shown with such a place selected; then some sixty short lines a frame for a radar.</para>
/// </summary>
public class WorldComponent_PhobosRadarSiteView : WorldComponent
{
    static Material? watched, between;
    static PlanetTile previewTile = PlanetTile.Invalid;
    static float previewFacing;
    static int previewFrame = -10;

    public WorldComponent_PhobosRadarSiteView(World world) : base(world) { }

    /// <summary>Shown for as long as it is asked for, frame by frame.</summary>
    public static void Preview(PlanetTile tile, float facing) => (previewTile, previewFacing, previewFrame) = (tile, facing, Time.frameCount);

    public override void WorldComponentUpdate()
    {
        if (!WorldRendererUtility.WorldSelected) return;
        if (Time.frameCount - previewFrame <= 1 && previewTile.Valid) Watched(previewTile, previewFacing);
        if (OverHorizon.Sites.Count == 0) return;
        switch (Find.WorldSelector.FirstSelectedObject)
        {
            case WorldObject_PhobosRadarSite site:
                if (site.Role == RadarSiteRole.Receiver && site.Does(RadarJob.Bands)) RadarBandsView.OnWorld(site);
                else if (site.Role == RadarSiteRole.Receiver) Watched(site.Tile, site.Facing);
                if (!OverHorizon.HasPartner(site)) Between(site.Tile);
                break;
            case MapParent { HasMap: true } home when WorldPlaces.PlayersPlace(home.Map) && home.Map.GetComponent<MapComponent_PhobosRadar>() is { } picture:
                foreach (OverHorizonPicture far in picture.OverHorizonPictures)
                    if (far.Coming) Watched(far.Receiver.Tile, far.Receiver.Facing);
                break;
        }
    }

    static Material Line(ref Material? material, Color colour) =>
        // 3590: as the game draws its own lines there. Any lower, and the planet is painted over them.
        material ??= MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.WorldOverlayTransparent, colour, 3590);

    /// <summary>The two rings, so many tiles off, between which a site's other half may stand.</summary>
    static void Between(PlanetTile tile)
    {
        var rules = OverHorizonRulesDef.Current;
        WorldGrid grid = Find.WorldGrid;
        Vector3 centre = grid.GetTileCenter(tile);
        Material line = Line(ref between, new Color(1f, 0.85f, 0.35f, 0.8f));
        foreach (float tiles in new[] { rules.leastTilesApart, rules.mostTilesApart })
            KitGlobe.Ring(centre, tiles * grid.AverageTileSize / centre.magnitude * Mathf.Rad2Deg, centre.magnitude, line, 0.4f);
    }

    static void Watched(PlanetTile tile, float facing)
    {
        var rules = OverHorizonRulesDef.Current;
        Sector(tile, facing, rules.nearestKm, rules.farthestKm, Line(ref watched, new Color(0.35f, 1f, 0.45f, 0.7f)));
    }

    /// <summary>A quarter of the planet's face from a place: its two sides, and its near and far edge.</summary>
    internal static void Sector(PlanetTile tile, float facing, float nearKm, float farKm, Material line)
    {
        var rules = OverHorizonRulesDef.Current;
        Vector3 from = Find.WorldGrid.GetTileCenter(tile);
        float left = facing - rules.quarterDegrees / 2f, right = facing + rules.quarterDegrees / 2f;
        foreach (float side in new[] { left, right }) KitGlobe.Arc(OverHorizon.PointAt(from, side, nearKm), OverHorizon.PointAt(from, side, farKm), line, 0.8f);
        foreach (float km in new[] { nearKm, farKm })
        {
            const int Pieces = 18;
            Vector3 last = OverHorizon.PointAt(from, left, km);
            for (int i = 1; i <= Pieces; i++)
            {
                Vector3 next = OverHorizon.PointAt(from, Mathf.Lerp(left, right, i / (float)Pieces), km);
                KitGlobe.Arc(last, next, line, 0.8f);
                last = next;
            }
        }
    }
}
