using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A wire antenna packed up to be moved (Radio 0.154.0; the owner's word of 3 Dec 2026, for a quieter spot, camps and gravships): the game's
/// own packed building, drawn as the mast its wire hangs from standing in a one-cell crate. The game would shrink the antenna's whole
/// length to one cell, and the crate with it, which leaves nothing to see of a wire 80 cells long.
/// </summary>
public class PackedWireAntenna : MinifiedThing
{
    /// <summary>The mast's height in the crate, in cells: the game's own largest for something packed.</summary>
    const float MastCells = MaxMinifiedGraphicSize;

    public override Graphic Graphic
    {
        get
        {
            if (cachedGraphic != null) return cachedGraphic;
            string path = InnerThing is Building_PhobosDipole dipole ? dipole.MastPath : Building_PhobosDipole.StandardMastPath;
            Texture2D? mast = ContentFinder<Texture2D>.Get(path, reportFailure: false);
            float width = mast == null ? MastCells / 2f : MastCells * mast.width / mast.height;
            return cachedGraphic = GraphicDatabase.Get<Graphic_Single>(path, ShaderDatabase.Cutout, new Vector2(width, MastCells), Color.white);
        }
    }

    protected override Graphic LoadCrateFrontGraphic() =>
        GraphicDatabase.Get<Graphic_Single>("Things/Item/Minified/CrateFront", ShaderDatabase.Cutout, Vector2.one * (MaxMinifiedGraphicSize * CrateToGraphicScale), Color.white);
}
