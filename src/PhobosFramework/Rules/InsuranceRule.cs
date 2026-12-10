using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>One town's part in a quadrum's insurance turn: its place, its people, and the key of the pool (its faction's place) it is insured in.</summary>
public readonly record struct InsuredTown(EconomyPlace Place, int People, string Pool);

/// <summary>What a pool did at a quadrum's turn: premiums taken in, claims made, what was paid of them, the share paid (1: in full), and the surplus
/// handed back to the towns that paid in.</summary>
public readonly record struct InsuranceTurn(double Premiums, double Claims, double Paid, double PaidShare, double Returned = 0);

/// <summary>
/// Crop insurance from the credit union, game-free (docs/development/living-economy-next.md, CI1 to CI5; the owner's answers of 10 Dec 2026: the colony and
/// towns both, the colony's policy measuring its tile's harvest share as towns' do, a margin of 0.25). <b>No dice, and no value from nothing</b>: a place's
/// risk is its own measured past (the shortfall of its harvest share below a line, averaged over the quadrums it kept), the premium is that expected loss
/// on the cover with the margin on top and never below a floor, and a pool pays its claims only from the premiums it holds, in part when it is short (CI4).
/// A pool keeps a reserve of some quadrums' premiums and hands the rest back to its payers, as a mutual does, so silver is not drained from the towns.
/// </summary>
public static class InsuranceRule
{
    /// <summary>How far a harvest share falls below the line, as a share of an ordinary harvest; 0 at or above it.</summary>
    public static double Shortfall(float share, EconomyFigures f) => Math.Max(0.0, f.insuranceLine - share);

    /// <summary>The share of the kept quadrums whose harvest fell below the line (CI1), for the terms a player reads.</summary>
    public static double Risk(IReadOnlyList<float> shares, EconomyFigures f)
    {
        if (shares.Count == 0) return 0.0;
        int below = 0;
        foreach (float share in shares) if (Shortfall(share, f) > 0) below++;
        return below / (double)shares.Count;
    }

    /// <summary>The mean shortfall in the quadrums that fell below the line (CI1); 0 where none did.</summary>
    public static double MeanLoss(IReadOnlyList<float> shares, EconomyFigures f)
    {
        double sum = 0;
        int below = 0;
        foreach (float share in shares)
        {
            double loss = Shortfall(share, f);
            if (loss <= 0) continue;
            sum += loss;
            below++;
        }
        return below > 0 ? sum / below : 0.0;
    }

    /// <summary>The expected loss a quadrum (CI1): the risk times the mean loss then, never below <see cref="EconomyFigures.insuranceLeastLoss"/>.</summary>
    public static double ExpectedLoss(IReadOnlyList<float> shares, EconomyFigures f) => Math.Max(Math.Max(0f, f.insuranceLeastLoss), Risk(shares, f) * MeanLoss(shares, f));

    /// <summary>Whether a place has kept enough quadrums for its cover to be priced.</summary>
    public static bool Offered(IReadOnlyList<float> shares, EconomyFigures f) => shares.Count >= Math.Max(1, f.insuranceHistoryLeast);

    /// <summary>The premium a quadrum for a cover (CI2): the expected loss on it with the margin on top, in silver.</summary>
    public static double Premium(double cover, IReadOnlyList<float> shares, EconomyFigures f) =>
        Math.Max(0.0, cover) * ExpectedLoss(shares, f) * (1.0 + Math.Max(0f, f.insuranceMargin));

    /// <summary>What a quadrum's harvest share claims on a cover (CI3): the shortfall below the line, in silver of the cover.</summary>
    public static double Claim(double cover, float share, EconomyFigures f) => share < 0f ? 0.0 : Math.Max(0.0, cover) * Shortfall(share, f);

    /// <summary>The share of its claims a pool can pay from what it holds (CI4): all of them while it holds enough, else what it holds over what is claimed.</summary>
    public static double PaidShare(double holds, double claims) => claims <= 0 ? 1.0 : Math.Clamp(holds / claims, 0.0, 1.0);

    /// <summary>A town's cover (CI5): the silver an ordinary harvest makes its people in a quadrum, so the cover is what its fields are worth.</summary>
    public static double TownCover(int people, EconomyFigures f) => Math.Max(0, people) * f.harvestPerPerson;

    /// <summary>The most a pool keeps after its claims (a mutual's reserve): <see cref="EconomyFigures.insuranceReserveQuadrums"/> quadrums of the
    /// premiums it took this quadrum. Above it, the surplus goes back to those who paid it.</summary>
    public static double ReserveMost(double premiums, EconomyFigures f) => Math.Max(0.0, premiums) * Math.Max(0, f.insuranceReserveQuadrums);

    /// <summary>The kept shares before the newest: the past a quadrum's premium is priced from, so a harvest never prices its own claim.</summary>
    public static IReadOnlyList<float> Before(EconomyPlace place, bool newestIsNow) =>
        newestIsNow && place.shares.Count > 0 ? place.shares.GetRange(0, place.shares.Count - 1) : place.shares;

    /// <summary>
    /// The towns' quadrum of insurance (CI5), after their turns and before people move; the game's turn and the replay both call it. A town not insured
    /// takes cover when it is offered and not in hard times (the owner: "in good times"); each insured town pays its premium into its pool, priced from
    /// its past before this quadrum, and claims on this quadrum's harvest; each pool then pays its claims from its reserve, in part when short (CI4).
    /// What a town pays and is paid is its next quadrum's <see cref="EconomyQuadrum.cover"/>, so it shows in its output. Returns each pool's turn.
    /// </summary>
    public static Dictionary<string, InsuranceTurn> Towns(IReadOnlyList<InsuredTown> towns, Func<string, EconomyPlace> pool, EconomyFigures f)
    {
        var premiums = new Dictionary<string, double>();
        var payers = new Dictionary<string, List<(EconomyPlace Place, double Premium)>>();
        var claims = new Dictionary<string, List<(EconomyPlace Place, double Claim)>>();
        foreach (InsuredTown town in towns)
        {
            EconomyPlace place = town.Place;
            IReadOnlyList<float> past = Before(place, place.shareNow >= 0f);
            if (!place.insured)
            {
                if (!Offered(past, f) || place.run.Verdict == EconomyVerdict.Recession) continue;
                place.insured = true;
            }
            double cover = TownCover(town.People, f);
            double premium = Premium(cover, past, f);
            EconomyPlace into = pool(town.Pool);
            into.reserve += premium;
            place.paidIn += premium;
            place.now.cover -= premium;
            premiums[town.Pool] = (premiums.TryGetValue(town.Pool, out double had) ? had : 0) + premium;
            if (!payers.TryGetValue(town.Pool, out var paying)) payers[town.Pool] = paying = new();
            paying.Add((place, premium));
            double claim = Claim(cover, place.shareNow, f);
            if (claim <= 0) continue;
            if (!claims.TryGetValue(town.Pool, out var list)) claims[town.Pool] = list = new();
            list.Add((place, claim));
        }
        var turns = new Dictionary<string, InsuranceTurn>();
        foreach (KeyValuePair<string, double> each in premiums)
        {
            EconomyPlace into = pool(each.Key);
            double claimed = 0;
            if (claims.TryGetValue(each.Key, out var list)) foreach (var (_, claim) in list) claimed += claim;
            double share = PaidShare(into.reserve, claimed), paid = 0;
            if (list != null)
                foreach (var (place, claim) in list)
                {
                    double pay = claim * share;
                    place.now.cover += pay;
                    place.paidOut += pay;
                    paid += pay;
                }
            into.reserve = Math.Max(0.0, into.reserve - paid);
            // A mutual's surplus: above its reserve, what the pool holds goes back to this quadrum's payers by their premiums. Only premiums come back.
            double surplus = into.reserve - ReserveMost(each.Value, f), returned = 0;
            if (surplus > 0 && each.Value > 0)
            {
                foreach (var (place, premium) in payers[each.Key])
                {
                    double back = surplus * premium / each.Value;
                    place.now.cover += back;
                    place.paidOut += back;
                    returned += back;
                }
                into.reserve -= returned;
            }
            turns[each.Key] = new InsuranceTurn(each.Value, claimed, paid, share, returned);
        }
        return turns;
    }
}
