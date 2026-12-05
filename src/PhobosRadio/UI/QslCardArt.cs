using Phobos.Framework.Interface;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A QSL card's front picture (Radio 0.59.0; docs/development/radio-qsl-cards.md, part B): the station's home as a layered landscape, the
/// sky at the hour of the contact. Since Radio 0.228.0 the painting is the Framework's <see cref="CardLandscape"/> (docs/development/identity-cards.md,
/// ID15), the same pictures as before; this picks the seed, the tile and the hour, and paints a ship's card itself.
/// <para>Cost: one picture a card (256 by 176 pixels, about 180 KB), painted the first time the card is shown and kept for the session, at
/// most <see cref="CardPictures.Kept"/> of them; nothing saved, nothing per frame but drawing the picture.</para>
/// </summary>
public static class QslCardArt
{
    public const int Width = CardLandscape.Width;
    public const int Height = CardLandscape.Height;

    static readonly CardPictures pictures = new();

    /// <summary>The card's front picture, painted on first use.</summary>
    public static Texture2D Front(QslCard card) =>
        pictures.Get((card.Settlement?.ID ?? -1) + ":" + card.Tick, () => CardLandscape.Texture(Pixels(card)));

    /// <summary>The card's front as pixels, <see cref="Width"/> by <see cref="Height"/>, bottom row first (Radio 0.133.0: an SSTV picture of a
    /// place starts from them, as the texture is not kept readable).</summary>
    public static Color[] Pixels(QslCard card)
    {
        // Radio 0.182.0: a ship's card shows her, not a place.
        if (card.Kind == QslContact.Ship)
        {
            float[] ship = QslShipArt.Paint(GenText.StableStringHash(card.Call), Width, Height);
            var painted = new Color[Width * Height];
            for (int i = 0; i < painted.Length; i++) painted[i] = new Color(ship[i * 3], ship[i * 3 + 1], ship[i * 3 + 2]);
            return painted;
        }
        int seed = card.Settlement?.ID ?? card.Tick;
        // Radio 0.70.0: a rare station has no settlement; its card keeps its tile.
        PlanetTile tile = card.Settlement?.Tile ?? (card.TileId >= 0 ? new PlanetTile(card.TileId, Find.WorldGrid.Surface) : PlanetTile.Invalid);
        return CardLandscape.Pixels(seed, tile, card.Tick);
    }
}
