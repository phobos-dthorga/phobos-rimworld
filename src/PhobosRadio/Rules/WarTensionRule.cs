using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The figures of wars of ours between two factions (Framework 0.664.0; docs/development/client-states-wars-diplomacy.md, slice 6, WA1 to WA13).
/// <b>Every figure here is the agent's [A]</b>, tried on the owner's world (PG22, 13 Dec 2026) and for the owner to tune in play. They live on the
/// radio's rules Def, so a pack of Defs can change them.
/// </summary>
public sealed class WarFigures
{
    // Tension (WA1): five parts, weighed. The weights add up to 1, so a pair with every part full is at 1.
    /// <summary>The border's weight: how many of the two factions' towns face each other.</summary>
    public float borderWeight = 0.3f;
    /// <summary>Hunger beside plenty's weight: one side's facing towns in hard times beside the other's not.</summary>
    public float hungerWeight = 0.2f;
    /// <summary>Old losses' weight: towns each has taken from the other, fading.</summary>
    public float lossWeight = 0.3f;
    /// <summary>Faiths at odds' weight: two different faiths, one of them a faith of conquest.</summary>
    public float faithWeight = 0.1f;
    /// <summary>Goodwill's weight: hostile adds, allied takes away.</summary>
    public float goodwillWeight = 0.1f;
    /// <summary>
    /// The colony's defence treaty or alliance with a faction's enemy (Framework 0.694.0, slice 7's DS13): added on top of the five, only in a pair with the
    /// colony, so the whole may be clamped at 1.
    /// </summary>
    public float pactWeight = 0.15f;
    /// <summary>
    /// A neighbour's worry over the colony's missile boat, once it knows of one (Radio 0.584.0; WM13 in docs/development/strategic-submarine-world.md, the owner's
    /// card wm-arms-tension: "Yes, a small part named arms, up to 0.1"): added on top, only in a pair with the colony, never for an ally.
    /// </summary>
    public float armsWeight = 0.1f;
    /// <summary>
    /// Facing towns (of both sides together) at which the border part is full. Tried on PG22: a share of all a pair's towns scored a large faction's
    /// long border at most 0.09 of 0.3, so a count it is.
    /// </summary>
    public int borderFull = 12;
    /// <summary>
    /// Fronts and tension on land (Framework 0.698.0; docs/development/territories.md, TE17): two towns of a war's sides face each other when their
    /// land touches, or across this many steps or fewer of nobody's land, so wars still find each other across wild land. Tried on the owner's World
    /// War (PG1, 15 Dec 2026, python scripts/war-replay.py): at the record's first 6, 27 towns faced an enemy as the war began against 121 by distance,
    /// and border tension summed to a third of today's; at 20, 57 faced, the war took 22 towns against 23 by distance, and tension summed about the same.
    /// </summary>
    public int frontWildSteps = 20;
    /// <summary>TE17: edges of border two factions share (touching, and across <see cref="frontWildSteps"/> of wild land) at which the border part is full.</summary>
    public int borderEdgesFull = 60;
    /// <summary>Old losses, faded, at which the loss part is full.</summary>
    public float lossFull = 4f;
    /// <summary>Days over which a town lost fades from memory: three years.</summary>
    public int lossFadeDays = 180;
    /// <summary>Tension past which the pair's goodwill falls each quadrum, and the radio and the gazette tell of the quarrel.</summary>
    public float pastHalf = 0.5f;
    /// <summary>How much goodwill a pair past half loses each quadrum: a little, so trade and the game's own relations feel it first.</summary>
    public int goodwillFall = 5;

    // A war begins (WA3, WA13): the line is the player's choice, "How warlike the world is".
    /// <summary>
    /// The tension a pair must reach for a war to begin, by the setting's three choices: Quiet, Grudges and hard borders (the default, the owner's
    /// 0.5 of 13 Dec 2026), and Restless. Tried on PG22 at 0.6, 0.5 and 0.4: 2, 7 and 10 pairs of other factions past the line.
    /// </summary>
    public float quietLine = 0.6f, grudgesLine = 0.5f, restlessLine = 0.4f;
    /// <summary>
    /// Hope: how many times the other's strength along their shared front the side that would begin a war must have. A quarter more, so a war is begun
    /// by the side that expects to win it, never by an even match.
    /// </summary>
    public float hopeMargin = 1.25f;
    /// <summary>
    /// The same for a side that is deterred (Radio 0.584.0; WM9, the owner's card wm-deter-where: "they need twice your strength"): what it needs before it begins
    /// a war on the colony, or on a client of the colony's, while it knows of a missile boat at sea and cannot find her.
    /// </summary>
    public float deterredHopeMargin = 2f;
    /// <summary>A faction that has lost this share of what it began a war with is losing it, and starts no other (WA3).</summary>
    public float losingShare = 0.25f;
    /// <summary>Goodwill set between two factions when a war of ours begins between them: as a World War sets it across its blocs (WW8).</summary>
    public int warGoodwill = -100;

    // Fought by fronts (WA4).
    /// <summary>Quadrums in a row a town must hold while pressed or cut off before it is besieged: two, a half year.</summary>
    public int siegeQuadrums = 2;
    /// <summary>What a besieged town's own strength counts for: three quarters, so it falls the sooner.</summary>
    public float siegeStrength = 0.75f;

    // Ending (WA6). Weariness is measured by the World War's own lines (WorldWarFigures: half the towns lost, two years of hard times).
    /// <summary>
    /// Days of truce after a war of ours between two factions, and after the colony's (WA6): the owner's card 6 of 13 Dec 2026, "One year, 60 days".
    /// </summary>
    public int truceDays = 60;
    /// <summary>
    /// The share of the foe's towns facing its own that the side that began a war must hold for its cause to be answered (a border, hunger, faith or
    /// ill will): a quarter, so a war is not over with its first town. The owner's choice [O], by card on 14 Dec 2026: "A quarter of the foe's
    /// facing towns".
    /// </summary>
    public float causeShare = 0.25f;

    // The colony's own wars (WA7 to WA9, Framework 0.676.0).
    /// <summary>Days a wrong done to the colony gives it a cause for war: a year (WA7, the design's "within the last year").</summary>
    public int causeDays = 60;
    /// <summary>The war score's deeds (WA8), RimPacts' points kept as starting figures: a town taken by the colony's side (a client, or a town the colony holds).</summary>
    public int scoreTownBySide = 18;
    /// <summary>A town of the foe's taken by the colony's own people, on its map.</summary>
    public int scoreTownByColony = 25;
    /// <summary>A raid of the foe's beaten off one of the colony's homes.</summary>
    public int scoreRepelled = 5;
    /// <summary>A town the colony held, lost to the foe.</summary>
    public int scoreHeldLost = -20;
    /// <summary>A town of a client of the colony's, lost to the foe.</summary>
    public int scoreClientLost = -25;
    /// <summary>
    /// The score at which the foe offers peace, and at or past which (either way) it accepts the colony's asking (WA9, the owner's card 4: "the foe offers at
    /// 30"): at +30 it gives in, at -30 it takes a peace on its own terms. The bands of the terms too: won at +30 or more, lost at -30 or less, close between.
    /// </summary>
    public int peaceScore = 30;
    /// <summary>Won: the share of what the foe's towns have put by (LR29) and of the silver in its nearest towns' shops paid as reparations.</summary>
    public float reparationShare = 0.5f;
    /// <summary>How many of the foe's towns nearest the colony pay from their shops' silver; the rest pay from their savings only.</summary>
    public int reparationTowns = 3;
    /// <summary>Lost: the silver the colony pays for each point the score is below nothing, from what it has at home.</summary>
    public int lostSilverPerPoint = 20;

    // Client states in the colony's wars (WA11, Framework 0.694.0; the owner's cards S8 and S9 of 15 Dec 2026).
    /// <summary>A client joins the colony's war only with its loyalty above this (WA11: "above half").</summary>
    public float clientJoinLoyalty = 50f;
    /// <summary>The share of its year's output a client's war costs it for each quadrum it fights, counted towards its burden (card S9: a tenth).</summary>
    public float clientWarShare = 0.1f;
}

/// <summary>How a client state answers the colony's war (WA11): why it joins, or why it stays out.</summary>
public enum ClientWarAnswer
{
    /// <summary>Loyal enough, with a town within a front's reach of the foe: it fights.</summary>
    Joins,
    /// <summary>Every town of its own is held by another: it stays on the colony's side, with nothing to fight from (the owner's card bh-occupied-client).</summary>
    Occupied,
    /// <summary>Its own war with the foe was folded into the colony's: it fights for its own towns.</summary>
    Defending,
    /// <summary>Its loyalty is not above the line.</summary>
    Loyalty,
    /// <summary>None of its towns is within a front's reach of a town the foe holds.</summary>
    NoReach,
}

/// <summary>The terms of a peace with the colony, from the war score (WA9).</summary>
public enum ColonyTerms
{
    /// <summary>The colony is ahead by the peace score or more: reparations, and its held towns are its to place.</summary>
    Won,
    /// <summary>Neither is far ahead: a white peace, every town given back.</summary>
    Close,
    /// <summary>The foe is ahead by the peace score or more: the colony gives back what it holds and pays.</summary>
    Lost,
}

/// <summary>A deed that moves the war score of a war with the colony (WA8).</summary>
public enum ScoreDeed
{
    TownBySide,
    TownByColony,
    Repelled,
    HeldLost,
    ClientLost,
}

/// <summary>How a war of ours between two factions came to an end (WA6): the case its peace is told and noted by.</summary>
public enum PeaceWay
{
    /// <summary>Not ending.</summary>
    None,
    /// <summary>A side past its line asked for peace, and gives back what it holds.</summary>
    Asked,
    /// <summary>The side that began it has what it went to war over, and offers peace on its own terms.</summary>
    Offered,
    /// <summary>A side holds no towns, or nearly all of its towns are held by the other: it is beaten.</summary>
    Beaten,
    /// <summary>Both are worn out and their fronts have not moved for a year: each keeps what it holds.</summary>
    Ceasefire,
}

/// <summary>One side of a war between two factions as it stands (WA6): its weariness as a World War bloc's, the towns it holds, and its cause answered.</summary>
public readonly record struct WarSide(BlocWeariness Weariness, int Holds, bool CauseAnswered);

/// <summary>How warlike the world is (WA13): the player's choice of the line a pair's tension must pass for a war to begin. Saved by name.</summary>
public enum Warlike
{
    /// <summary>Wars almost only where towns were taken from each other.</summary>
    Quiet,
    /// <summary>Old losses, and long hostile borders where a faith of conquest presses: the default.</summary>
    Grudges,
    /// <summary>Any pressing border.</summary>
    Restless,
}

/// <summary>What a pair's tension is made of (WA1), each part already weighed, so they add up to the whole.</summary>
/// <para><see cref="Pact"/> (Framework 0.694.0, slice 7's DS13): the colony's defence treaty or alliance with this faction's enemy; only a pair with the
/// colony has it.</para>
/// <para><see cref="Arms"/> (Radio 0.584.0, WM13): a neighbour's worry over a missile boat of the colony's it knows of; only a pair with the colony has it.</para>
public readonly record struct TensionParts(double Border, double Hunger, double Losses, double Faith, double Goodwill, double Pact = 0.0, double Arms = 0.0)
{
    /// <summary>The pair's tension: the parts added, from 0 to 1 (allied goodwill may take a little away).</summary>
    public double Total => Math.Clamp(Border + Hunger + Losses + Faith + Goodwill + Pact + Arms, 0.0, 1.0);

    /// <summary>The largest part: what a war between them would be over (WA3).</summary>
    public TensionCause Cause
    {
        get
        {
            TensionCause cause = TensionCause.Border;
            double most = Border;
            if (Losses > most) (cause, most) = (TensionCause.Losses, Losses);
            if (Hunger > most) (cause, most) = (TensionCause.Hunger, Hunger);
            if (Faith > most) (cause, most) = (TensionCause.Faith, Faith);
            if (Goodwill > most) (cause, most) = (TensionCause.Goodwill, Goodwill);
            if (Pact > most) (cause, most) = (TensionCause.Pact, Pact);
            if (Arms > most) cause = TensionCause.Arms;
            return cause;
        }
    }
}

/// <summary>What a war between two factions would be over: the largest part of their tension (WA3). Saved by name, never shown as it is.</summary>
public enum TensionCause
{
    Border,
    Losses,
    Hunger,
    Faith,
    Goodwill,
    /// <summary>The colony's pact with this faction's enemy (DS13).</summary>
    Pact,
    /// <summary>The colony's missile boat (WM13, Radio 0.584.0).</summary>
    Arms,
}

/// <summary>
/// The game-free rules of tension between neighbours (Framework 0.664.0; WA1, WA2): worked out from facts each game supplies (towns facing, their
/// economy, towns lost, faiths, goodwill), never rolled.
/// </summary>
public static class WarTensionRule
{
    /// <summary>The border's share, before its weight: facing towns of both sides, full at <see cref="WarFigures.borderFull"/>.</summary>
    public static double Border(int facing, WarFigures f) => f.borderFull <= 0 ? 0.0 : Math.Min(1.0, Math.Max(0, facing) / (double)f.borderFull);

    /// <summary>
    /// The border's share by land (TE17), before its weight: the edges of border the two factions share, touching and across wild land, full at
    /// <see cref="WarFigures.borderEdgesFull"/>.
    /// </summary>
    public static double BorderByLand(int edges, WarFigures f) =>
        f.borderEdgesFull <= 0 ? 0.0 : Math.Min(1.0, Math.Max(0, edges) / (double)f.borderEdgesFull);

    /// <summary>
    /// Hunger beside plenty's share, before its weight: one side's facing towns in hard times beside the other's not, the hungrier way round. Each
    /// share is of that side's own facing towns.
    /// </summary>
    public static double Hunger(double hardShareA, double hardShareB)
    {
        double a = Math.Clamp(hardShareA, 0.0, 1.0), b = Math.Clamp(hardShareB, 0.0, 1.0);
        return Math.Max(a * (1.0 - b), b * (1.0 - a));
    }

    /// <summary>What one town lost so many ticks ago still counts for (WA2): all of it at once, fading evenly to none at <see cref="WarFigures.lossFadeDays"/>.</summary>
    public static double LossLeft(int ageTicks, int ticksPerDay, WarFigures f)
    {
        double fade = (double)f.lossFadeDays * ticksPerDay;
        return fade <= 0 ? 0.0 : Math.Clamp(1.0 - Math.Max(0, ageTicks) / fade, 0.0, 1.0);
    }

    /// <summary>Whether a loss so old is forgotten, and may be dropped from the ledger.</summary>
    public static bool LossForgotten(int ageTicks, int ticksPerDay, WarFigures f) => LossLeft(ageTicks, ticksPerDay, f) <= 0.0;

    /// <summary>Old losses' share, before its weight: the losses between the pair, faded, full at <see cref="WarFigures.lossFull"/>.</summary>
    public static double Losses(double fadedLosses, WarFigures f) => f.lossFull <= 0f ? 0.0 : Math.Min(1.0, Math.Max(0.0, fadedLosses) / f.lossFull);

    /// <summary>Faiths at odds' share, before its weight: two different faiths, one of them a faith of conquest (Supremacist or Raider in RimWorld).</summary>
    public static double Faith(bool differentFaiths, bool eitherConquers) => differentFaiths && eitherConquers ? 1.0 : 0.0;

    /// <summary>Goodwill's share, before its weight: -1 fully allied to 1 fully hostile, from the game's goodwill of -100 to 100.</summary>
    public static double Goodwill(int goodwill) => Math.Clamp(-goodwill / 100.0, -1.0, 1.0);

    /// <summary>
    /// A pair's tension by its parts (WA1), each share weighed. Where <paramref name="borderEdges"/> is given (TE17, Framework 0.719.0: territory
    /// worked out), the border part is the length of the border they share, by <see cref="BorderByLand"/>; else the facing towns, by <see cref="Border"/>.
    /// </summary>
    public static TensionParts Parts(int facing, double hardShareA, double hardShareB, double fadedLosses, bool differentFaiths, bool eitherConquers,
        int goodwill, WarFigures f, bool pactWithEnemy = false, int borderEdges = -1, double armsWorry = 0.0) => new(
        f.borderWeight * (borderEdges >= 0 ? BorderByLand(borderEdges, f) : Border(facing, f)),
        f.hungerWeight * Hunger(hardShareA, hardShareB),
        f.lossWeight * Losses(fadedLosses, f),
        f.faithWeight * Faith(differentFaiths, eitherConquers),
        f.goodwillWeight * Goodwill(goodwill),
        pactWithEnemy ? f.pactWeight : 0.0,
        f.armsWeight * Math.Clamp(armsWorry, 0.0, 1.0));

    /// <summary>Whether a pair's tension is past half (<see cref="WarFigures.pastHalf"/>): its goodwill falls each quadrum, and its quarrel is news.</summary>
    public static bool PastHalf(double tension, WarFigures f) => tension >= f.pastHalf;

    /// <summary>The line a pair's tension must reach for a war to begin (WA3), by the player's choice (WA13).</summary>
    public static double Line(Warlike warlike, WarFigures f) => warlike switch
    {
        Warlike.Quiet => f.quietLine,
        Warlike.Restless => f.restlessLine,
        _ => f.grudgesLine,
    };

    /// <summary>Whether a pair's tension has reached the line for a war to begin.</summary>
    public static bool PastLine(double tension, Warlike warlike, WarFigures f) => tension >= Line(warlike, f);

    /// <summary>
    /// Whether the side that would begin a war has hope (WA3): along their shared front it is at least <see cref="WarFigures.hopeMargin"/> times as
    /// strong as the other (or <see cref="WarFigures.deterredHopeMargin"/> times where it is deterred, WM9), no truce holds between them, and it is
    /// losing no war of its own.
    /// </summary>
    public static bool Hope(double own, double other, bool truce, bool losing, WarFigures f, bool deterred = false) =>
        !truce && !losing && own > 0.0 && own >= Math.Max(0.0, other) * DeterrenceRule.Margin(deterred, f);

    /// <summary>Whether a faction that has lost so much of what it began a war with is losing it (WA3): a quarter or more.</summary>
    public static bool Losing(double lostShare, WarFigures f) => lostShare >= f.losingShare;

    /// <summary>
    /// Which side of a pair would begin their war (WA3): the one stronger along their shared front, 1 for the first and 2 for the second, or 0 when
    /// neither has hope. Only the stronger can have hope, since hope is being a quarter stronger. <paramref name="deterredA"/> and
    /// <paramref name="deterredB"/>: each is deterred from a war on the other (WM9).
    /// </summary>
    public static int Starter(double strengthA, double strengthB, bool truce, bool losingA, bool losingB, WarFigures f, bool deterredA = false, bool deterredB = false) =>
        strengthA >= strengthB
            ? Hope(strengthA, strengthB, truce, losingA, f, deterredA) ? 1 : 0
            : Hope(strengthB, strengthA, truce, losingB, f, deterredB) ? 2 : 0;

    /// <summary>What a war begun from a pair's tension is over, as the war list keeps it: the largest part's name.</summary>
    public static string CauseWord(TensionCause cause) => cause switch
    {
        TensionCause.Losses => "losses",
        TensionCause.Hunger => "hunger",
        TensionCause.Faith => "faith",
        TensionCause.Goodwill => "goodwill",
        TensionCause.Pact => "pact",
        TensionCause.Arms => "arms",
        _ => "border",
    };

    /// <summary>
    /// The share of a faction's strength one of its wars has (WA4): the towns of its that face that war's enemy, out of the towns facing every
    /// enemy of all its wars together, a town facing two wars counted in each. All of it where it faces no enemy at all.
    /// </summary>
    public static double Share(int facingThisWar, int facingAllWars) =>
        facingAllWars <= 0 ? 1.0 : Math.Clamp(Math.Max(0, facingThisWar) / (double)facingAllWars, 0.0, 1.0);

    /// <summary>Whether a town that held is pressed (WA4): attacked by at least its defence, though short of what takes it.</summary>
    public static bool Pressed(double attack, double defence) => attack > 0 && attack >= defence;

    /// <summary>A town's quadrums in a row pressed or cut off, after one more quadrum: one more while it is, none once it is not.</summary>
    public static int SiegeRunAfter(int run, bool pressedOrCut) => pressedOrCut ? Math.Max(0, run) + 1 : 0;

    /// <summary>Whether a town is besieged (WA4): it has held, pressed or cut off, for <see cref="WarFigures.siegeQuadrums"/> in a row.</summary>
    public static bool Besieged(int run, WarFigures f) => run >= f.siegeQuadrums;

    /// <summary>What a town's own strength counts for at a front: less while it is besieged.</summary>
    public static double SiegeStrength(bool besieged, WarFigures f) => besieged ? f.siegeStrength : 1.0;

    // ---- Ending (WA6, Framework 0.671.0) ----

    /// <summary>
    /// Whether the cause of the side that began a war is answered (WA6; the agent's reading of the design, for the owner): over old losses, the foe
    /// holds none of its towns and it has back every town it lost to the foe that still stands (or, where none is named any more, it holds a share of
    /// the foe's facing towns, as any other cause); over the border, hunger, faith or ill will, it holds <see cref="WarFigures.causeShare"/> of the
    /// foe's towns that face its own. A war begun for no cause of ours (carried across, a truce kept) has none to answer.
    /// </summary>
    /// <param name="heldShare">The share of the foe's towns facing its own that it holds now.</param>
    /// <param name="lostNamed">Towns it lost to the foe that still stand.</param>
    /// <param name="lostBack">Of those, how many it holds again.</param>
    /// <param name="ownHeldByFoe">Its own towns the foe holds now.</param>
    public static bool CauseAnswered(TensionCause? cause, double heldShare, int lostNamed, int lostBack, int ownHeldByFoe, WarFigures f)
    {
        bool share = heldShare > 0.0 && heldShare >= f.causeShare;
        return cause switch
        {
            null => false,
            TensionCause.Losses => ownHeldByFoe <= 0 && (lostNamed > 0 ? lostBack >= lostNamed : share),
            _ => share,
        };
    }

    /// <summary>
    /// How a war between two factions stands (WA6), the first side <c>a</c> of the war: a side that holds no town is beaten, and so is one whose towns
    /// the other nearly all holds (the World War's victory share); then a side past its line asks for peace (the one that has lost more, when both
    /// would) and the other keeps what it holds; then both worn out with still fronts make a ceasefire; then the side that began it, its cause
    /// answered, offers peace on its terms. Asking comes before offering: a worn-out starter gives back what it took, whatever it went to war for.
    /// </summary>
    public static (WorldWarEnd End, PeaceWay Way) Ending(WarSide first, WarSide second, int stillQuadrums, WorldWarFigures w)
    {
        bool firstGone = first.Holds <= 0, secondGone = second.Holds <= 0;
        if (firstGone && secondGone) return (WorldWarEnd.Ceasefire, PeaceWay.Ceasefire);
        if (firstGone != secondGone) return (firstGone ? WorldWarEnd.SecondWins : WorldWarEnd.FirstWins, PeaceWay.Beaten);
        WorldWarEnd end = WorldWarRule.End(first.Weariness, second.Weariness, stillQuadrums, w);
        switch (end)
        {
            case WorldWarEnd.FirstWins:
                return (end, first.Weariness.Taken >= w.victoryShare ? PeaceWay.Beaten : PeaceWay.Asked);
            case WorldWarEnd.SecondWins:
                return (end, second.Weariness.Taken >= w.victoryShare ? PeaceWay.Beaten : PeaceWay.Asked);
            case WorldWarEnd.Ceasefire:
                return (end, PeaceWay.Ceasefire);
        }
        if (first.CauseAnswered != second.CauseAnswered) return (first.CauseAnswered ? WorldWarEnd.FirstWins : WorldWarEnd.SecondWins, PeaceWay.Offered);
        return (WorldWarEnd.None, PeaceWay.None);
    }

    /// <summary>The word a peace's case is noted by: "asked", "offered", "beaten" or "ceasefire".</summary>
    public static string PeaceWord(PeaceWay way) => way switch
    {
        PeaceWay.Asked => "asked",
        PeaceWay.Offered => "offered",
        PeaceWay.Beaten => "beaten",
        PeaceWay.Ceasefire => "ceasefire",
        _ => "none",
    };

    // ---- The colony's own wars (WA7 to WA9, Framework 0.676.0) ----

    /// <summary>Whether a wrong so many ticks old still gives the colony a cause for war (WA7): within <see cref="WarFigures.causeDays"/>.</summary>
    public static bool CauseHolds(int ageTicks, int ticksPerDay, WarFigures f) => ageTicks >= 0 && ageTicks <= (long)f.causeDays * ticksPerDay;

    /// <summary>What a deed moves the war score by (WA8): the colony's side's gains up, its losses down. Never by the days (card 5).</summary>
    public static int Points(ScoreDeed deed, WarFigures f) => deed switch
    {
        ScoreDeed.TownBySide => f.scoreTownBySide,
        ScoreDeed.TownByColony => f.scoreTownByColony,
        ScoreDeed.Repelled => f.scoreRepelled,
        ScoreDeed.HeldLost => f.scoreHeldLost,
        _ => f.scoreClientLost,
    };

    /// <summary>The terms a peace would have at this score (WA9): won at the peace score or more, lost at minus it or less, close between.</summary>
    public static ColonyTerms Terms(int score, WarFigures f) => score >= f.peaceScore ? ColonyTerms.Won : score <= -f.peaceScore ? ColonyTerms.Lost : ColonyTerms.Close;

    /// <summary>Whether the foe offers the colony peace by itself (WA9, card 4): the colony is ahead by the peace score, so it gives in.</summary>
    public static bool FoeOffers(int score, WarFigures f) => score >= f.peaceScore;

    /// <summary>
    /// Whether the foe accepts the peace the colony asks for (WA9, card 4: "from facts, at the desk", never a roll): it is worn past its line to ask for
    /// peace itself (WA6), or the score is far enough either way, so it gives in or takes a peace on its own terms. Otherwise it fights on.
    /// </summary>
    public static bool FoeAccepts(int score, bool foeWorn, WarFigures f) => foeWorn || Math.Abs(score) >= f.peaceScore;

    // ---- Client states in the colony's wars (WA11) ----

    /// <summary>
    /// How a client answers the colony's war (WA11), from facts alone: a client defending its own towns, or with every town held by another, stands with the
    /// colony; otherwise it joins with its loyalty above the line and a town within a front's reach of the foe's, and says which is short.
    /// </summary>
    public static ClientWarAnswer ClientJoins(float loyalty, bool facesFoe, bool allTownsHeld, bool defending, WarFigures f)
    {
        if (defending) return ClientWarAnswer.Defending;
        if (allTownsHeld) return ClientWarAnswer.Occupied;
        if (loyalty <= f.clientJoinLoyalty) return ClientWarAnswer.Loyalty;
        return facesFoe ? ClientWarAnswer.Joins : ClientWarAnswer.NoReach;
    }

    /// <summary>Whether an answer puts the client on the colony's side of the war.</summary>
    public static bool OnColonySide(ClientWarAnswer answer) => answer is ClientWarAnswer.Joins or ClientWarAnswer.Occupied or ClientWarAnswer.Defending;

    /// <summary>What one quadrum of fighting costs a client towards its burden, in silver (WA11, card S9): a share of its year's output.</summary>
    public static double ClientWarCost(double outputYear, WarFigures f) => Math.Max(0.0, outputYear) * Math.Clamp(f.clientWarShare, 0f, 1f);

    /// <summary>Won: the reparations, in whole silver, from what the foe really has (its towns' savings and its nearest shops' silver), by the share.</summary>
    public static int Reparations(double foeHas, WarFigures f) => (int)Math.Floor(Math.Max(0.0, foeHas) * Math.Clamp(f.reparationShare, 0f, 1f));

    /// <summary>Lost: the silver the colony is asked for, by how far below nothing the score is; none at a score of nothing or above.</summary>
    public static int ColonyPays(int score, WarFigures f) => score >= 0 ? 0 : -score * Math.Max(0, f.lostSilverPerPoint);

    /// <summary>The word a peace's terms are noted by: "won", "close" or "lost".</summary>
    public static string TermsWord(ColonyTerms terms) => terms switch
    {
        ColonyTerms.Won => "won",
        ColonyTerms.Lost => "lost",
        _ => "close",
    };

    /// <summary>The cause a war list's word names, or null for a war not begun from tension (one carried across, or a truce kept).</summary>
    public static TensionCause? CauseOf(string word) => word switch
    {
        "border" => TensionCause.Border,
        "losses" => TensionCause.Losses,
        "hunger" => TensionCause.Hunger,
        "faith" => TensionCause.Faith,
        "goodwill" => TensionCause.Goodwill,
        "pact" => TensionCause.Pact,
        "arms" => TensionCause.Arms,
        _ => null,
    };
}
