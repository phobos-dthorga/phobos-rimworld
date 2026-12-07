using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// One standard of paper (Framework 0.530.0; docs/development/readable-colours.md): the sheet, the ink its words are typed in, the pen its
/// signature is written with, the inks its postmarks are stamped in, and its edge. Every ink on it is held to <see cref="ContrastRule"/>'s figures
/// by the tests, at the faintest share it is ever drawn at (<see cref="PaperRule"/>'s shares), so a new standard that cannot be read fails the gate.
/// </summary>
public sealed record PaperStandard(string Name, Rgb Paper, Rgb Ink, Rgb Pen, IReadOnlyList<Rgb> Marks, Rgb Edge, int EdgeWidth);

/// <summary>
/// The standards papers are made in (Framework 0.530.0): a few, so letters, cards and papers are not all alike, each readable. A faction's
/// stock follows its tech level (<see cref="CardArtRule.Stock"/>): hide, parchment, card or something that shines; a home of the player's
/// types on typing paper. Colours authored [A]; the light stocks keep the dark inks they always had, the dark ones (hide, glossy) now write
/// and stamp in light inks, which they lacked (the owner, 7 Dec 2026: signatures and postmarks were lost on a dark sheet).
/// </summary>
public static class PaperRule
{
    /// <summary>The faintest share each kind of ink is drawn at [authored]: the words' quieter lines, a signature, a postmark's thinnest ink, the rule under the heading.</summary>
    public const float QuietShare = 0.75f, PenShare = 0.85f, FaintestMarkShare = 0.62f, RuleShare = 0.35f;

    static readonly Rgb[] DarkMarks = { new(0.10f, 0.12f, 0.26f), new(0.34f, 0.07f, 0.09f), new(0.07f, 0.07f, 0.08f) };

    public static readonly PaperStandard Hide = new("Hide", new Rgb(0.36f, 0.25f, 0.16f), new Rgb(0.95f, 0.90f, 0.80f), new Rgb(0.96f, 0.92f, 0.82f),
        new[] { new Rgb(0.96f, 0.92f, 0.82f), new Rgb(0.99f, 0.80f, 0.45f), new Rgb(1f, 0.72f, 0.62f) }, new Rgb(0.22f, 0.14f, 0.08f), 3);

    public static readonly PaperStandard Parchment = new("Parchment", new Rgb(0.86f, 0.79f, 0.62f), new Rgb(0.20f, 0.15f, 0.10f), DarkMarks[0], DarkMarks,
        new Rgb(0.55f, 0.42f, 0.25f), 2);

    /// <summary>Card: its edge is the faction's own colour, given when drawn (<see cref="Edged"/>).</summary>
    public static readonly PaperStandard Card = new("Card", new Rgb(0.93f, 0.93f, 0.90f), new Rgb(0.12f, 0.12f, 0.14f), DarkMarks[0], DarkMarks,
        new Rgb(0.45f, 0.45f, 0.45f), 2);

    public static readonly PaperStandard Glossy = new("Glossy", new Rgb(0.08f, 0.12f, 0.16f), new Rgb(0.85f, 0.95f, 1f), new Rgb(0.70f, 0.90f, 1f),
        new[] { new Rgb(0.45f, 0.88f, 0.95f), new Rgb(0.85f, 0.95f, 1f), new Rgb(1f, 0.80f, 0.40f) }, new Rgb(0.20f, 0.80f, 0.90f), 2);

    /// <summary>What a home of the player's types on, and anybody whose people have no stock of their own (the owner's example of a good letter, 7 Dec 2026).</summary>
    public static readonly PaperStandard Typing = new("Typing", new Rgb(0.914f, 0.875f, 0.776f), new Rgb(0.169f, 0.149f, 0.125f), DarkMarks[0], DarkMarks,
        new Rgb(0.70f, 0.64f, 0.52f), 1);

    /// <summary>Every standard, for the tests and for anyone listing them.</summary>
    public static IReadOnlyList<PaperStandard> All { get; } = new[] { Hide, Parchment, Card, Glossy, Typing };

    /// <summary>A stock's standard.</summary>
    public static PaperStandard Of(CardStock stock) => stock switch
    {
        CardStock.Hide => Hide,
        CardStock.Parchment => Parchment,
        CardStock.Glossy => Glossy,
        _ => Card,
    };

    /// <summary>
    /// The standard with an edge from elsewhere (a faction's colour, a gilt edge), moved only as far as it must be to show on the sheet
    /// (<see cref="ContrastRule.Lines"/>).
    /// </summary>
    public static PaperStandard Edged(PaperStandard standard, Rgb edge, int width) =>
        standard with { Edge = ContrastRule.Readable(edge, standard.Paper, ContrastRule.Lines), EdgeWidth = width };
}
