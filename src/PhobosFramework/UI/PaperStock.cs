using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;

// Not "Phobos.Framework.UI": a namespace named UI would hide the game's Verse.UI class.
namespace Phobos.Framework.Interface;

/// <summary>
/// What a faction's cards and papers are made of, by its tech level (<see cref="CardArtRule.Stock"/>): hide, parchment, card or something that shines, with the ink that
/// shows on it and an edge; a gilt edge for a faction with royal titles. Moved from the radio into the Framework at 0.472.0, for the Identity cards (ID15).
/// </summary>
public static class PaperStock
{
    public static (Color Paper, Color Ink, Color Edge, int EdgeWidth) Of(TechLevel tech, Color colour, bool gilt)
    {
        (Color paper, Color ink, Color edge, int width) = CardArtRule.Stock((int)tech) switch
        {
            CardStock.Hide => (new Color(0.36f, 0.25f, 0.16f), new Color(0.95f, 0.90f, 0.80f), new Color(0.22f, 0.14f, 0.08f), 3),
            CardStock.Parchment => (new Color(0.86f, 0.79f, 0.62f), new Color(0.20f, 0.15f, 0.10f), new Color(0.55f, 0.42f, 0.25f), 2),
            CardStock.Glossy => (new Color(0.08f, 0.12f, 0.16f), new Color(0.85f, 0.95f, 1f), new Color(0.20f, 0.80f, 0.90f), 2),
            _ => (new Color(0.93f, 0.93f, 0.90f), new Color(0.12f, 0.12f, 0.14f), colour, 2),
        };
        return gilt ? (paper, ink, new Color(0.86f, 0.68f, 0.20f), 3) : (paper, ink, edge, width);
    }
}
