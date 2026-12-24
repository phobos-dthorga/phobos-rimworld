using System.Collections.Generic;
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
    public static Texture2D Front(QslCard card)
    {
        string key = (card.Settlement?.ID ?? -1) + ":" + card.Tick;
        Texture2D front = pictures.Get(key, () =>
        {
            painting = true;
            return CardLandscape.Texture(Pixels(card));
        });
        if (Seen.On) NotePainted(key);
        painting = false;
        return front;
    }

    /// <summary>For test row 750: whether the last picture asked for was painted, and how often the card being watched was shown and painted. Kept only while notes are taken.</summary>
    static bool painting;
    static string watched = "";
    static int shown, painted;

    /// <summary>One card at a time is watched through a few hundred frames of being shown: painted once, it was painted at the first of them only.</summary>
    static void NotePainted(string key)
    {
        if (watched.Length == 0 && painting) (watched, shown, painted) = (key, 0, 0);
        if (key != watched) return;
        shown++;
        if (painting) painted++;
        if (shown < 300) return;
        if (Seen.WantsResult("radio.qsl-card-painted", painted == 1))
            Seen.Result("radio.qsl-card-painted", painted == 1, null, null, null, new[] { new KeyValuePair<string, double>("shown", shown), new KeyValuePair<string, double>("painted", painted) });
        watched = "";
    }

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
