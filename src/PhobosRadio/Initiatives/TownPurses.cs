using Phobos.Framework.Rules;
using RimWorld.Planet;

namespace Phobos.Framework.Initiatives;

/// <summary>What fills and keeps towns' purses for works: the mod that keeps them registers one (D'thorga Signals and Society, from its living economy).</summary>
public interface ITownPurseKeeper
{
    /// <summary>What a town has put by for works, in silver.</summary>
    double Has(Settlement town);

    /// <summary>Takes silver from a town's purse; false, taking nothing, when it has too little.</summary>
    bool Pay(Settlement town, double silver);

    /// <summary>Puts silver into a town's purse (a gift's share), up to the most it holds.</summary>
    void Put(Settlement town, double silver);

    /// <summary>How much of what a town has put by came from the player's gifts (Framework 0.860.0): spent last, after its own.</summary>
    double Given(Settlement town);
}

/// <summary>
/// A town's money for works (Framework 0.824.0; IN4 in docs/development/world-industry.md, piece 3 of docs/development/world-industry-slice-3.md):
/// what it has, paying from it, and putting into it. The kit pays a choice's cost from here. <b>Empty without a keeper</b>: then every town has
/// nothing, and a choice that costs anything waits.
/// </summary>
public static class TownPurses
{
    // The registered keeper, or null. Not saved: the mod that keeps purses registers it at start-up.
    static ITownPurseKeeper? keeper;

    /// <summary>Registers the keeper. The last registered wins, and says so in the log.</summary>
    public static void Register(ITownPurseKeeper purses)
    {
        if (keeper != null && keeper != purses) Phobos.Radio.RadioMod.Logger.Warn("town purses: a second keeper was registered, and replaces the first");
        keeper = purses;
    }

    /// <summary>Whether any mod keeps purses.</summary>
    public static bool Kept => keeper != null;

    /// <summary>What a town has put by for works, in silver; 0 without a keeper.</summary>
    public static double Has(Settlement town) => keeper?.Has(town) ?? 0.0;

    /// <summary>What of a town's purse came as the colony's gifts and is not spent yet, in silver.</summary>
    public static double Given(Settlement town) => keeper?.Given(town) ?? 0.0;

    /// <summary>How much silver a town is short of a cost: 0 when it can pay.</summary>
    public static int ShortBy(Settlement town, int cost) => PurseRule.ShortBy(Has(town), cost);

    /// <summary>Pays a cost from a town's purse; false, taking nothing, when it is short or nobody keeps purses. A cost of nothing always pays.</summary>
    public static bool Pay(Settlement town, int cost) => cost <= 0 || keeper != null && keeper.Pay(town, cost);

    /// <summary>Whether a town could pay a cost only with what the player gave it (Framework 0.860.0), so the reason may name them.</summary>
    public static bool NeedsGift(Settlement town, int cost) => keeper != null && PurseRule.NeedsGift(keeper.Has(town), keeper.Given(town), cost);

    /// <summary>Puts silver into a town's purse; nothing without a keeper.</summary>
    public static void Put(Settlement town, double silver)
    {
        if (silver > 0) keeper?.Put(town, silver);
    }
}
