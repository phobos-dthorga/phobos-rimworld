using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Parties and ships carry real goods (world industry slice 2, piece 4, IN19; docs/development/world-industry-slice-2.md): what a party's town loads it
/// with as it sets out, what its load is worth when it arrives, what a lost load costs its buyer, and the mix of a coaster's holds. Every sum is
/// <see cref="GoodsManifestRule"/>'s; the book is <see cref="WorldIndustry.Book"/>'s. With world industry off, or before its first pass, nothing is
/// loaded and every party counts the old 150 silver, as before.
/// <para>Cost: nothing per tick. A party setting out (at most one an hour) looks up its two towns' deals and its town's spare; an arrival or a loss
/// reads one line.</para>
/// </summary>
public static class GoodsLoads
{
    static GoodsManifestFigures Figures => RadioRulesDef.Current.industryDeals.manifest;

    /// <summary>The figures the Framework's travellers weigh their stock by.</summary>
    internal static GoodsManifestFigures LoadFigures() => Figures;

    /// <summary>
    /// What a party from one town to another carries (IN19): its share of the deals between them, where it goes for them (<paramref name="forDeal"/>: piece 5
    /// sends parties where deals are due) and there are any; else part of its town's spare, less what its other parties on the road carry from it. Null with
    /// nothing to go by.
    /// </summary>
    internal static GoodsManifest? For(Settlement from, Settlement to, IEnumerable<WorldObject_PhobosRoadTraveller> onRoad, bool forDeal)
    {
        if (WorldIndustry.Book() is not { } world) return null;
        string seller = LivingEconomy.KeyOf(from), buyer = LivingEconomy.KeyOf(to);
        List<IndustryDeal> deals = forDeal ? world.Deals.Between(seller, buyer) : new List<IndustryDeal>();
        if (deals.Count > 0) return GoodsManifestRule.FromDeal(deals, Figures);
        if (WorldIndustry.TownOf(world, seller) is not { } town) return null;
        var carried = new Dictionary<string, double>(System.StringComparer.Ordinal);
        foreach (WorldObject_PhobosRoadTraveller party in onRoad)
        {
            if (party is not { Destroyed: false } || party.from != from || party.Goods is not { ForDeal: false } goods) continue;
            foreach (GoodsLoad load in goods.Loads) carried[load.Family] = (carried.TryGetValue(load.Family, out double had) ? had : 0.0) + load.Kilograms;
        }
        return GoodsManifestRule.FromSpare(town, GoodsFamilies.WorthPerKg, carried, Figures);
    }

    /// <summary>What a party's load is worth (IN19), or null where it carries none (an older save's, or world industry off): the economy counts the old 150 silver.</summary>
    internal static double? Worth(WorldObject_PhobosRoadTraveller party) => party is not WorldObject_PhobosShip && party.Goods is { Empty: false } goods ? goods.Silver : null;

    /// <summary>
    /// A party's load was lost on the road (robbed, struck or lost; IN19, IN22): a deal's load is missing at its buyer from this quadrum, passed on as any
    /// shortage, and told once in the radio log where the colony knows a town of it. A load from a town's spare was owed to nobody.
    /// </summary>
    internal static void Lost(WorldObject_PhobosRoadTraveller party)
    {
        if (party is WorldObject_PhobosShip || party.Goods is not { ForDeal: true, Empty: false } goods || party.to is not { } buyer
            || WorldIndustry.Book() is not { } world || GameComponent_PhobosEconomy.Current is not { } economy) return;
        List<IndustryShortfall> lost = GoodsManifestRule.Lost(goods, LivingEconomy.KeyOf(buyer), economy.Quadrum);
        if (world.Deals.PassOn(lost) == 0) return;
        if (LivingEconomy.Known(buyer) || party.from is { } seller && LivingEconomy.Known(seller))
        {
            string families = GoodsManifestRule.Leading(goods).Select(WorldIndustry.FamilyLabel).ToCommaList(useAnd: true);
            RadioLog.Add(RadioLogKind.World, "PhobosRadioGround_LoadLost".Translate(party.toName.Named("BUYER"), families.Named("GOODS"), party.fromName.Named("SELLER")).Resolve());
        }
        if (Seen.Wants("radio.industry-load", null, "lost"))
            Seen.Note("radio.industry-load", null, party.fromName + " to " + party.toName, "lost", new[]
            {
                new KeyValuePair<string, double>("kilograms", goods.Kilograms), new KeyValuePair<string, double>("silver", goods.Silver),
            });
    }

    /// <summary>
    /// The mix of a coaster's holds at her port (LR47; the owner's card <c>wi2-ship-holds</c>): her port's spare by family, summed by each family's ship
    /// kind; null where world industry has no spare for the port, so she loads the ordinary mix. How much she loads stays the port's gap's.
    /// </summary>
    internal static CargoManifest? Mix(Settlement port)
    {
        if (WorldIndustry.Book() is not { } world || WorldIndustry.TownOf(world, LivingEconomy.KeyOf(port)) is not { } town) return null;
        // Its whole spare, uncapped: only the mix is wanted, and a ship's load is not taken from the spare (her size is the port's gap's).
        var whole = new GoodsManifestFigures { spareShare = 1.0, mostSilver = double.MaxValue, mostKilograms = double.MaxValue };
        CargoManifest mix = GoodsManifestRule.ToCargo(GoodsManifestRule.FromSpare(town, GoodsFamilies.WorthPerKg, null, whole), GoodsFamilies.Figures);
        if (mix.Empty) return null;
        if (Seen.Wants("radio.industry-load", null, "ship"))
            Seen.Note("radio.industry-load", null, port.LabelCap, "ship", new[] { new KeyValuePair<string, double>("spare", mix.Total) });
        return mix;
    }

    /// <summary>A party's load arrived (IN19): the Seen note of its row, with its worth.</summary>
    internal static void NoteArrived(WorldObject_PhobosRoadTraveller party, double silver)
    {
        if (Seen.Wants("radio.industry-load", null, "arrived"))
            Seen.Note("radio.industry-load", null, party.fromName + " to " + party.toName, "arrived", new[] { new KeyValuePair<string, double>("silver", silver) });
    }
}
