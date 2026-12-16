using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Crossing another's land (the passage treaty; docs/development/territories.md, PA1 to PA12), game-free: what a step costs a traveller crossing land
/// whose holder has granted it no passage. Two parts, both lifted by passage: each step on their land takes <see cref="TerritoryFigures.crossingSlower"/>
/// longer (keeping off their roads and round their posts), and each entry into their land, from land that is not theirs, waits
/// <see cref="TerritoryFigures.borderWaitHours"/> at the border. Nothing is rolled: the land and the treaties decide it.
/// <para>Cost: a few arithmetic operations a step, no allocation.</para>
/// </summary>
public static class CrossingRule
{
    /// <summary>Who a step's land is to a traveller: free to cross, or land that charges the crossing.</summary>
    public enum Land : byte
    {
        /// <summary>Nobody's land, its own, or land whose holder grants it passage.</summary>
        Free,
        /// <summary>Another's land with no passage for it.</summary>
        Charged,
    }

    /// <summary>
    /// The ticks a step takes: <paramref name="ticks"/> as the game worked them out, longer by the slower share on charged land, and the border wait on
    /// top where the step enters charged land from land of another holder (<paramref name="entering"/>). Never less than the step's own.
    /// </summary>
    public static int Ticks(int ticks, Land end, bool entering, float slower, int waitTicks)
    {
        if (ticks <= 0 || end != Land.Charged) return ticks;
        double longer = ticks * (1 + Math.Max(0f, slower));
        if (entering) longer += Math.Max(0, waitTicks);
        return (int)Math.Min(int.MaxValue, Math.Ceiling(Math.Round(longer, 6)));
    }

    /// <summary>
    /// The land a step ends on, to a traveller of <paramref name="traveller"/>: free where nobody holds it (<paramref name="holder"/> below 0), where
    /// the traveller holds it, or where its holder grants passage; charged otherwise.
    /// </summary>
    public static Land Of(int traveller, int holder, bool passage) => holder < 0 || holder == traveller || passage ? Land.Free : Land.Charged;

    /// <summary>Whether a step enters charged land from elsewhere: its start held by someone else, or by nobody, or off the land altogether.</summary>
    public static bool Entering(int startHolder, int endHolder) => startHolder != endHolder;
}
