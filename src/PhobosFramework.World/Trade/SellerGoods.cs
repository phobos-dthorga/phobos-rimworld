using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Phobos.Framework.Rules;
using Phobos.Logging;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Trade;

/// <summary>
/// The one place that reads what a town has for sale (Framework 0.945.2; test row 916's fault of 27 Dec 2026). The goods can be any mod's, and reading them
/// runs that mod's code: the game makes the stock when it is first asked for, and asks each thing its price and its name. So a broken one can throw, and
/// whoever goes from town to town, or is in the middle of something else, must not be stopped by it. <see cref="Ask"/> guards a question about one seller,
/// and <c>ReadEachRule</c> (in Signals and Society, the one mod that reads goods one by one) with <see cref="PassedOver(PhobosLog, string, Settlement, Thing, Exception, string, int)"/> guards each thing within it.
/// <para>Nothing is hidden: the first of each in a session is one red error, in full, for each place in the code that asks. Later ones are left out in the
/// same way and not said again.</para>
/// </summary>
public static class SellerGoods
{
    /// <summary>
    /// Asks something of what a seller holds: its stock as it is now, silver and people among it, which the game makes here if it has none. The answer, or
    /// nothing with no seller, or where the goods cannot be read. It never throws.
    /// </summary>
    /// <param name="asker">Who asks, for the log: "Trade net".</param>
    /// <param name="when">Asked of the seller first, under the same guard: where it says no, no stock is made and there is no answer.</param>
    public static T? Ask<T>(Settlement_TraderTracker? seller, PhobosLog log, string asker, Func<List<Thing>, T?> question, Func<Settlement_TraderTracker, bool>? when = null,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        if (seller == null) return default;
        try
        {
            return when?.Invoke(seller) == false ? default : question(seller.StockListForReading);
        }
        catch (Exception fault)
        {
            // Mostly the game making the stock. It is left empty then, so the game makes another when it is next asked.
            log.ErrorOnce(asker + ": what " + seller.settlement.Label + " has for sale could not be read, so it is left out and the rest goes on: " + fault, file, line);
            return default;
        }
    }

    /// <summary>For <see cref="Ask"/>: only a seller that has a kind of trader and can trade now.</summary>
    public static bool Trading(Settlement_TraderTracker seller) => seller is { TraderKind: not null, CanTradeNow: true };

    /// <summary>What a thing for sale is: a packed building's own Def, or the thing's. An empty crate is nothing, and throws saying so.</summary>
    public static ThingDef GoodOf(Thing thing) => (thing.GetInnerIfMinified() ?? throw new InvalidOperationException("The crate has nothing packed in it.")).def;

    /// <summary>One thing in a town's goods could not be read and is passed over: logged in full the first time, with the mod it is from.</summary>
    public static void PassedOver(PhobosLog log, string asker, Settlement town, Thing thing, Exception fault, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0) =>
        PassedOver(log, asker, thing.ThingID + " in the goods of " + town.Label, thing.def, fault, file, line);

    /// <summary>The same for anything else read beside a town's goods, such as what it would pay for a good; <paramref name="what"/> says what was read.</summary>
    public static void PassedOver(PhobosLog log, string asker, string what, Def def, Exception fault, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0) =>
        log.ErrorOnce(asker + ": " + what + " (" + (def.modContentPack?.Name ?? "no mod named") + ") could not be read, so it is passed over: " + fault, file, line);
}
