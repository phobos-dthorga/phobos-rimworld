using System;

namespace Phobos.Framework.Rules;

/// <summary>A store's stone in kilograms: how much of it was broken to one size, and all of it. What is used comes out of both alike.</summary>
public readonly record struct SizedStock(double Sized, double Held)
{
    public double Share => Held <= 0 ? 0 : Math.Clamp(Sized / Held, 0, 1);

    /// <summary>The store holds this much now: what has gone was as mixed as the rest. What came by another way was not crushed.</summary>
    public SizedStock At(double held) => held <= 0 ? default : new SizedStock(held < Held ? Share * held : Math.Min(Sized, held), held);

    public SizedStock With(double kilograms, bool sized) => new(Sized + (sized ? kilograms : 0), Held + kilograms);
}

/// <summary>When crushed stone counts in a kiln, game-free (HM255 of docs/development/machines-and-chemistry/heavy-lifts.md). Both shares are authored.</summary>
public static class SizedRule
{
    /// <summary>From half of the store, and then down to this much, so it does not switch with every load.</summary>
    public const double From = 0.5, Until = 0.4;

    public static bool Counts(SizedStock stock, bool now) => stock.Share >= (now ? Until : From);
}
