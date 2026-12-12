using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// One tier of a client state (docs/development/client-states-wars-diplomacy.md, CS8): what it must hold to rise to it. Tier 0, the first, needs nothing.
/// The research is the colony's, by defName, read by the game's side; an empty one asks for none.
/// </summary>
public sealed class ClientTierFigures
{
    public int towns;
    public int people;
    /// <summary>Days of teaching a colonist governor must have given, at one point a day for an Intellectual of 0.</summary>
    public float taught;
    public string research = "";
}

/// <summary>A kind of goods a client gives (CS10), by defName, from the tier it first makes it at.</summary>
public sealed class ClientGoodsFigures
{
    public string thing = "";
    public int fromTier;
}

/// <summary>
/// The client states' figures (Radio 0.408.0; CS1 to CS14). <b>Every figure here is the agent's [A]</b>, a ballpark for the owner to tune in play. They
/// live on the radio's rules Def, so a pack of Defs can change them.
/// </summary>
public sealed class ClientFigures
{
    // Founding (CS2): real people and real goods, never silver.
    /// <summary>The fewest who stay to found a town.</summary>
    public int foundingPeopleLeast = 2;
    /// <summary>Days of food for each who stays: a quadrum's, until the first harvest.</summary>
    public float foundingFoodDays = 15f;
    /// <summary>Food a grown person eats in a day, in the game's nutrition (the game's own 1.6).</summary>
    public float nutritionPerDay = 1.6f;
    /// <summary>Building stuff (wood, stone blocks, steel or any other the game builds walls of) to raise the first houses, counted in pieces.</summary>
    public int foundingMaterialLeast = 150;

    // Loyalty (CS6): one figure from parts, each from a measured fact. 0 to 100.
    public float loyaltyBase = 50f;
    /// <summary>Asking a year's whole output costs this much; asking more, up to twice it, costs up to twice this.</summary>
    public float burdenAtWholeOutput = 40f;
    /// <summary>For each of its towns in a boom, and in hard times, by the economy's last verdict, as a share of its towns.</summary>
    public float prosperityBoom = 8f, prosperityHard = -12f;
    /// <summary>The colony's own ideology as its first one, and each point of a colonist governor's Social skill.</summary>
    public float kinshipSameIdeo = 10f, kinshipPerSocial = 1f;
    /// <summary>Each point of its goodwill towards the colony, and each town the colony razed in the last two years (at most <see cref="nameRazedMost"/>).</summary>
    public float nameGoodwill = 0.15f, nameRazedTown = -5f, nameRazedMost = -20f;
    /// <summary>Each year since it was founded, up to the most.</summary>
    public float timePerYear = 3f, timeMost = 15f;
    /// <summary>A call for help answered, and one left unanswered, in the last two years (CS11; nothing calls yet in slice 1).</summary>
    public float protectionAnswered = 6f, protectionIgnored = -10f;

    // Asks (CS10).
    /// <summary>Below this loyalty it gives nothing asked of it; at 100 it gives the most.</summary>
    public float asksLoyaltyLeast = 20f;
    /// <summary>At full loyalty, the share of a year's output it will give in goods, all asks of the year together.</summary>
    public float goodsShareMost = 0.5f;
    /// <summary>At full loyalty, the share of its people it will lend at once.</summary>
    public float peopleShareMost = 0.1f;
    /// <summary>How long its own caravan takes for each world tile, in ticks, when it brings what was asked (about a caravan's pace on open ground).</summary>
    public int bringTicksPerTile = 2500;
    /// <summary>How long its people stay with the visit that brings goods, in ticks (half a day: they hand over and go).</summary>
    public int bringVisitTicks = 30000;
    /// <summary>What it gives when goods are asked, its worth shared evenly between the kinds its tier makes. Things no mod defines are passed over.</summary>
    public List<ClientGoodsFigures> goods = new()
    {
        new() { thing = "WoodLog" },
        new() { thing = "Pemmican" },
        new() { thing = "Leather_Plain" },
        new() { thing = "MedicineHerbal" },
        new() { thing = "Steel", fromTier = 1 },
        new() { thing = "Cloth", fromTier = 1 },
        new() { thing = "ComponentIndustrial", fromTier = 2 },
        new() { thing = "MedicineIndustrial", fromTier = 2 },
        new() { thing = "Plasteel", fromTier = 3 },
        new() { thing = "ComponentSpacer", fromTier = 4 },
    };

    // Growth and tiers (CS8).
    /// <summary>Its people grow by this share each quadrum, by the economy's verdict for the town: a boom, ordinary times, hard times.</summary>
    public float growthBoom = 0.02f, growthNormal = 0.01f, growthHard = 0f;
    /// <summary>A colonist governor's teaching each day, and what each point of their Intellectual skill adds.</summary>
    public float teachBase = 1f, teachPerIntellectual = 0.25f;
    /// <summary>The tiers, lowest first: tribal, medieval, industrial, spacer, ultra. Tier 0 needs nothing.</summary>
    public List<ClientTierFigures> tiers = new()
    {
        new(),
        new() { towns = 1, people = 30, taught = 30f, research = "Smithing" },
        new() { towns = 2, people = 120, taught = 90f, research = "Electricity" },
        new() { towns = 3, people = 400, taught = 240f, research = "Fabrication" },
        new() { towns = 5, people = 1000, taught = 600f, research = "AdvancedFabrication" },
    };
}

/// <summary>What is short for a founding (CS2), each its own bit.</summary>
[Flags]
public enum FoundingShort
{
    None = 0,
    People = 1,
    Food = 2,
    Material = 4,
}

/// <summary>The facts a client's loyalty is measured from (CS6), each one the game holds.</summary>
public readonly record struct LoyaltyFacts(
    double AskedYear, double OutputYear, int Towns, int BoomTowns, int HardTowns, bool SameIdeo, int? GovernorSocial, int Goodwill, int TownsRazed,
    double Years, int Answered, int Ignored);

/// <summary>A client's loyalty by its parts (CS6), so its page can say why.</summary>
public readonly record struct LoyaltyParts(float Protection, float Burden, float Prosperity, float Kinship, float Name, float Time)
{
    public float Sum => Protection + Burden + Prosperity + Kinship + Name + Time;
}

/// <summary>
/// Client states (Radio 0.408.0; docs/development/client-states-wars-diplomacy.md, CS1 to CS14, slice 1): loyalty from its parts, what may be asked of
/// one, how its people grow, its tiers and what a founding needs. <b>No dice</b> (the owner's rule, "Honest data, not dice"): each figure follows from
/// facts the game holds. Game-free, so its tests run without the game.
/// </summary>
public static class ClientStateRule
{
    /// <summary>The highest loyalty, and the lowest.</summary>
    public const float LoyaltyMost = 100f, LoyaltyLeast = 0f;

    /// <summary>Each part of a client's loyalty, from its facts.</summary>
    public static LoyaltyParts Parts(LoyaltyFacts f, ClientFigures c)
    {
        float protection = f.Answered * c.protectionAnswered + f.Ignored * c.protectionIgnored;
        float burden = f.OutputYear > 0 ? -c.burdenAtWholeOutput * (float)Math.Min(2.0, Math.Max(0.0, f.AskedYear / f.OutputYear)) : f.AskedYear > 0 ? -2f * c.burdenAtWholeOutput : 0f;
        float prosperity = f.Towns > 0 ? (f.BoomTowns * c.prosperityBoom + f.HardTowns * c.prosperityHard) / f.Towns : 0f;
        float kinship = (f.SameIdeo ? c.kinshipSameIdeo : 0f) + (f.GovernorSocial is int social ? Math.Max(0, social) * c.kinshipPerSocial : 0f);
        float name = f.Goodwill * c.nameGoodwill + Math.Max(c.nameRazedMost, f.TownsRazed * c.nameRazedTown);
        float time = (float)Math.Min(c.timeMost, Math.Max(0.0, f.Years) * c.timePerYear);
        return new LoyaltyParts(protection, burden, prosperity, kinship, name, time);
    }

    /// <summary>The loyalty its parts make, 0 to 100.</summary>
    public static float Loyalty(LoyaltyParts parts, ClientFigures c) => Clamp(c.loyaltyBase + parts.Sum, LoyaltyLeast, LoyaltyMost);

    /// <summary>How much of the most it will give, 0 to 1: nothing at or below <see cref="ClientFigures.asksLoyaltyLeast"/>, all at 100.</summary>
    public static float AskShare(float loyalty, ClientFigures c) =>
        c.asksLoyaltyLeast >= LoyaltyMost ? 0f : Clamp((loyalty - c.asksLoyaltyLeast) / (LoyaltyMost - c.asksLoyaltyLeast), 0f, 1f);

    /// <summary>Goods it will still give this year, in silver: its share of a year's output, less what was already asked.</summary>
    public static double GoodsLeft(float loyalty, double outputYear, double askedYear, ClientFigures c) =>
        Math.Max(0.0, outputYear * c.goodsShareMost * AskShare(loyalty, c) - askedYear);

    /// <summary>How many more of its people it will lend now: its share of them, less those already lent.</summary>
    public static int PeopleLendable(float loyalty, double people, int lentNow, ClientFigures c) =>
        Math.Max(0, (int)Math.Floor(people * c.peopleShareMost * AskShare(loyalty, c)) - lentNow);

    /// <summary>A town's people after a quadrum, by the economy's verdict for it: 1 a boom, 0 ordinary, -1 hard times.</summary>
    public static double Grown(double people, int verdict, ClientFigures c) =>
        Math.Max(0.0, people * (1.0 + (verdict > 0 ? c.growthBoom : verdict < 0 ? c.growthHard : c.growthNormal)));

    /// <summary>A colonist governor's teaching in a day, by their Intellectual skill.</summary>
    public static float TeachPerDay(int intellectual, ClientFigures c) => c.teachBase + Math.Max(0, intellectual) * c.teachPerIntellectual;

    /// <summary>
    /// The tier a client reaches from the one it holds: each next tier while its towns, people, teaching and the colony's research meet it. A tier is
    /// never lost: what was learned stays learned.
    /// </summary>
    public static int TierReached(int tier, int towns, double people, float taught, Func<string, bool> researched, ClientFigures c)
    {
        int at = Math.Max(0, Math.Min(tier, c.tiers.Count - 1));
        while (at + 1 < c.tiers.Count && Meets(c.tiers[at + 1], towns, people, taught, researched)) at++;
        return at;
    }

    /// <summary>Whether a client meets a tier's needs.</summary>
    public static bool Meets(ClientTierFigures tier, int towns, double people, float taught, Func<string, bool> researched) =>
        towns >= tier.towns && people >= tier.people && taught >= tier.taught && (string.IsNullOrEmpty(tier.research) || researched(tier.research));

    /// <summary>Food a founding party must leave with the town, in the game's nutrition.</summary>
    public static float FoodNeeded(int staying, ClientFigures c) => Math.Max(0, staying) * c.foundingFoodDays * c.nutritionPerDay;

    /// <summary>What a founding still lacks: enough people staying, food for them, building stuff.</summary>
    public static FoundingShort Short(int staying, float food, int material, ClientFigures c)
    {
        FoundingShort shortOf = FoundingShort.None;
        if (staying < c.foundingPeopleLeast) shortOf |= FoundingShort.People;
        if (food < FoodNeeded(Math.Max(staying, c.foundingPeopleLeast), c)) shortOf |= FoundingShort.Food;
        if (material < c.foundingMaterialLeast) shortOf |= FoundingShort.Material;
        return shortOf;
    }

    /// <summary>
    /// How many of each kind of goods a worth buys, shared evenly by value between the kinds (CS10), each by its price; whole pieces only, so a little
    /// of the worth is left over. A kind with no price is given none.
    /// </summary>
    public static int[] Split(double worth, IReadOnlyList<float> prices)
    {
        var counts = new int[prices.Count];
        int priced = 0;
        foreach (float price in prices) if (price > 0f) priced++;
        if (priced == 0 || worth <= 0) return counts;
        double share = worth / priced;
        for (int i = 0; i < prices.Count; i++) counts[i] = prices[i] > 0f ? (int)Math.Floor(share / prices[i]) : 0;
        return counts;
    }

    static float Clamp(float value, float least, float most) => value < least ? least : value > most ? most : value;
}
