using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Every town's price factors by family of goods (world industry slice 2, piece 1; Radio 0.519.0; docs/development/world-industry-slice-2.md): <b>the one
/// place a regional price is asked for</b>, held by the <c>goods-price</c> code guard. The table is the Framework's <see cref="GoodsPriceTable"/>, kept in
/// world industry's saved book and built once a quadrum after its deliveries (<see cref="Build"/>).
/// <para><b>Piece 1 moves nothing</b>: the Ledger's Industry page shows the factors; no trade window, stock or silver reads them until piece 2.</para>
/// <para>Cost: nothing per tick or frame. Once a quadrum, 469 towns by 20 families of small sums. <see cref="Factor"/> is one array read.</para>
/// </summary>
public static class GoodsPrices
{
    /// <summary>RimPacts' package ID: with it on, our prices and silver stand down, since two layers would count one famine twice (slice 2's plan).</summary>
    public const string RimPactsId = "wowgag.rimpacts";

    static bool? rimPacts;

    /// <summary>Whether RimPacts is active, asked once a session.</summary>
    public static bool RimPacts => rimPacts ??= ModsConfig.IsActive(RimPactsId);

    /// <summary>The setting's span: how far prices may move down and up.</summary>
    public static GoodsPriceSpan Span => GoodsPriceRule.Span(RadioMod.Settings.economyPriceSpan);

    /// <summary>Whether prices stand down: world industry off, the strength at none, or RimPacts on.</summary>
    public static bool StandDown => !WorldIndustry.Enabled || RadioMod.Settings.economyPriceSpan == GoodsPriceStrength.None || RimPacts;

    static GoodsPriceTable? Table => GameComponent_PhobosIndustry.Current?.world.Prices;

    /// <summary>A town's factor for a family by its index in <see cref="GoodsFamilies.Figures"/>: 1 where prices stand down or nothing is known.</summary>
    public static double Factor(string town, int family) => StandDown || Table is not { } table ? 1.0 : table.Factor(town, family);

    /// <summary>A town's factors in the families' order, for the Ledger's snapshot of what was heard; none where nothing is known.</summary>
    internal static double[]? Of(string town) => Table?.Of(town);

    /// <summary>World industry's step 4, after the deliveries: every summed town's prices a third of the way to its own goods' target.</summary>
    internal static void Build(GameComponent_PhobosIndustry store)
    {
        IReadOnlyList<GoodsFamilyFigures> families = GoodsFamilies.Figures;
        store.world.UpdatePrices(families, Span);
    }

    /// <summary>World industry turned off: the table is cleared, so prices return to the game's at once and enter again a third of the way a quadrum.</summary>
    internal static void Clear(GameComponent_PhobosIndustry store) => store.world.Prices.Clear();
}
