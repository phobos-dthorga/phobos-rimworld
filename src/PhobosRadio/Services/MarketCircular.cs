using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The market circular (Radio 0.315.0; docs/development/radio-mail-answers.md, MA51): asked of a town on the Ask page, and best as a standing order once a week, it lists the
/// best prices among the towns it trades with: where the home's own goods fetch most, and where things are cheapest. Every town in it has its prices kept, as if it had sent
/// them itself, so Compare has them too. The towns it trades with are itself and the friendly towns with a trader within <see cref="TradeTiles"/> of it, the nearest
/// <see cref="MostTowns"/> [A, a simplification of trade routes].
/// <para>A town whose goods cannot be read is left out and the rest are sent (Radio 0.572.2): <see cref="TownPrices.Read"/> never throws.</para>
/// <para>Cost: at each answer (once a week for a standing order), the trader's stock of each of a few towns, as a list of prices is worked out for one town.</para>
/// </summary>
public static class MarketCircular
{
    /// <summary>How far the towns it trades with are, in world tiles; how many at most; how many lines each way [A].</summary>
    public const float TradeTiles = 12f;
    public const int MostTowns = 5, MostLines = 8;

    /// <summary>The towns a town trades with, itself first: friendly to the colony and to it, with a trader that can trade now.</summary>
    public static List<Settlement> TradesWith(Settlement town) => Find.WorldObjects.Settlements
        .Where(other => other.Faction is { IsPlayer: false } faction && !faction.HostileTo(Faction.OfPlayer) && (other == town || !faction.HostileTo(town.Faction))
            && TownPrices.Refusal(other) == null && WorldPlaces.SameLayer(other.Tile, town.Tile) && WorldPlaces.TilesApart(other.Tile, town.Tile) <= TradeTiles)
        .OrderBy(other => other == town ? -1f : WorldPlaces.TilesApart(other.Tile, town.Tile)).Take(MostTowns).ToList();

    /// <summary>Why a town can send no circular: none of the towns near it trades.</summary>
    public static string? Refusal(Settlement town) => TradesWith(town).Count == 0 ? "PhobosRadioCircular_NoTrade".Translate(town.LabelCap.Named("TOWN")).Resolve() : null;

    internal static void Answered(SatelliteMailItem item, Map home, Settlement town, string words)
    {
        var sheets = new List<PriceSheet>();
        foreach (Settlement other in TradesWith(town))
        {
            if (TownPrices.Read(home, other) is not { } sheet) continue;
            TownPrices.Keep(sheet);
            sheets.Add(sheet);
        }
        string subject = "PhobosRadioCircular_Subject".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (sheets.Count == 0)
        {
            PhobosMail.Deliver(RadioMail.Brought(item, CircularDefOf.PhobosRadio_Circular, town, home.Parent, item.ReplyBits, subject,
                "PhobosRadioCircular_None".Translate(town.LabelCap.Named("TOWN")).Resolve()));
            return;
        }
        // For each thing, the town that pays most for it, and the one that asks least.
        IEnumerable<(PriceLine Line, Settlement Town)> Lines(bool buying) => sheets.SelectMany(sheet => sheet.Lines(buying).Select(line => (line, sheet.town!)));
        List<string> sell = Lines(false).GroupBy(static each => each.Line.thing).Select(static group => group.OrderByDescending(static each => each.Line.price).First())
            .OrderByDescending(static each => each.Line.price * System.Math.Max(1, each.Line.count)).Take(MostLines).Select(Line).ToList();
        List<string> buy = Lines(true).GroupBy(static each => each.Line.thing).Select(static group => group.OrderBy(static each => each.Line.price).First())
            .OrderByDescending(static each => each.Line.price * System.Math.Max(1, each.Line.count)).Take(MostLines).Select(Line).ToList();
        string none = "PhobosRadioCircular_Nothing".Translate().Resolve();
        string body = "PhobosRadioCircular_Words".Translate(sheets.Select(static sheet => sheet.town!.LabelCap.ToString()).ToCommaList(useAnd: true).Named("TOWNS"),
            (sell.Count > 0 ? string.Join("\n", sell) : none).Named("SELL"), (buy.Count > 0 ? string.Join("\n", buy) : none).Named("BUY")).Resolve();
        PhobosMail.Deliver(RadioMail.Brought(item, CircularDefOf.PhobosRadio_Circular, town, home.Parent, item.ReplyBits, subject, words + "\n\n" + body));
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioCircular_Log".Translate(town.Label.Named("TOWN")).Resolve());
        if (Seen.Wants("radio.market-circular"))
            Seen.Note("radio.market-circular", null, town.LabelCap, null, new[] { new KeyValuePair<string, double>("towns", sheets.Count), new KeyValuePair<string, double>("lines", sell.Count + buy.Count) });
    }

    static string Line((PriceLine Line, Settlement Town) each) => "PhobosRadioCircular_Line".Translate(each.Line.thing!.LabelCap.Named("THING"),
        TownPrices.Text(each.Line.price).Named("PRICE"), each.Town.LabelCap.Named("TOWN")).Resolve();
}

/// <summary>The market circular, asked of a town.</summary>
public class SatelliteMailCircular : SatelliteMailWorker
{
    public override string? Refusal(Map home, MapParent far) => far is Settlement town ? MarketCircular.Refusal(town) : null;
    public override void Answered(SatelliteMailItem item, Map home, Settlement town) => MarketCircular.Answered(item, home, town, Reply(home, town));
}

[DefOf]
public static class CircularDefOf
{
    public static PhobosMailKindDef PhobosRadio_Circular = null!;
    public static SatelliteMailDef PhobosRadio_AskCircular = null!;

    static CircularDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(CircularDefOf));
}
