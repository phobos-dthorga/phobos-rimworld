using System;
using Phobos.Framework.Rules;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// Our wind on another author's own parachute drops (D'thorga Framework 0.857.0; docs/development/c130-airdrops-beside-ours.md, "Our rules on
/// his drops"): which of his loads come down under a canopy, and how much wider than he scatters them ours would. Game-free.
/// </summary>
public static class AuthorDropRule
{
    /// <summary>
    /// The load one of his kinds of drop is to us, or null when the wind leaves it alone: anything let go without a parachute, his flares, and
    /// any kind added later that is not known here. The names are his DropKind's.
    /// </summary>
    public static ParachuteLoad? Load(string? kind, bool parachutes) => !parachutes ? null : kind switch
    {
        "Pawns" => ParachuteLoad.Person,
        "Cargo" => ParachuteLoad.Bundle,
        "Vehicle" => ParachuteLoad.Vehicle,
        _ => null,
    };

    /// <summary>
    /// How far a load may be moved beyond the spot he picked, cells, so that at the farthest it lands as far from its aim as ours would
    /// (<see cref="ParachuteRule.ScatterCells"/>): our scatter for this drift, less near a drop zone marker, with his own already in it. None
    /// when his is the wider, as in still air.
    /// </summary>
    public static double MoreScatter(double driftCells, double markerShare, double hisCells) =>
        Math.Max(0, ParachuteRule.ScatterCells(driftCells) * Math.Max(0, markerShare) - Math.Max(0, hisCells));
}
