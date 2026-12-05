using System;
using System.Collections.Generic;
using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Identity;

/// <summary>
/// One kind of card in a person's Identity tab (Framework 0.472.0; docs/development/identity-cards.md, ID2): the identity card, a radio licence, a
/// friend by letter, and whatever another mod adds. What XML cannot say is its <see cref="workerClass"/>, which finds the cards a person has of this
/// kind and paints their fronts. A mod adds a kind with this Def and a small worker, and never touches the tab (docs/modding/identity-cards.md).
/// </summary>
public class PhobosIdentityCardDef : Def
{
    public Type workerClass = typeof(PhobosIdentityCardWorker);
    /// <summary>Where its cards stand in the row, the lowest first. The identity card is 0; ours go up in tens, so another mod's can stand between.</summary>
    public int order = 100;
    /// <summary>Whether a person not of the colony can carry it at all. Their cards are read only once somebody has looked through their things.</summary>
    public bool strangersToo = true;
    /// <summary>Whether this card's back ends with a line for each other card the person carries (the identity card's, ID6).</summary>
    public bool listsOtherCards;

    [Unsaved] PhobosIdentityCardWorker? worker;

    public PhobosIdentityCardWorker Worker
    {
        get
        {
            if (worker != null) return worker;
            worker = DefWorkers.Make<PhobosIdentityCardWorker>(workerClass, typeof(PhobosIdentityCardWorker));
            worker.Def = this;
            return worker;
        }
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<PhobosIdentityCardWorker>(workerClass) is { } workerProblem) yield return workerProblem;
    }
}

/// <summary>
/// What finds and draws one kind of card (Framework 0.472.0, ID2). Asked through <see cref="OthersCode"/>, so one that throws rests until a save is
/// loaded again and the rest of the tab goes on. Read only: a worker never changes the game while it is asked for cards or a picture.
/// </summary>
public class PhobosIdentityCardWorker
{
    public PhobosIdentityCardDef Def = null!;

    /// <summary>
    /// The cards this person has of this kind, added to <paramref name="into"/>: none when there is nothing to say (ID3), or an empty sleeve
    /// (<see cref="IdentityCard.Empty"/>) where an empty slot says something itself. <paramref name="ours"/> is whether they are the colony's own.
    /// </summary>
    public virtual void Cards(Pawn pawn, bool ours, List<IdentityCard> into)
    {
    }

    /// <summary>
    /// A card's front picture, <see cref="CardLandscape.Width"/> by <see cref="CardLandscape.Height"/>, bottom row first; painted once and kept
    /// (ID4). The usual front is the landscape at the card's tile, seeded by its seed, at its hour, on its stock and in its tint.
    /// </summary>
    public virtual Color[] Paint(IdentityCard card)
    {
        Color[] pixels = CardLandscape.Pixels(card.Seed, card.Tile, card.Tick);
        if (card.Tint is { } tint) CardLandscape.Tint(pixels, tint, IdentityCard.TintShare);
        (_, _, Color edge, int width) = PaperStock.Of(card.Tech, card.Tint ?? Color.grey, card.Gilt);
        CardLandscape.Border(pixels, edge, width + 2);
        return pixels;
    }

    /// <summary>
    /// The first time somebody of the colony reads a stranger's cards (ID11 to ID14): what this kind makes of it, such as a line in a log or a
    /// letter. Once for each stranger; never for the colony's own people.
    /// </summary>
    public virtual void FirstRead(Pawn pawn, Pawn? reader)
    {
    }
}

/// <summary>One line of a card's back: what it is, and what it says.</summary>
public readonly record struct IdentityLine(string Label, string Value);

/// <summary>A mark on a card's front: an icon, its colour, and what the mouse over it says (a xenotype, an ideology, a title).</summary>
public readonly record struct IdentityMark(Texture2D Icon, Color Colour, string Tip)
{
    /// <summary>
    /// The Def whose <c>Icon</c> it shows, where it has one (Framework 0.473.0, KS5): a card kept in somebody's personal effects keeps its marks by
    /// this Def, and drops a mark without one.
    /// </summary>
    public Def? Source { get; init; }
}

/// <summary>
/// One card in somebody's Identity tab (Framework 0.472.0): what its front shows and what its back says. Made fresh each time the tab's cards are
/// gathered, and never saved.
/// </summary>
public sealed class IdentityCard
{
    /// <summary>How far a card's tint lies over its picture (agent's figure).</summary>
    public const float TintShare = 0.18f;

    public PhobosIdentityCardDef Def = null!;
    /// <summary>What its picture is kept by: the same key, the same picture, for the whole session. Unique among all cards.</summary>
    public string Key = "";
    /// <summary>The card's name, on its front's top edge and in the row: "Identity card", "Radio licence".</summary>
    public string Title = "";
    /// <summary>The words large on the front: a name, a callsign.</summary>
    public string Headline = "";
    /// <summary>A line under them, smaller: a grid locator, a faction.</summary>
    public string Subline = "";
    /// <summary>An empty sleeve, showing only <see cref="Subline"/>: "no licence yet" (ID3).</summary>
    public bool Empty;
    /// <summary>What the usual picture is drawn from: a seed, a place, an hour (a tick), and the paper by a tech level.</summary>
    public int Seed;
    public PlanetTile Tile = PlanetTile.Invalid;
    public int Tick;
    public TechLevel Tech = TechLevel.Industrial;
    public bool Gilt;
    public Color? Tint;
    /// <summary>When it was issued, as ticks since the world began; -1 for no date. The identity card's back names it (ID6).</summary>
    public long IssuedAt = -1;
    public readonly List<IdentityMark> Marks = new();
    public readonly List<IdentityLine> Back = new();
    /// <summary>
    /// Whatever its worker wants again when it paints the front. Never kept in somebody's personal effects (Framework 0.473.0, KS5): a worker's
    /// <see cref="PhobosIdentityCardWorker.Paint"/> must work without it.
    /// </summary>
    public object? Data;
    /// <summary>
    /// Done to the front after its worker paints it, by the tab, for every kind of card (Framework 0.473.0; docs/development/identity-keepsakes-and-duplicates.md):
    /// turned over left to right (a copy's papers, DU1), fine cracks from 0 to 1 (a copy's hidden fault, DU3), and the colour taken out (a dead
    /// person's card kept, KS9).
    /// </summary>
    public bool Mirrored;
    public float Cracks;
    public bool Muted;
}
