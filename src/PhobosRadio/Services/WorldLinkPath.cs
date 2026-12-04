using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// One hop between two world tiles, laid out for the link sheet and its side view (Radio 0.48.0; the owner's picks of 27 Nov 2026: the
/// path profile, and naming the ground in the way; docs/development/radio-world-coverage.md): the link as a contact decides it
/// (<see cref="LinkBudgetService.EvaluateWorld(RadioEndpoint, PlanetTile, double, RadioEndpoint, PlanetTile, double, RadioRulesDef, out WorldTerrain.Blocking, ModeDef?)"/>),
/// the ground of the tiles on the way as that contact read it, and which of them decides.
/// <para>Cost: built only while a link sheet is open, when the chain it shows changes: one link and two walks between the tiles.</para>
/// </summary>
public sealed class WorldLinkPath
{
    public readonly RelayNode A;
    public readonly RelayNode B;
    /// <summary>The link, or null when the two radios share no band.</summary>
    public readonly LinkEvaluation? Link;
    public readonly WorldTerrain.Blocking Blocking;
    public readonly double Metres;
    /// <summary>Each end's aerial over its tile's plain: aerial and site together.</summary>
    public readonly double HeightAMetres;
    public readonly double HeightBMetres;
    public readonly double HorizonMetres;
    /// <summary>The ground of the tiles between the two ends, in order from A, taken as evenly spaced; empty for neighbours.</summary>
    public readonly List<double> Ground = new();
    /// <summary>Which entry of <see cref="Ground"/> decides, or -1 when nothing stands high enough to matter.</summary>
    public readonly int EdgeIndex = -1;
    /// <summary>What the deciding ground costs on the link's band, in dB; 0 with none, or past the horizon, where it no longer matters.</summary>
    public readonly double TerrainLossDb;
    /// <summary>How far the deciding ground is from A, in metres.</summary>
    public readonly double EdgeFromAMetres;

    /// <summary>
    /// Whether this hop's metres are the radio's squeezed world (Radio 0.136.2): along the ground, at the rules' metresPerWorldTile. A slant to
    /// orbit and a hop between satellites are real metres already.
    /// </summary>
    public bool Squeezed => !SpacePath.HasSpaceNode(A, B) && WorldPlaces.SameLayer(A.Tile, B.Tile);

    /// <summary>A length along this hop in the kilometres a vehicle would travel.</summary>
    public double RealKm(double metres) => Squeezed ? WorldDistance.KmOfTiles(metres / RadioRulesDef.Current.metresPerWorldTile) : metres / 1000.0;

    /// <summary>A hop with an end in space, laid out from the side (Radio 0.151.1), or null for one along the ground.</summary>
    public readonly SkySideView? Sky;

    /// <summary>The hop's metres as a player reads them: the straight line, even where the planet is in its way and no link measures it.</summary>
    public double ShownMetres => Sky != null && double.IsInfinity(Metres) ? Sky.StraightMetres : Metres;

    /// <summary>Whether the two ends are past each other's horizon along the ground; a hop to space is judged by how high it stands, never by this.</summary>
    public bool OverHorizon => Sky == null && Metres > HorizonMetres;
    public LinkOutcome Outcome => Link?.Outcome ?? LinkOutcome.NoContact;

    WorldLinkPath(RelayNode a, RelayNode b, RadioRulesDef rules, ModeDef? mode)
    {
        // Radio 0.181.0: by a ground station's own antenna, where the other end is a satellite.
        (a, b) = (GroundStations.Facing(a, b), GroundStations.Facing(b, a));
        A = a;
        B = b;
        HeightAMetres = a.End.AntennaHeightMetres + a.SiteMetres;
        HeightBMetres = b.End.AntennaHeightMetres + b.SiteMetres;
        HorizonMetres = Propagation.RadioHorizonMetres(HeightAMetres, HeightBMetres);
        Sky = SpacePath.SideView(a, b, rules);
        // Radio 0.101.0: a hop to or between satellites is free space from their exact places, with no ground to draw.
        if (SpacePath.HasSpaceNode(a, b))
        {
            Metres = SpacePath.NodeMetres(a, b, rules) ?? double.PositiveInfinity;
            Blocking = WorldTerrain.Blocking.None;
            Link = LinkBudgetService.EvaluateWorld(a, b, rules, mode);
            return;
        }
        // Radio 0.100.0: the slant between the ground and orbit, or infinity across layers with no link.
        Metres = SpacePath.Metres(a.Tile, b.Tile, rules);
        Link = LinkBudgetService.EvaluateWorld(a.End, a.Tile, a.SiteMetres, b.End, b.Tile, b.SiteMetres, rules, out Blocking, mode);
        // Radio 0.97.1: two ends on different layers of the world have no ground between them (a link to orbit is free space).
        if (!WorldPlaces.SameLayer(a.Tile, b.Tile) || !WorldTerrain.Profile(a.Tile, b.Tile, Ground)) return;
        if (!rules.terrainBlocksBetweenTiles) return;
        TerrainRule.Edge edge = TerrainRule.Worst(Ground, Metres, HeightAMetres, HeightBMetres);
        if (!edge.Any) return;
        EdgeIndex = edge.Index;
        EdgeFromAMetres = Metres * (edge.Index + 1) / (Ground.Count + 1);
        if (Link is { Scatter: null } && !OverHorizon) TerrainLossDb = Blocking.LossDb(Link.Band);
    }

    public static WorldLinkPath For(RelayNode a, RelayNode b, RadioRulesDef rules, ModeDef? mode = null) => new(a, b, rules, mode);

    /// <summary>Whether the ground in the way is what loses this link: inside the horizon, not in touch, and in touch without the ground.</summary>
    public bool GroundLosesIt(RadioRulesDef rules) =>
        Link != null && !Link.InTouch && !OverHorizon && TerrainLossDb > 0 && Link.MarginDb + TerrainLossDb >= SpeechLines.LeastDb(Link.Mode, rules);
}
