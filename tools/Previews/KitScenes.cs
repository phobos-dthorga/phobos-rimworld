using System.Linq;
using Phobos.Framework.Kit;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>Every piece of the UI kit, as the kit's gallery shows it, each a picture of its own.</summary>
public sealed class KitScenes : IScenes
{
    const float Edge = 14f;

    public void Add(SceneList scenes)
    {
        // The map piece draws the planet itself, which is not here.
        foreach (KitGalleryPiece piece in KitGallery.Pieces.Where(p => p.Key != "map"))
        {
            scenes.Part("kit-" + piece.Key, piece.LabelKey.Translate(), new Vector2(KitGallery.Width + 2f * Edge, piece.Height + 2f * Edge),
                rect => KitGallery.DrawPiece(rect.ContractedBy(Edge), piece));
        }
    }
}
