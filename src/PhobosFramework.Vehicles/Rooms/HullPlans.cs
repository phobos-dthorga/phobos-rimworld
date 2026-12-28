using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Rooms;

// Framework 0.782.0 (docs/development/strategic-submarine-hull.md, "Her plan, as data", SB13 and SB72): a hull plan is a Def, so another author adds a
// boat, a bunker or a station without code. It is read by HullPlanRule (game-free) and laid out by HullLayout. Her plan is D'thorga Submarines'
// PhobosSubmarines_HerPlan. A plan's defName and its pieces' defNames are saved keys once a save holds a room laid out from them: never rename.

/// <summary>One fixed piece of a plan: the mark it is written with and the thing that stands there, never moved by the player (SB13).</summary>
public class HullPieceSpec
{
    /// <summary>One character.</summary>
    public string mark = "";
    public ThingDef? thing;
    /// <summary>Quarter turns clockwise from north, 0 to 3.</summary>
    public int turns;

    public char Mark => mark.Length > 0 ? mark[0] : '\0';
}

/// <summary>A hatch of a plan: the mark, and where it leads, by key (<see cref="HullPlanRule.Outside"/> for out of her, else another room's key).</summary>
public class HullHatchSpec
{
    public string mark = "";
    public string key = "";
    /// <summary>The hatch's own thing; with none, the core's plain hatch.</summary>
    public ThingDef? thing;

    public char Mark => mark.Length > 0 ? mark[0] : '\0';
}

/// <summary>A compartment (SH9): the unit of damage, flooding and the census's place. Columns from the left and rows from the top, 0 first, as "1-7".</summary>
public class HullCompartmentSpec
{
    public string key = "";
    public string label = "";
    public string columns = "";
    public string rows = "";
    /// <summary>The key of the vehicle part outside that a hit to this compartment answers to, and the other way (SB42).</summary>
    public string outsidePart = "";
}

/// <summary>A place of advice on the plan (SB14): what it suits, never a rule.</summary>
public class HullPlaceSpec
{
    public string label = "";
    public HullPlaceKind kind;
    public string columns = "";
    public string rows = "";
}

/// <summary>
/// A room's plan, as data (SB13, SB72): its rows written bow first, one character a cell, <c>.</c> the player's free floor and every other mark one of
/// its <see cref="pieces"/> or <see cref="hatches"/>; the floor laid under every cell; the other floors the player may lay over it (SH11, the owner's
/// card sh-free-floor: only floors made for her); its compartments and its places of advice. The map is the rows' size: the wall is in the rows.
/// </summary>
public class PhobosHullPlanDef : Def
{
    public List<string> rows = new();
    /// <summary>Laid under every cell of the plan, pieces included: her deck plating.</summary>
    public TerrainDef? floor;
    /// <summary>The only other floors the player may lay on this plan's free floor; any other floor is refused there, with the reason.</summary>
    public List<TerrainDef> floors = new();
    public List<HullPieceSpec> pieces = new();
    public List<HullHatchSpec> hatches = new();
    public List<HullCompartmentSpec> compartments = new();
    public List<HullPlaceSpec> places = new();

    [Unsaved] HullPlan? plan;

    /// <summary>The plan, read once.</summary>
    public HullPlan Plan => plan ??= Read();

    HullPlan Read()
    {
        var pieceMarks = new Dictionary<char, bool>();
        foreach (HullPieceSpec piece in pieces)
            if (piece.Mark != '\0') pieceMarks[piece.Mark] = piece.thing != null && typeof(Building_Door).IsAssignableFrom(piece.thing.thingClass);
        var hatchMarks = hatches.Where(static h => h.Mark != '\0').ToDictionary(static h => h.Mark, static h => h.key);
        return HullPlanRule.Parse(rows, pieceMarks, hatchMarks,
            compartments.Select(static c => new HullCompartmentInput(c.key, c.columns, c.rows, c.outsidePart)).ToList(),
            places.Select(static p => new HullPlaceInput(p.label, p.kind, p.columns, p.rows)).ToList());
    }

    /// <summary>The piece written with a mark, or null.</summary>
    public HullPieceSpec? PieceFor(char mark) => pieces.FirstOrDefault(piece => piece.Mark == mark);

    /// <summary>The hatch written with a mark, or null.</summary>
    public HullHatchSpec? HatchFor(char mark) => hatches.FirstOrDefault(hatch => hatch.Mark == mark);

    /// <summary>The hatch with a key, or null.</summary>
    public HullHatchSpec? Hatch(string key) => hatches.FirstOrDefault(hatch => hatch.key == key);

    public HullCompartmentSpec? Compartment(string key) => compartments.FirstOrDefault(c => c.key == key);

    /// <summary>Whether the player may lay this floor on the plan's free floor (SH11): only the plan's own floors.</summary>
    public bool Allows(TerrainDef terrain) => terrain == floor || floors.Contains(terrain);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (floor == null) yield return "a hull plan with no floor";
        var marks = new HashSet<char>();
        foreach (HullPieceSpec piece in pieces)
        {
            if (piece.mark.Length != 1) yield return $"a piece's mark '{piece.mark}' is not one character";
            else if (piece.Mark == HullPlan.Floor) yield return "a piece is marked '.', which is free floor";
            else if (!marks.Add(piece.Mark)) yield return $"the mark '{piece.mark}' is used twice";
            if (piece.thing == null) yield return $"the piece '{piece.mark}' names no thing";
            else if (piece.thing.building is { } building && building.IsDeconstructible) yield return $"the piece {piece.thing.defName} can be taken down, and a fixed piece never is";
            if (piece.turns is < 0 or > 3) yield return $"the piece '{piece.mark}' has turns {piece.turns}, not 0 to 3";
        }
        foreach (HullHatchSpec hatch in hatches)
        {
            if (hatch.mark.Length != 1) yield return $"a hatch's mark '{hatch.mark}' is not one character";
            else if (!marks.Add(hatch.Mark)) yield return $"the mark '{hatch.mark}' is used twice";
            if (string.IsNullOrEmpty(hatch.key)) yield return $"the hatch '{hatch.mark}' leads nowhere (no key)";
        }
        foreach (string problem in Plan.Problems) yield return "hull plan " + problem;
    }
}
