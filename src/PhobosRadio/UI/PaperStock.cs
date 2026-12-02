using Phobos.Radio.Physics;
using RimWorld;
using UnityEngine;

namespace Phobos.Radio.UI;

/// <summary>
/// What a faction's cards and papers are made of, by its tech level (<see cref="QslArtRule.Stock"/>): hide, parchment, card or something that shines, with the ink that
/// shows on it and an edge; a gilt edge for a faction with royal titles.
/// </summary>
public static class PaperStock
{
    public static (Color Paper, Color Ink, Color Edge, int EdgeWidth) Of(TechLevel tech, Color colour, bool gilt)
    {
        (Color paper, Color ink, Color edge, int width) = QslArtRule.Stock((int)tech) switch
        {
            QslStock.Hide => (new Color(0.36f, 0.25f, 0.16f), new Color(0.95f, 0.90f, 0.80f), new Color(0.22f, 0.14f, 0.08f), 3),
            QslStock.Parchment => (new Color(0.86f, 0.79f, 0.62f), new Color(0.20f, 0.15f, 0.10f), new Color(0.55f, 0.42f, 0.25f), 2),
            QslStock.Glossy => (new Color(0.08f, 0.12f, 0.16f), new Color(0.85f, 0.95f, 1f), new Color(0.20f, 0.80f, 0.90f), 2),
            _ => (new Color(0.93f, 0.93f, 0.90f), new Color(0.12f, 0.12f, 0.14f), colour, 2),
        };
        return gilt ? (paper, ink, new Color(0.86f, 0.68f, 0.20f), 3) : (paper, ink, edge, width);
    }
}
