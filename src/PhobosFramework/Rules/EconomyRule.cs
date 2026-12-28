using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Phobos.Framework.Rules;

/// <summary>How a place's economy stands: ordinary times, a boom, or a recession (docs/development/living-economy.md, EC2).</summary>
public enum EconomyVerdict
{
    Normal,
    Boom,
    Recession,
}

/// <summary>What most moved a place's output in a quadrum, so a player can trace every turn to its cause (the living economy's Graphs section).</summary>
public enum EconomyCause
{
    None,
    PoorHarvest,
    GoodHarvest,
    TradeUp,
    TradeDown,
    Robbed,
    Hit,
    NewOwner,
    Nuclear,
    PeopleLost,
    War,
    Spill,
    /// <summary>A killing frost took the standing crop (WF1).</summary>
    Frost,
    /// <summary>Supplies the colony delivered under a contract helped the town recover (CC4).</summary>
    Supplied,
    /// <summary>Storms kept the ships in (ST3): trips the sea turned back cost the port what they would have brought.</summary>
    Stormbound,
    /// <summary>Food landed by ship eased a failed harvest (living region LR49).</summary>
    FedBySea,
    /// <summary>Its deals brought less than usual (world industry slice 2, piece 6): a deal broken or a seller short.</summary>
    GoodsShort,
    /// <summary>Its deals brought more than usual (slice 2, piece 6).</summary>
    GoodsPlenty,
    /// <summary>Fallout lay on its fields and spoiled the harvest (Framework 0.973.0; WM37 in docs/development/strategic-submarine-world.md). Always last: a saved line
    /// clamps its causes to it.</summary>
    Fallout,
}

/// <summary>
/// The living economy's figures, every one the agent's proposal [A] for the owner to tune (docs/development/living-economy.md). A game fills it from
/// its own rules Def; the defaults here are the record's figures, so a test and a game without the Def agree.
/// </summary>
public sealed class EconomyFigures
{
    /// <summary>Silver a person makes in a quadrum by crafts and services, whatever the harvest: keeps a town of no farms and no trade from reading zero.</summary>
    public float basePerPerson = 6f;
    /// <summary>Silver a person makes in a quadrum from an ordinary harvest; scaled by the harvest share.</summary>
    public float harvestPerPerson = 4f;
    /// <summary>How far a harvest share may go above or below the ordinary 1 (a share is real growth against the seasonal curve's).</summary>
    public float harvestLeast = 0f, harvestMost = 1.5f;
    /// <summary>How many quadrums the trend averages (two game years), and how many outputs a town keeps.</summary>
    public int trendQuadrums = 8;
    /// <summary>A recession: the gap below this, or output falling this many quadrums running.</summary>
    public float recessionGap = -0.04f;
    public int recessionRun = 2;
    /// <summary>The least fall that counts as falling, as a share of the trend (the owner's card of 10 Dec 2026: a fall of any size made sums that
    /// barely move read as recessions). The share is the agent's, tuned by the replay tool.</summary>
    public float fallLeast = 0.01f;
    /// <summary>A boom: the gap above this for this many quadrums running (one: the recession's test mirrored, the owner's card of 10 Dec 2026).</summary>
    public float boomGap = 0.05f;
    public int boomRun = 1;
    /// <summary>The least growing season a harvest needs to count, in full growing days of a quadrum's 15 on the seasonal curve alone (the owner's
    /// card of 10 Dec 2026); below it the harvest reads as ordinary. The days are the agent's, tuned by the replay tool.</summary>
    public float growingDaysLeast = 3f;
    /// <summary>How many quadrums a town's trade is averaged over, 1 or 2 (two: the owner's card of 10 Dec 2026, since a weekly run comes two or
    /// three times a quadrum by the calendar alone).</summary>
    public int tradeQuadrums = 2;
    /// <summary>The world is in hard times, or booming, also when towns making this share of the world's output are (the owner's card of 10 Dec
    /// 2026, "also by breadth": the world's own sum hardly moves, as one town's weather offsets another's). It stays until the share is back below
    /// half the line. 0 turns either off. The shares are the agent's, tuned by the replay tool: the hard times' line raised from 0.07 to 0.077 with world
    /// industry's deals felt in fortunes (Framework 0.783.0), which held the owner's save at its 31 world quadrums in hard times of 82.</summary>
    public float worldRecessionShare = 0.077f, worldBoomShare = 0.07f;
    /// <summary>Frost (WF1, docs/development/living-economy-next.md), the game's own rule: a crop dies of cold below a line of its own, spread evenly
    /// from its least growing temperature less 10 to less 18 (RimWorld's Plant.LeaflessTemperatureThresh; the ordinary crop's least is 0), and a
    /// day's night runs this far below the day's mean (GenTemperature.OffsetFromSunCycle, 7 either way). Figures of the game, not tuning.</summary>
    public float frostKillWarmest = -10f, frostKillColdest = -18f, nightDrop = 7f;
    /// <summary>How fast a town learns its usual frost for each quadrum of the year: the share of the gap to this year's loss it moves by (about
    /// four years' memory). A frost that comes every spring is the season, not hard times; only one worse than usual counts against the harvest,
    /// and one milder for it. The agent's figure, tuned by the replay tool.</summary>
    public float frostLearn = 0.25f;
    /// <summary>The share of a frost's kill a town warned of it the evening before saves (WF3): it covers, harvests early or lights smudge pots. The
    /// agent's figure, from the design's "a warned frost night costs half".</summary>
    public float frostWarnedSaves = 0.5f;
    /// <summary>People leaving hard times (PL1; the owner's answer "by depth and length"): the share of a town's own people who leave in a quadrum for each
    /// tenth of output below its usual, times the quadrums its hard times have lasted since <see cref="recessionRun"/>; never more than
    /// <see cref="leaveMost"/> a quadrum. And the share of those hosted elsewhere who come back each quadrum once it is out of hard times (PL3). The
    /// agent's figures, tuned by the replay tool.</summary>
    public float leaveShare = 0.01f, leaveMost = 0.1f, returnShare = 0.25f;
    /// <summary>How strongly the colony draws a town's leavers beside a town of their faction at the same distance (PL2): a stranger's door draws less than
    /// kin's. The agent's figure; the setting caps how many come a year.</summary>
    public float colonyPull = 0.5f;
    /// <summary>Hardship for the loans: the rise for each tenth of output below trend, and the fall for each tenth above (1.3 at -10%, 0.85 at +10%).</summary>
    public float hardshipPerTenthBelow = 0.3f, hardshipPerTenthAbove = 0.15f;
    /// <summary>Hardship's change for the town's faction in recession or boom.</summary>
    public float hardshipFactionRecession = 0.1f, hardshipFactionBoom = -0.05f;
    /// <summary>What hardship is held to, inside the loans' own 0.25 to 4.</summary>
    public float hardshipLeast = 0.7f, hardshipMost = 1.5f;
    /// <summary>The part of a town's gap, in silver, it passes to a partner by that partner's share of its trade, a quadrum late (below 1: damping).</summary>
    public float spillShare = 0.5f;
    /// <summary>What each kind of damage takes from a quadrum's output: a hit from the air, a change of owner, a nuclear strike, each person lost,
    /// each day at war, each neighbour fallen. Summed and held to <see cref="damageMost"/>.</summary>
    public float damagePerHit = 0.05f, damageNewOwner = 0.3f, damageNuclear = 0.5f, damagePerPersonLost = 0.01f, damagePerWarDay = 0.002f, damagePerNeighbourFallen = 0.05f;
    public float damageMost = 0.9f;
    /// <summary>Besieged (EC5): at war, hit within this many days, and nothing arrived for this many though its runs were due.</summary>
    public int besiegedHitDays = 10, besiegedQuietDays = 10;
    /// <summary>A harvest share this far from 1 is named as the quadrum's cause; trade this share of output away from the last quadrum's likewise.</summary>
    public float causeHarvest = 0.15f, causeTrade = 0.1f;
    /// <summary>Silver a trading party's arrival counts as trade, for the town it left and the town it reached.</summary>
    public float arrivalSilver = 150f;
    /// <summary>People counted for a town whose size is not known.</summary>
    public int peopleUnknown = 50;
    /// <summary>How many quadrums a faction and the world keep (ten game years).</summary>
    public int historyQuadrums = 40;
    /// <summary>How near a fallen town must be, in world tiles, to count as a neighbour fallen.</summary>
    public float neighbourTiles = 12f;
    /// <summary>Crop insurance (CI1 to CI5, docs/development/living-economy-next.md): a harvest share below this line is a loss the policy pays, by the
    /// shortfall below it. The agent's figure, tuned by the replay tool.</summary>
    public float insuranceLine = 0.85f;
    /// <summary>The premium's margin over the measured expected loss (the owner's answer: 0.25, tuned by the replay tool), so over years the insured pays
    /// more than it gets.</summary>
    public float insuranceMargin = 0.25f;
    /// <summary>The least expected loss a premium is priced at, as a shortfall a quadrum: a place whose past knew no bad harvest still pays, so cover
    /// is never free. The agent's figure.</summary>
    public float insuranceLeastLoss = 0.005f;
    /// <summary>How many quadrums of its premiums a towns' pool keeps as its reserve after paying claims; the surplus above goes back to the towns that
    /// paid it, by their premiums (a mutual's surplus). Two years: the agent's figure, from the replay (without it the reserve only grew).</summary>
    public int insuranceReserveQuadrums = 8;
    /// <summary>How many quadrums of harvest shares a place keeps to price its cover from (three game years), and how many it needs before it is
    /// offered any (one game year).</summary>
    public int insuranceHistory = 12, insuranceHistoryLeast = 4;
    /// <summary>Supply contracts (CC1 to CC5, docs/development/living-economy-next.md): what a quadrum's troubles ask for, in silver of goods. Medicine for
    /// each strike from the air, each person lost and each day at war; lime for each strike; both for a nuclear strike; fuel for each day at war; and
    /// fertiliser, the share asked of what a poor harvest's shortfall below the cause's line cost its people. The agent's figures [A].</summary>
    public float supplyMedicinePerHit = 60f, supplyMedicinePerPersonLost = 10f, supplyMedicinePerWarDay = 8f, supplyLimePerHit = 80f, supplyNuclear = 400f,
        supplyFuelPerWarDay = 15f, supplyFertiliserShare = 1f;
    /// <summary>The least worth an ask is made for, and the most one ask may be, in silver.</summary>
    public float supplyLeast = 150f, supplyMost = 1000f;
    /// <summary>The band a town's hardship sets the price in (the record: 0.8 to 1.5 of the worth).</summary>
    public float supplyPriceLeast = 0.8f, supplyPriceMost = 1.5f;
    /// <summary>The share of what came under a contract that counts in the town's next output as recovery (CC4) [A].</summary>
    public float supplyRecovery = 0.5f;
    /// <summary>Days an ask stands, and is due in once taken [A].</summary>
    public float supplyDays = 15f;
    /// <summary>Goodwill each faction at war with the town loses with the colony when a war good reaches it (CC5) [A: small].</summary>
    public int supplyWarGoodwill = 3;
    /// <summary>What a trip the sea turned back costs its port, as a share of <see cref="arrivalSilver"/> (ST3) [A]: the trip was sailed and paid for,
    /// and brought nothing.</summary>
    public float seaTurnedBackShare = 0.5f;
    /// <summary>What a coaster out in a sea above her limit costs her port, as a share of what she carries (LR52; the owner's card of 14 Dec 2026,
    /// "Caught out costs cargo": a quarter [A], goods spoiled by the sea or thrown over to lighten her). Counted once a voyage.</summary>
    public float seaCaughtOutShare = 0.25f;
    /// <summary>What a day a coaster waits in port for the weather costs her port, as a share of what she carries (the owner's card of 14 Dec 2026,
    /// "A wait costs by the hours held") [A: roughly a small coaster's day of hire against her cargo's worth]. Never more than
    /// <see cref="seaTurnedBackShare"/> of her cargo, half of it (the owner's card bh-held-loss-cap of 14 Dec 2026, "Half her cargo, as built": a rich cargo costs more to hold than a trip turned back). Taken by the hour.</summary>
    public float seaHeldDayShare = 0.02f;
    /// <summary>The share of food landed by ship that counts in a port's next output as recovery, up to what its harvest fell short (LR49) [A: as the
    /// colony's supplies, <see cref="supplyRecovery"/>].</summary>
    public float seaFoodRecovery = 0.5f;
}

/// <summary>A verdict and the runs that lead to the next one.</summary>
public readonly record struct VerdictRun(EconomyVerdict Verdict, int FallRun, int HighRun);

/// <summary>
/// The living economy's arithmetic, game-free (docs/development/living-economy.md, EC1 to EC5, from the owner's direction of 9 Dec 2026: booms and
/// recessions from honest data, never dice). <b>No randomness anywhere</b>: every input is a fact the game holds, every sum a fixed rule. A place's
/// <b>output</b> is set against its own <b>trend</b> (the average of its last quadrums); the <b>gap</b> between them decides its verdict, with
/// hysteresis so a verdict does not flicker; hardship for loans, and the spill to trading partners, follow from the gap.
/// </summary>
public static class EconomyRule
{
    /// <summary>Days in a quadrum: the economy's quarter.</summary>
    public const int QuadrumDays = 15;

    /// <summary>A plant's growth at a temperature, as the game's own default plant grows (0 below 0 C and above 58 C, whole from 6 to 42 C).</summary>
    public static float Growth(float celsius, float least = 0f, float leastBest = 6f, float mostBest = 42f, float most = 58f)
    {
        if (float.IsNaN(celsius) || celsius <= least || celsius >= most) return 0f;
        if (celsius < leastBest) return (celsius - least) / (leastBest - least);
        if (celsius > mostBest) return (most - celsius) / (most - mostBest);
        return 1f;
    }

    /// <summary>The share of its harvest a wholly polluted tile loses.</summary>
    public const float LostToPollution = 0.5f;

    /// <summary>
    /// The quadrum's harvest share: growth in the temperatures the tile really had, against growth on its ordinary seasonal curve, less by world-wide
    /// blights (a factor, 1 for none) and the tile's pollution (0 to 1, costing <see cref="LostToPollution"/> at the worst). A tile with too short a growing season in an ordinary
    /// quadrum (<see cref="EconomyFigures.growingDaysLeast"/>, by the share of the quadrum's days measured) has no harvest to fail or to flatter: 1.
    /// </summary>
    public static float HarvestShare(double realGrowth, double ordinaryGrowth, int days, float blight, float pollution, EconomyFigures f)
    {
        double least = Math.Max(0f, f.growingDaysLeast) * Math.Clamp(days, 0, QuadrumDays) / QuadrumDays;
        float share = ordinaryGrowth <= 0.0 || ordinaryGrowth < least ? 1f : (float)(realGrowth / ordinaryGrowth);
        share *= Math.Clamp(float.IsNaN(blight) ? 1f : blight, 0f, 1f) * (1f - LostToPollution * Math.Clamp(float.IsNaN(pollution) ? 0f : pollution, 0f, 1f));
        return Math.Clamp(share, f.harvestLeast, f.harvestMost);
    }

    /// <summary>
    /// The share of a standing crop a day's frost kills (WF1): its night's low is the day's mean less <see cref="EconomyFigures.nightDrop"/>, and each
    /// plant dies below its own line, spread evenly from <see cref="EconomyFigures.frostKillWarmest"/> to <see cref="EconomyFigures.frostKillColdest"/>
    /// (the game's rule), so the share is how far the low reaches into that spread. 0 for a mild night.
    /// </summary>
    public static float FrostKill(float mean, EconomyFigures f)
    {
        float low = mean - f.nightDrop, spread = f.frostKillWarmest - f.frostKillColdest;
        if (float.IsNaN(low) || low >= f.frostKillWarmest) return 0f;
        return spread <= 0f ? 1f : Math.Clamp((f.frostKillWarmest - low) / spread, 0f, 1f);
    }

    /// <summary>What damage takes from a quadrum's output, 0 to the most, summed from what happened.</summary>
    /// <summary>What trips the sea turned back cost their port (ST3): each <see cref="EconomyFigures.seaTurnedBackShare"/> of an arrival's silver.</summary>
    public static double StormLoss(int stormbound, EconomyFigures f) => Math.Max(0, stormbound) * Math.Max(0f, f.seaTurnedBackShare) * Math.Max(0f, f.arrivalSilver);

    /// <summary>What a coaster's wait in port for the weather cost her port (the owner's card of 14 Dec 2026, "A wait costs by the hours held"):
    /// <see cref="EconomyFigures.seaHeldDayShare"/> of what she carries for each day held, by the hour, and never more than
    /// <see cref="EconomyFigures.seaTurnedBackShare"/> of it (the owner's card bh-held-loss-cap of 14 Dec 2026, "Half her cargo, as built": a rich cargo costs more to hold than a trip turned back).</summary>
    public static double HeldLoss(double hours, double cargo, EconomyFigures f) =>
        Math.Min(Math.Max(0f, f.seaTurnedBackShare), Math.Max(0f, f.seaHeldDayShare) * Math.Max(0, hours) / 24) * Math.Max(0, cargo);

    /// <summary>What a coaster turned back by the colony's radar warning cost her port (LR66; the owner's card A of 14 Dec 2026, "Cost by hours
    /// lost"): <see cref="EconomyFigures.seaHeldDayShare"/> of what she carries for each day of her way back, by the hour, and never more than half
    /// her cargo, as a wait in port costs. Her cargo comes home whole; she lost the days.</summary>
    public static double WarnedBackLoss(double hoursBack, double cargo, EconomyFigures f) => HeldLoss(hoursBack, cargo, f);

    /// <summary>What a ship's port loses when she is lost or robbed (Framework 0.688.4, the owner's card bh-caught-then-founder, "Only what is
    /// left"): her hold, less the <see cref="EconomyFigures.seaCaughtOutShare"/> her port already lost when the sea caught her out this voyage.</summary>
    public static double LeftAboard(double hold, bool caughtOut, EconomyFigures f) =>
        Math.Max(0, hold) * (caughtOut ? 1 - Math.Min(1f, Math.Max(0f, f.seaCaughtOutShare)) : 1);

    public static float Damage(int hits, bool newOwner, bool nuclear, int peopleLost, int warDays, int neighboursFallen, EconomyFigures f) =>
        Math.Clamp(Math.Max(0, hits) * f.damagePerHit + (newOwner ? f.damageNewOwner : 0f) + (nuclear ? f.damageNuclear : 0f)
            + Math.Max(0, peopleLost) * f.damagePerPersonLost + Math.Clamp(warDays, 0, QuadrumDays) * f.damagePerWarDay
            + Math.Max(0, neighboursFallen) * f.damagePerNeighbourFallen, 0f, f.damageMost);

    /// <summary>
    /// A quadrum's output in silver: people at their crafts and their harvest, plus the trade that really moved through the town (robbed goods already
    /// taken off, a partner's spill added), all less the damage. Never below nothing.
    /// </summary>
    public static double Output(int people, float harvestShare, double trade, float damage, EconomyFigures f) =>
        Math.Max(0.0, (Math.Max(0, people) * (f.basePerPerson + f.harvestPerPerson * harvestShare) + trade) * (1.0 - Math.Clamp(damage, 0f, 1f)));

    /// <summary>The trend: the average of the outputs kept, newest last, up to the trend's length; 0 with none.</summary>
    public static double Trend(IReadOnlyList<double> outputs, EconomyFigures f)
    {
        int count = Math.Min(outputs.Count, Math.Max(1, f.trendQuadrums));
        if (count == 0) return 0.0;
        double sum = 0;
        for (int i = outputs.Count - count; i < outputs.Count; i++) sum += outputs[i];
        return sum / count;
    }

    /// <summary>Output against trend as a share: -0.1 is a tenth below. 0 with no trend yet.</summary>
    public static double Gap(double output, double trend) => trend <= 0.0 ? 0.0 : output / trend - 1.0;

    /// <summary>Whether output fell from the last quadrum by enough to count: at least <see cref="EconomyFigures.fallLeast"/> of the trend.</summary>
    public static bool Fell(double last, double output, double trend, EconomyFigures f) =>
        output < last && last - output >= Math.Max(0f, f.fallLeast) * Math.Max(0.0, trend);

    /// <summary>
    /// The next verdict from this quadrum's gap and whether output fell from the last. A recession: the gap below its line, or output falling quadrums
    /// running; a boom: the gap above its line quadrums running, measured by <paramref name="highGap"/> where given (against the usual in ordinary
    /// times, so a recovery is not a boom). <b>Leaving</b> either needs the gap back halfway to zero, so it does not flicker. A recession's test
    /// comes first.
    /// </summary>
    public static VerdictRun Step(VerdictRun was, double gap, bool fell, EconomyFigures f, double? highGap = null)
    {
        double high = highGap ?? gap;
        int fallRun = fell ? was.FallRun + 1 : 0, highRun = high > f.boomGap ? was.HighRun + 1 : 0;
        bool recession = gap < f.recessionGap || fallRun >= f.recessionRun, boom = highRun >= f.boomRun;
        EconomyVerdict verdict = was.Verdict switch
        {
            _ when recession => EconomyVerdict.Recession,
            EconomyVerdict.Recession => gap < f.recessionGap / 2 ? EconomyVerdict.Recession : boom ? EconomyVerdict.Boom : EconomyVerdict.Normal,
            _ when boom => EconomyVerdict.Boom,
            EconomyVerdict.Boom => high > f.boomGap / 2 ? EconomyVerdict.Boom : EconomyVerdict.Normal,
            _ => EconomyVerdict.Normal,
        };
        return new VerdictRun(verdict, fallRun, highRun);
    }

    /// <summary>
    /// The world's verdict by breadth: the verdict its own output gives, made hard times where towns making <paramref name="hard"/> of the world's
    /// output are in hard times, or a boom where <paramref name="good"/> of it booms (hard times first). Once in either, it holds while the share
    /// stays at half its line or more, so it does not flicker.
    /// </summary>
    public static EconomyVerdict Breadth(EconomyVerdict byOutput, EconomyVerdict was, double hard, double good, EconomyFigures f)
    {
        static bool Wide(double share, float line, bool held) => line > 0f && (share >= line || held && share >= line / 2);
        if (byOutput == EconomyVerdict.Recession || Wide(hard, f.worldRecessionShare, was == EconomyVerdict.Recession)) return EconomyVerdict.Recession;
        if (byOutput == EconomyVerdict.Boom || Wide(good, f.worldBoomShare, was == EconomyVerdict.Boom)) return EconomyVerdict.Boom;
        return byOutput;
    }

    /// <summary>
    /// The loans' hardship for a town (EC3): 1 in ordinary times, above 1 in hard ones. From its gap (about 1.3 at a tenth below trend, 0.85 a tenth
    /// above) and its faction's verdict, held to its span.
    /// </summary>
    public static float Hardship(double gap, EconomyVerdict faction, EconomyFigures f)
    {
        double tenths = gap * 10.0;
        double hardship = 1.0 + (tenths < 0 ? -tenths * f.hardshipPerTenthBelow : -tenths * f.hardshipPerTenthAbove);
        hardship += faction switch
        {
            EconomyVerdict.Recession => f.hardshipFactionRecession,
            EconomyVerdict.Boom => f.hardshipFactionBoom,
            _ => 0f,
        };
        return (float)Math.Clamp(double.IsNaN(hardship) ? 1.0 : hardship, f.hardshipLeast, f.hardshipMost);
    }

    /// <summary>
    /// What a town's gap passes to one partner next quadrum (EC4): its output's distance from trend, in silver, by the share of its trade that partner
    /// had, times the damping share. Negative in hard times (it buys less), positive in good. Never more than the partner's own trade with it.
    /// </summary>
    public static double Spill(double output, double trend, double partnerShare, double partnerTrade, EconomyFigures f)
    {
        if (trend <= 0.0 || partnerShare <= 0.0) return 0.0;
        double spill = (output - trend) * Math.Clamp(partnerShare, 0.0, 1.0) * Math.Clamp(f.spillShare, 0f, 0.99f);
        double cap = Math.Max(0.0, partnerTrade);
        return Math.Clamp(spill, -cap, cap);
    }

    /// <summary>
    /// Besieged (EC5): its faction really at war, hit within the days set, and nothing arrived for as many days though its runs were due. Ages in days;
    /// a negative age is "never".
    /// </summary>
    public static bool Besieged(bool atWar, int daysSinceHit, int daysSinceArrival, bool runsDue, EconomyFigures f) =>
        atWar && daysSinceHit >= 0 && daysSinceHit <= f.besiegedHitDays && runsDue && (daysSinceArrival < 0 || daysSinceArrival >= f.besiegedQuietDays);

    /// <summary>What most moved a quadrum's output, in a fixed order of weight: a strike, a new owner, hits, war, people lost, robbery, the harvest; then
    /// ships the sea turned back (ST3) where theirs is the largest silver, supplies, spill and trade.</summary>
    public static EconomyCause MainCause(EconomyQuadrum q, double lastOutput, double output, EconomyFigures f)
    {
        if (q.nuclear) return EconomyCause.Nuclear;
        if (q.newOwner) return EconomyCause.NewOwner;
        if (q.hits > 0) return EconomyCause.Hit;
        if (q.warDays >= QuadrumDays / 2) return EconomyCause.War;
        if (q.peopleLost > 0) return EconomyCause.PeopleLost;
        if (q.robbed > 0 && q.robbed >= q.trade * 0.25) return EconomyCause.Robbed;
        if (q.HarvestShare(f) is var share && share < 1f - f.causeHarvest)
            // What fallout took of a day's growth, set against all the harvest is short by.
            return q.days > 0 && q.fallout > 0 && q.fallout / q.days >= 0.5 * (1f - share) ? EconomyCause.Fallout : q.frostLost - q.frostUsual > 0 && q.frostLost - q.frostUsual >= 0.5 * (q.ordinaryGrowth - q.realGrowth - q.frostUsual)
                ? EconomyCause.Frost : EconomyCause.PoorHarvest;
        if (share > 1f + f.causeHarvest) return EconomyCause.GoodHarvest;
        double scale = Math.Max(1.0, Math.Max(lastOutput, output));
        double storm = q.StormLoss(f);
        if (storm > 0 && storm >= f.causeTrade * scale && storm >= q.supplied && storm >= Math.Abs(q.spill) && storm >= Math.Abs(q.tradeChange))
            return EconomyCause.Stormbound;
        if (q.supplied >= f.causeTrade * scale && q.supplied >= q.fedBySea) return EconomyCause.Supplied;
        if (q.fedBySea >= f.causeTrade * scale) return EconomyCause.FedBySea;
        // Deals felt (slice 2, piece 6): named where the goods were the largest of what is left, as the sea's cost is.
        double goods = Math.Abs(q.goods);
        if (goods >= f.causeTrade * scale && goods >= Math.Abs(q.spill) && goods >= Math.Abs(q.tradeChange))
            return q.goods < 0 ? EconomyCause.GoodsShort : EconomyCause.GoodsPlenty;
        if (Math.Abs(q.spill) >= f.causeTrade * scale) return EconomyCause.Spill;
        if (q.tradeChange >= f.causeTrade * scale) return EconomyCause.TradeUp;
        if (q.tradeChange <= -f.causeTrade * scale) return EconomyCause.TradeDown;
        return EconomyCause.None;
    }
}

/// <summary>What happened to a town in the quadrum so far: the measures, gathered day by day and as events happen (EC1).</summary>
public sealed class EconomyQuadrum
{
    /// <summary>Growth summed over the days measured: in the temperatures the tile really had, and on its ordinary curve.</summary>
    public double realGrowth, ordinaryGrowth;
    /// <summary>Growth killed by frost this quadrum, already taken off <see cref="realGrowth"/> (WF1).</summary>
    public double frostLost;
    /// <summary>Growth a warning the evening before saved from frost this quadrum (WF3): kept in <see cref="realGrowth"/>, and counted here so the turn
    /// can say what the warnings were worth in silver.</summary>
    public double frostSaved;
    /// <summary>The growth this town usually loses to frost in this quadrum of the year, given back to the harvest before it is judged, so only a frost
    /// worse than usual counts against it. Set at the quadrum's turn from <see cref="EconomyPlace.frostUsual"/>; never saved.</summary>
    public double frostUsual;
    /// <summary>The days measured, the world's blight factor summed over them, and the tile's pollution last seen.</summary>
    public int days;
    public double blight;
    /// <summary>What fallout on its fields took of the harvest (WM37): each day's loss, 0 to 1, summed over the days measured. Already in <see cref="blight"/>; kept to name
    /// the cause.</summary>
    public double fallout;
    public float pollution;
    /// <summary>Trade that arrived, in silver; robbed, in silver; the spill from partners last quadrum; the trade's change from the last quadrum (set at the turn).</summary>
    public double trade, robbed, spill, tradeChange;
    /// <summary>Crop insurance's silver for this quadrum (CI3, CI5): what the town's policy paid out at the last turn, less the premium it paid then.
    /// Counted in the output as spill is, so a payout shows in the town's recovery.</summary>
    public double cover;
    /// <summary>What the colony's supplies under a contract are worth to the town's recovery this quadrum (CC4), already the rule's share of what came.</summary>
    public double supplied;
    /// <summary>Trade by sea (ST2): the silver of this quadrum's trade that came by ship, a part of <see cref="trade"/> and never added to it again; and
    /// the trips to or from it the sea turned back (ST3), each costing <see cref="EconomyRule.StormLoss"/>.</summary>
    public double bySea;
    public int stormbound;
    /// <summary>What the sea cost this quadrum's cargo (LR52), in silver: each voyage of the town's caught out in a sea above her limit, a share of
    /// what she carried (<see cref="EconomyFigures.seaCaughtOutShare"/>), and each wait in port for the weather, by its hours
    /// (<see cref="EconomyRule.HeldLoss"/>). A part of <see cref="StormLoss"/>.</summary>
    public double seaLost;
    /// <summary>What food landed by ship is worth to the town's recovery this quadrum (LR49), already the rule's share of what came
    /// (<see cref="CargoRule.FoodRecovery"/>).</summary>
    public double fedBySea;
    /// <summary>
    /// What its deals brought above (or, below 0, short of) its usual (world industry slice 2, piece 6, <see cref="GoodsTownRule.OutputChange"/>), in
    /// silver, set once a quadrum a few hours after the turn, so it counts in the next output; and why, for its card: the family that moved it most, and
    /// for a lack the town (by id, -1 none known) whose deal broke (<see cref="goodsBroke"/> the <see cref="DealBreak"/>, -1 for a seller only short).
    /// </summary>
    public double goods;
    public string goodsFamily = "";
    public int goodsFrom = -1, goodsBroke = -1;
    public int hits, peopleLost, warDays, neighboursFallen;
    public bool newOwner, nuclear;

    /// <summary>
    /// One day measured: the frost of its night first kills its share of the crop grown so far this quadrum (WF1; the crop is sown again, so what
    /// grew is lost, and a crop sown in an earlier quadrum is not counted, a simplification), then the day's growth in the temperature the tile
    /// really had and on its seasonal curve alone. Both in degrees: <paramref name="ordinary"/> the season's, <paramref name="real"/> with the
    /// day's own weather. A town <paramref name="warned"/> of the night's frost loses only part of what it would have (WF3). Returns the share the
    /// frost would have killed unwarned, 0 for a night without one, so the forecasts can be held to what came.
    /// </summary>
    public float Day(float ordinary, float real, EconomyFigures f, bool warned = false)
    {
        float killed = EconomyRule.FrostKill(real, f);
        if (killed > 0f && realGrowth > 0)
        {
            double lost = realGrowth * killed, saved = warned ? lost * Math.Clamp(f.frostWarnedSaves, 0f, 1f) : 0;
            realGrowth -= lost - saved;
            frostLost += lost - saved;
            frostSaved += saved;
        }
        realGrowth += EconomyRule.Growth(real);
        ordinaryGrowth += EconomyRule.Growth(ordinary);
        days++;
        return killed;
    }

    public float HarvestShare(EconomyFigures f) => EconomyRule.HarvestShare(realGrowth + frostUsual, ordinaryGrowth, days, days > 0 ? (float)(blight / days) : 1f, pollution, f);

    public float Damage(EconomyFigures f) => EconomyRule.Damage(hits, newOwner, nuclear, peopleLost, warDays, neighboursFallen, f);

    /// <summary>What the sea cost this quadrum's trade (ST3): the trips it turned back, and the cargo of voyages caught out in it (LR52).</summary>
    public double StormLoss(EconomyFigures f) => EconomyRule.StormLoss(stormbound, f) + Math.Max(0, seaLost);

    /// <summary>The share of this quadrum's trade so far that came by sea (ST2), 0 to 1.</summary>
    public double SeaShare => trade > 0 ? Math.Clamp(bySea / trade, 0.0, 1.0) : 0.0;

    public void Clear()
    {
        (realGrowth, ordinaryGrowth, days, blight, pollution, frostLost, frostUsual, frostSaved) = (0, 0, 0, 0, 0, 0, 0, 0);
        (trade, robbed, spill, tradeChange, cover, supplied, bySea, stormbound, fedBySea, seaLost) = (0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        (hits, peopleLost, warDays, neighboursFallen, newOwner, nuclear) = (0, 0, 0, 0, false, false);
        (goods, goodsFamily, goodsFrom, goodsBroke) = (0, "", -1, -1);
    }
}

/// <summary>
/// One place in the living economy: a town, a faction or the world. Its kept outputs (newest last) and their causes, its verdict and runs; for a town,
/// the quadrum being gathered, its trading partners and when it was last hit, last reached and last heard of. Saved as <b>one readable line</b>
/// (the living region's choice): <see cref="ToLine"/> and <see cref="Parse"/>.
/// </summary>
public sealed class EconomyPlace
{
    /// <summary>The place's key: "t" and a town's id, "f" and a faction's id, or "w" for the world.</summary>
    public string key = "";
    public readonly List<double> outputs = new();
    public readonly List<EconomyCause> causes = new();
    /// <summary>The verdict reached at each kept output, so a graph shows what was decided then.</summary>
    public readonly List<EconomyVerdict> verdicts = new();
    public VerdictRun run;
    public readonly EconomyQuadrum now = new();
    /// <summary>Trade with each partner town by its id, in silver, halved at each quadrum's turn (so it reads about the last two quadrums).</summary>
    public readonly Dictionary<int, double> partners = new();
    /// <summary>The partners whose trade with it came by sea (ST2), by id: a part of <see cref="partners"/>, forgotten when the partner is.</summary>
    public readonly HashSet<int> seaPartners = new();
    /// <summary>Ticks of the last hit, the last arrival, and the quadrum up to which the colony has heard its figures (-1: never).</summary>
    public int lastHit = -1, lastArrival = -1, heardTo = -1;
    /// <summary>The last quadrum's trade and the one before it, to average trade over two quadrums and tell its change; and the first quadrum this
    /// place was measured in.</summary>
    public double lastTrade, tradeBefore;
    public int firstQuadrum = -1;
    /// <summary>The share of its ordinary growth this town usually loses to frost in each quadrum of the year (WF1), and which of the four it has
    /// seen yet (a bit each): learned from its own seasons, so the first of each counts as usual.</summary>
    public readonly float[] frostUsual = new float[4];
    public int frostKnown;
    /// <summary>What the last turn's warnings saved the town, in silver of output (WF4): its output against what it would have been with the saved
    /// growth lost. Set by <see cref="Turn"/>; never saved, as it is read at that turn.</summary>
    public double frostSavedSilver;
    /// <summary>The town's own people living elsewhere, or gone for good (PL1), with fractions; and the people of other towns it hosts, by their town's id
    /// (PL2). Its people are those it was founded with, less the first, with the second (<c>PeopleLeavingRule.People</c>, in Signals and Society).</summary>
    public double away;
    public readonly Dictionary<int, double> guests = new();
    /// <summary>Crop insurance (CI1 to CI5): the harvest shares of the place's last quadrums, newest last, that its cover is priced from; whether a town
    /// holds a policy; a pool's reserve (on a faction's place: its towns' premiums in, their payouts out); and the silver a policy has paid in and been
    /// paid out, all told.</summary>
    public readonly List<float> shares = new();
    public bool insured;
    public double reserve, paidIn, paidOut;
    /// <summary>The harvest share the last turn kept, or -1 where the quadrum had no days measured. Set by <see cref="Turn"/> and
    /// <see cref="Harvest"/>; never saved, as it is read at that turn.</summary>
    public float shareNow = -1f;
    /// <summary>Why the last closed quadrum's goods moved it, where its cause was <see cref="EconomyCause.GoodsShort"/> or
    /// <see cref="EconomyCause.GoodsPlenty"/> (slice 2, piece 6): the quadrum's own <see cref="EconomyQuadrum.goodsFamily"/>, from and broke, kept at the
    /// turn for its card; empty and -1 otherwise.</summary>
    public string goodsLastFamily = "";
    public int goodsLastFrom = -1, goodsLastBroke = -1;

    public double Output => outputs.Count > 0 ? outputs[outputs.Count - 1] : 0.0;

    /// <summary>The output before this quadrum's, or the same with only one.</summary>
    public double LastOutput => outputs.Count > 1 ? outputs[outputs.Count - 2] : Output;

    public double Trend(EconomyFigures f) => EconomyRule.Trend(outputs.Count > 1 ? outputs.GetRange(0, outputs.Count - 1) : outputs, f);

    public double Gap(EconomyFigures f) => EconomyRule.Gap(Output, Trend(f));

    /// <summary>
    /// The usual in ordinary times, for the next output: the average of the last kept outputs, up to the trend's length, leaving out quadrums spent
    /// in hard times; the plain trend where every one was. A boom is measured against it, so climbing back after a disaster reads as recovery, not
    /// as a boom (found replaying a volcanic winter, 10 Dec 2026: most towns "boomed" for most of two years after it).
    /// </summary>
    public double OrdinaryTrend(EconomyFigures f)
    {
        int count = 0;
        double sum = 0;
        for (int i = outputs.Count - 1; i >= 0 && i >= outputs.Count - Math.Max(1, f.trendQuadrums); i--)
        {
            if (i < verdicts.Count && verdicts[i] == EconomyVerdict.Recession) continue;
            sum += outputs[i];
            count++;
        }
        return count > 0 ? sum / count : EconomyRule.Trend(outputs, f);
    }

    /// <summary>Adds a quadrum's output and cause, keeping at most <paramref name="keep"/>, and steps the verdict.</summary>
    public void Close(double output, EconomyCause cause, int keep, EconomyFigures f)
    {
        // A fall is measured against the trend this output is set against: the outputs kept before it.
        bool fell = outputs.Count > 0 && EconomyRule.Fell(Output, output, EconomyRule.Trend(outputs, f), f);
        // Taken before this output is added, while the kept outputs and their verdicts still line up.
        double ordinary = OrdinaryTrend(f);
        outputs.Add(output);
        causes.Add(cause);
        while (outputs.Count > Math.Max(1, keep)) outputs.RemoveAt(0);
        while (causes.Count > outputs.Count) causes.RemoveAt(0);
        // The first quadrum starts the trend at its own output: no history before it is invented.
        run = outputs.Count == 1 && verdicts.Count == 0 ? new VerdictRun(EconomyVerdict.Normal, 0, 0)
            : EconomyRule.Step(run, Gap(f), fell, f, EconomyRule.Gap(output, ordinary));
        verdicts.Add(run.Verdict);
        while (verdicts.Count > outputs.Count) verdicts.RemoveAt(0);
    }

    /// <summary>
    /// The world's quadrum ends: its output closed as any place's, then its verdict made by breadth (<see cref="EconomyRule.Breadth"/>) from the
    /// shares of the world's output made in towns in hard times and in a boom.
    /// </summary>
    public void CloseWorld(double output, double hard, double good, int keep, EconomyFigures f)
    {
        EconomyVerdict was = run.Verdict;
        Close(output, EconomyCause.None, keep, f);
        EconomyVerdict wide = EconomyRule.Breadth(run.Verdict, was, hard, good, f);
        if (wide == run.Verdict) return;
        run = run with { Verdict = wide };
        verdicts[verdicts.Count - 1] = wide;
    }

    /// <summary>
    /// A party or a ship of one town reached another (EC4; ST2 by sea): the same silver is trade for both, and each is the other's partner by it, so
    /// the spill follows the way the trade really went. By sea, the silver also counts as trade by sea, and each marks the other a partner by sea.
    /// </summary>
    public static void Partnered(EconomyPlace from, int fromId, EconomyPlace to, int toId, double silver, bool bySea)
    {
        if (silver <= 0) return;
        from.now.trade += silver;
        to.now.trade += silver;
        from.partners[toId] = from.partners.TryGetValue(toId, out double a) ? a + silver : silver;
        to.partners[fromId] = to.partners.TryGetValue(fromId, out double b) ? b + silver : silver;
        if (!bySea) return;
        from.now.bySea += silver;
        to.now.bySea += silver;
        from.seaPartners.Add(toId);
        to.seaPartners.Add(fromId);
    }

    /// <summary>
    /// Goods felt in this town (world industry slice 2, piece 6, IN18, IN22): <paramref name="silver"/> goes to the quadrum being gathered, so it counts
    /// in the next output, with its reason for the card (the family, the town by id whose deal broke or fell short, -1 for none, and the break's reason,
    /// -1 for none); and each deal partner by id counts as a trading partner for the spill (EC4) by the deal's worth, <b>never as trade</b>, so the deals'
    /// own worth adds nothing to output. Called only through <c>IndustryTownFelt.ApplyTo</c>, which the game and the replay share.
    /// </summary>
    public void Feel(double silver, string family, int from, int broke, IEnumerable<(int Id, double Silver)> dealPartners)
    {
        if (silver != 0.0) (now.goods, now.goodsFamily, now.goodsFrom, now.goodsBroke) = (now.goods + silver, family, from, broke);
        foreach ((int id, double worth) in dealPartners)
            if (worth > 0.0) partners[id] = (partners.TryGetValue(id, out double had) ? had : 0.0) + worth;
    }

    /// <summary>
    /// A town's quadrum ends (EC2, EC4), the part that needs no game: its trade is averaged over the quadrums set, its output summed and set against
    /// its trend, its verdict stepped, and its gap added to <paramref name="spill"/> for each partner, by the partner's key, for next quadrum; then
    /// the quadrum being gathered is cleared and its partners' trade halved. Returns the output. The game's turn and the replay tool both call it,
    /// so neither holds a copy.
    /// </summary>
    public double Turn(int people, EconomyFigures f, IDictionary<int, double> spill, int season = -1)
    {
        EconomyQuadrum q = now;
        LearnFrost(season, f);
        // Robbed goods, and trips the sea turned back (ST3), are trade that never came.
        double moved = q.trade - q.robbed - q.StormLoss(f);
        bool two = f.tradeQuadrums >= 2 && outputs.Count > 0;
        // What the output counts as trade, and what the last quadrum's counted: the first quadrum has only itself, the second only one before it.
        double counted = two ? (moved + lastTrade) / 2 : moved;
        double countedBefore = two && outputs.Count > 1 ? (lastTrade + tradeBefore) / 2 : lastTrade;
        q.tradeChange = outputs.Count == 0 ? 0 : counted - countedBefore;
        float share = q.days > 0 ? q.HarvestShare(f) : 1f;
        // What its deals brought above or below its usual (slice 2, piece 6) counts beside spill: never as trade, so it is not averaged or partnered.
        double beside = counted + q.spill + q.cover + q.supplied + q.fedBySea + q.goods;
        double output = EconomyRule.Output(people, share, beside, q.Damage(f), f);
        frostSavedSilver = q.days > 0 && q.frostSaved > 0
            ? Math.Max(0, output - EconomyRule.Output(people, EconomyRule.HarvestShare(q.realGrowth + q.frostUsual - q.frostSaved, q.ordinaryGrowth, q.days,
                (float)(q.blight / q.days), q.pollution, f), beside, q.Damage(f), f))
            : 0;
        EconomyCause cause = EconomyRule.MainCause(q, Output, output, f);
        Close(output, cause, f.trendQuadrums, f);
        (goodsLastFamily, goodsLastFrom, goodsLastBroke) = cause is EconomyCause.GoodsShort or EconomyCause.GoodsPlenty
            ? (q.goodsFamily, q.goodsFrom, q.goodsBroke) : ("", -1, -1);
        KeepShare(q.days > 0 ? share : -1f, f);
        double trend = Trend(f), all = 0;
        foreach (double value in partners.Values) all += value;
        if (all > 0)
            foreach (KeyValuePair<int, double> partner in partners)
                spill[partner.Key] = (spill.TryGetValue(partner.Key, out double had) ? had : 0) + EconomyRule.Spill(output, trend, partner.Value / all, partner.Value, f);
        (tradeBefore, lastTrade) = (lastTrade, moved);
        q.Clear();
        foreach (int id in partners.Keys.ToList())
            if ((partners[id] *= 0.5) < 0.5)
            {
                partners.Remove(id);
                seaPartners.Remove(id);
            }
        return output;
    }

    /// <summary>
    /// A place with no output of its own closes its quadrum's harvest (CI1: the colony's tile, measured as a town's): its frost set against its usual,
    /// its harvest share kept for its cover's price, and the quadrum cleared. Returns the share, or -1 with no day measured.
    /// </summary>
    public float Harvest(int season, EconomyFigures f)
    {
        LearnFrost(season, f);
        float share = now.days > 0 ? now.HarvestShare(f) : -1f;
        KeepShare(share, f);
        now.Clear();
        return share;
    }

    /// <summary>Keeps a quadrum's harvest share, at most <see cref="EconomyFigures.insuranceHistory"/>; -1, a quadrum not measured, keeps nothing.</summary>
    void KeepShare(float share, EconomyFigures f)
    {
        shareNow = share;
        if (share < 0f) return;
        shares.Add(share);
        while (shares.Count > Math.Max(1, f.insuranceHistory)) shares.RemoveAt(0);
    }

    /// <summary>
    /// The quadrum's frost set against the town's usual for this quadrum of the year (0 to 3; -1 for none known): the usual loss is given back to the
    /// harvest before it is judged, then the usual moves towards this year's by <see cref="EconomyFigures.frostLearn"/>. The first of each quadrum is
    /// its own usual, so a town new to the economy, or a save new to frost, reads its first frosts as the season.
    /// </summary>
    public void LearnFrost(int season, EconomyFigures f)
    {
        EconomyQuadrum q = now;
        if (season is < 0 or > 3 || q.ordinaryGrowth <= 0) return;
        float lost = (float)Math.Clamp(q.frostLost / q.ordinaryGrowth, 0.0, 1.0);
        int bit = 1 << season;
        if ((frostKnown & bit) == 0)
        {
            frostUsual[season] = lost;
            frostKnown |= bit;
        }
        q.frostUsual = Math.Min(frostUsual[season] * q.ordinaryGrowth, q.ordinaryGrowth);
        frostUsual[season] += (lost - frostUsual[season]) * Math.Clamp(f.frostLearn, 0f, 1f);
    }

    /// <summary>The trend each kept output was set against: the average of the outputs before it that are still kept (the first against itself).</summary>
    public List<double> Trends(EconomyFigures f)
    {
        var trends = new List<double>(outputs.Count);
        for (int i = 0; i < outputs.Count; i++) trends.Add(i == 0 ? outputs[0] : EconomyRule.Trend(outputs.GetRange(0, i), f));
        return trends;
    }

    static string N(double value) => Math.Round(value, 1, MidpointRounding.AwayFromZero).ToString("0.#", CultureInfo.InvariantCulture);

    /// <summary>A growth sum, kept to three places: at one, every load of a game rounded a town's sums again and lost a little growth.</summary>
    static string G(double value) => Math.Round(value, 3, MidpointRounding.AwayFromZero).ToString("0.###", CultureInfo.InvariantCulture);

    static double D(string text) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ? value : 0.0;

    static int I(string text) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : 0;

    /// <summary>The saved line: fields split by '|', lists by ';' (partners as id=silver). Readable, about 100 bytes a town.</summary>
    public string ToLine()
    {
        var q = now;
        var line = new StringBuilder(key);
        line.Append('|').Append((int)run.Verdict).Append(';').Append(run.FallRun).Append(';').Append(run.HighRun);
        line.Append('|').Append(string.Join(";", outputs.Select(N)));
        line.Append('|').Append(string.Join(";", causes.Select(static c => ((int)c).ToString(CultureInfo.InvariantCulture))));
        line.Append('|').Append(G(q.realGrowth)).Append(';').Append(G(q.ordinaryGrowth)).Append(';').Append(q.days).Append(';').Append(N(q.blight)).Append(';')
            .Append(Math.Round(q.pollution, 2).ToString("0.##", CultureInfo.InvariantCulture)).Append(';').Append(G(q.frostLost)).Append(';').Append(G(q.frostSaved))
            .Append(';').Append(G(q.fallout));
        line.Append('|').Append(N(q.trade)).Append(';').Append(N(q.robbed)).Append(';').Append(N(q.spill)).Append(';').Append(N(lastTrade)).Append(';').Append(N(tradeBefore));
        line.Append('|').Append(q.hits).Append(';').Append(q.peopleLost).Append(';').Append(q.warDays).Append(';').Append(q.neighboursFallen).Append(';')
            .Append(q.newOwner ? 1 : 0).Append(';').Append(q.nuclear ? 1 : 0);
        line.Append('|').Append(lastHit).Append(';').Append(lastArrival).Append(';').Append(heardTo).Append(';').Append(firstQuadrum);
        line.Append('|').Append(string.Join(";", partners.Where(static p => p.Value >= 0.5).Select(static p => p.Key.ToString(CultureInfo.InvariantCulture) + "=" + N(p.Value))));
        line.Append('|').Append(string.Concat(verdicts.Select(static v => (char)('0' + (int)v))));
        line.Append('|').Append(frostKnown).Append(';').Append(string.Join(";", frostUsual.Select(static u => G(u))));
        line.Append('|').Append(G(away));
        foreach (KeyValuePair<int, double> guest in guests.Where(static g => g.Value > 0))
            line.Append(';').Append(guest.Key.ToString(CultureInfo.InvariantCulture)).Append('=').Append(G(guest.Value));
        line.Append('|').Append(insured ? 1 : 0).Append(';').Append(N(reserve)).Append(';').Append(N(paidIn)).Append(';').Append(N(paidOut)).Append(';').Append(N(q.cover));
        line.Append('|').Append(string.Join(";", shares.Select(static s => G(s))));
        line.Append('|').Append(N(q.supplied));
        line.Append('|').Append(N(q.bySea)).Append(';').Append(q.stormbound).Append(';').Append(N(q.seaLost));
        line.Append('|').Append(string.Join(";", seaPartners.Where(partners.ContainsKey).Select(static id => id.ToString(CultureInfo.InvariantCulture))));
        line.Append('|').Append(N(q.fedBySea));
        // Deals felt (slice 2, piece 6, Framework 0.783.0): the quadrum's goods silver and why, then the last closed quadrum's why.
        line.Append('|').Append(N(q.goods)).Append(';').Append(q.goodsFamily).Append(';').Append(q.goodsFrom).Append(';').Append(q.goodsBroke);
        line.Append('|').Append(goodsLastFamily).Append(';').Append(goodsLastFrom).Append(';').Append(goodsLastBroke);
        return line.ToString();
    }

    /// <summary>Reads a saved line; null for one that cannot be read. Fields a line lacks keep their defaults, so an older line still loads.</summary>
    public static EconomyPlace? Parse(string? line)
    {
        if (string.IsNullOrWhiteSpace(line)) return null;
        string[] fields = line!.Split('|');
        if (fields[0].Length == 0) return null;
        var place = new EconomyPlace { key = fields[0] };
        string[] Part(int index) => index < fields.Length && fields[index].Length > 0 ? fields[index].Split(';') : Array.Empty<string>();
        string[] run = Part(1);
        if (run.Length >= 3) place.run = new VerdictRun((EconomyVerdict)Math.Clamp(I(run[0]), 0, 2), I(run[1]), I(run[2]));
        place.outputs.AddRange(Part(2).Select(D));
        place.causes.AddRange(Part(3).Select(static c => (EconomyCause)Math.Clamp(I(c), 0, (int)EconomyCause.Fallout)));
        while (place.causes.Count < place.outputs.Count) place.causes.Insert(0, EconomyCause.None);
        while (place.causes.Count > place.outputs.Count) place.causes.RemoveAt(0);
        var q = place.now;
        if (Part(4) is { Length: >= 5 } h) (q.realGrowth, q.ordinaryGrowth, q.days, q.blight, q.pollution) = (D(h[0]), D(h[1]), I(h[2]), D(h[3]), (float)D(h[4]));
        if (Part(4) is { Length: >= 6 } hf) q.frostLost = D(hf[5]);
        if (Part(4) is { Length: >= 7 } hs) q.frostSaved = D(hs[6]);
        if (Part(4) is { Length: >= 8 } hh) q.fallout = D(hh[7]);
        // A line from before trade was averaged has no trade before the last: the last stands for it, so no change is read into the load.
        if (Part(5) is { Length: >= 4 } t)
            (q.trade, q.robbed, q.spill, place.lastTrade, place.tradeBefore) = (D(t[0]), D(t[1]), D(t[2]), D(t[3]), D(t.Length > 4 ? t[4] : t[3]));
        if (Part(6) is { Length: >= 6 } d) (q.hits, q.peopleLost, q.warDays, q.neighboursFallen, q.newOwner, q.nuclear) = (I(d[0]), I(d[1]), I(d[2]), I(d[3]), d[4] == "1", d[5] == "1");
        if (Part(7) is { Length: >= 4 } a) (place.lastHit, place.lastArrival, place.heardTo, place.firstQuadrum) = (I(a[0]), I(a[1]), I(a[2]), I(a[3]));
        foreach (string pair in Part(8))
        {
            int at = pair.IndexOf('=');
            if (at > 0) place.partners[I(pair.Substring(0, at))] = D(pair.Substring(at + 1));
        }
        if (fields.Length > 9) place.verdicts.AddRange(fields[9].Where(static c => c is >= '0' and <= '2').Select(static c => (EconomyVerdict)(c - '0')));
        while (place.verdicts.Count < place.outputs.Count) place.verdicts.Insert(0, EconomyVerdict.Normal);
        while (place.verdicts.Count > place.outputs.Count) place.verdicts.RemoveAt(0);
        if (Part(10) is { Length: >= 5 } u)
        {
            place.frostKnown = I(u[0]) & 15;
            for (int i = 0; i < 4; i++) place.frostUsual[i] = (float)Math.Clamp(D(u[i + 1]), 0, 1);
        }
        // Who is away and who is hosted (PL1, PL2), since Radio 0.384.0.
        string[] people = Part(11);
        if (people.Length > 0) place.away = Math.Max(0, D(people[0]));
        foreach (string pair in people.Skip(1))
        {
            int at = pair.IndexOf('=');
            if (at > 0 && D(pair.Substring(at + 1)) is > 0 and var count) place.guests[I(pair.Substring(0, at))] = count;
        }
        // Crop insurance (CI1 to CI5), since Framework 0.602.0: the policy, the reserve, what was paid in and out, this quadrum's cover, the shares.
        if (Part(12) is { Length: >= 5 } c)
            (place.insured, place.reserve, place.paidIn, place.paidOut, q.cover) = (c[0] == "1", Math.Max(0, D(c[1])), Math.Max(0, D(c[2])), Math.Max(0, D(c[3])), D(c[4]));
        place.shares.AddRange(Part(13).Select(static s => (float)Math.Max(0, D(s))));
        // Supplies under a contract (CC4), since Framework 0.603.0.
        if (Part(14) is { Length: >= 1 } s) q.supplied = Math.Max(0, D(s[0]));
        // Trade by sea and trips the sea turned back (ST2, ST3), and the partners by sea, since Framework 0.609.0.
        if (Part(15) is { Length: >= 2 } sea) (q.bySea, q.stormbound) = (Math.Max(0, D(sea[0])), Math.Max(0, I(sea[1])));
        // Cargo the sea cost voyages caught out (LR52), since Framework 0.672.0: a line from before has none.
        if (Part(15) is { Length: >= 3 } lost) q.seaLost = Math.Max(0, D(lost[2]));
        foreach (string id in Part(16))
            if (place.partners.ContainsKey(I(id))) place.seaPartners.Add(I(id));
        // Food landed by ship (LR49), since Framework 0.652.0.
        if (Part(17) is { Length: >= 1 } fed) q.fedBySea = Math.Max(0, D(fed[0]));
        // Deals felt (slice 2, piece 6), since Framework 0.783.0: a line from before has none.
        if (Part(18) is { Length: >= 4 } goods) (q.goods, q.goodsFamily, q.goodsFrom, q.goodsBroke) = (D(goods[0]), goods[1], I(goods[2]), I(goods[3]));
        if (Part(19) is { Length: >= 3 } last) (place.goodsLastFamily, place.goodsLastFrom, place.goodsLastBroke) = (last[0], I(last[1]), I(last[2]));
        return place;
    }
}
