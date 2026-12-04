using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// Favours owed (Radio 0.159.0; docs/development/radio-help-and-favours.md): goodwill earned by helping a faction that has no room under the game's
/// limit is remembered, and every <see cref="Worth"/> of it is one trader caravan sent for nothing. Game-free, for its tests. The figures are the
/// agent's, authored [A], for the owner to revise.
/// </summary>
public static class FavourRule
{
    /// <summary>The most goodwill the game lets a faction hold.</summary>
    public const int MostGoodwill = 100;
    /// <summary>The remembered goodwill one favour is worth: what going to a town in person earns, so a journey at the limit earns a whole one.</summary>
    public const int Worth = WorldRule.RunnerGoodwill;
    /// <summary>The most favours a faction owes at once.</summary>
    public const int MostOwed = 3;

    /// <summary>How much of a gain has no room under the limit.</summary>
    public static int Over(int goodwill, int gain) => gain <= 0 ? 0 : Math.Max(0, Math.Min(gain, goodwill + gain - MostGoodwill));

    /// <summary>What is remembered after <paramref name="over"/> more.</summary>
    public static int Add(int remembered, int over) => Math.Min(MostOwed * Worth, Math.Max(0, remembered) + Math.Max(0, over));

    /// <summary>The whole favours owed for what is remembered.</summary>
    public static int Owed(int remembered) => Math.Max(0, remembered) / Worth;

    /// <summary>What is left once a favour is asked for.</summary>
    public static int Spend(int remembered) => Math.Max(0, remembered - Worth);

    /// <summary>What is left to pay of a price once a favour has paid what it is worth (Radio 0.204.0).</summary>
    public static int LeftToPay(int price) => Math.Max(0, price - Worth);

    /// <summary>What going in person still earns after <paramref name="paid"/> was earned by radio: the two together never earn more than going alone.</summary>
    public static int StillEarned(int paid) => Math.Max(0, WorldRule.RunnerGoodwill - Math.Max(0, paid));
}
