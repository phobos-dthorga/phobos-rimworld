using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;

// Not "Phobos.Framework.UI": a namespace named UI would hide the game's Verse.UI class.
namespace Phobos.Framework.Interface;

/// <summary>
/// What a faction's cards and papers are made of, by its tech level (<see cref="CardArtRule.Stock"/>): hide, parchment, card or something that shines, with the ink that
/// shows on it and an edge; a gilt edge for a faction with royal titles. Moved from the radio into the Framework at 0.472.0, for the Identity cards (ID15).
/// <para>Framework 0.530.0: the colours are <see cref="PaperRule"/>'s standards, held to <see cref="ContrastRule"/> by the tests, with a pen and postmark inks of
/// their own; an edge from a faction's colour is moved only as far as it must be to show on the sheet.</para>
/// </summary>
public static class PaperStock
{
    static readonly Color Gilt = new(0.86f, 0.68f, 0.20f);

    public static (Color Paper, Color Ink, Color Edge, int EdgeWidth) Of(TechLevel tech, Color colour, bool gilt)
    {
        PaperStandard standard = Standard(tech, colour, gilt);
        return (ToColour(standard.Paper), ToColour(standard.Ink), ToColour(standard.Edge), standard.EdgeWidth);
    }

    /// <summary>The whole standard for a faction's papers: sheet, ink, pen, postmark inks and edge.</summary>
    public static PaperStandard Standard(TechLevel tech, Color colour, bool gilt)
    {
        PaperStandard standard = PaperRule.Of(CardArtRule.Stock((int)tech));
        if (gilt) return PaperRule.Edged(standard, ToRgb(Gilt), 3);
        return ReferenceEquals(standard, PaperRule.Card) ? PaperRule.Edged(standard, ToRgb(colour), standard.EdgeWidth) : standard;
    }

    public static Color ToColour(Rgb rgb, float alpha = 1f) => new(rgb.R, rgb.G, rgb.B, alpha);

    public static Rgb ToRgb(Color colour) => new(colour.r, colour.g, colour.b);
}
