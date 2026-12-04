using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>How often things happen to towns' radios by themselves (a setting).</summary>
public enum TownChanging
{
    /// <summary>Only what trade and gifts do.</summary>
    Never,
    Seldom,
    Sometimes,
    Often,
}

/// <summary>How a voice the colony knew is after its town came under others' rule.</summary>
public enum TownVoiceFate
{
    /// <summary>Still there, and as open as before.</summary>
    Stays,
    /// <summary>Still there, and watching every word. Where the new owners are the colony's enemies, they whisper at night.</summary>
    Careful,
    /// <summary>Gone, and a stranger answers.</summary>
    Gone,
}

/// <summary>
/// How towns' radios change (Radio 0.208.0; docs/development/living-region.md, LR3, LR4, LR29 and LR30): how many things happen in a day, how long a mast is down, and what a town has saved towards
/// its next radio. Every figure is the agent's, authored [A], for the owner to revise; those that belong to a town or a part are in its Defs. Game-free.
/// </summary>
public static class TownChangeRule
{
    public const double DaysPerYear = 60.0;
    /// <summary>The most that happens to all the world's towns in one day.</summary>
    public const int MostADay = 5;
    /// <summary>A voice that whispers does so for this many days after the town changed hands.</summary>
    public const int WhisperDays = 90;

    /// <summary>How many things happen to one town in a year, on average.</summary>
    public static double PerTownYear(TownChanging often) => often switch
    {
        TownChanging.Seldom => 0.12,
        TownChanging.Sometimes => 0.3,
        TownChanging.Often => 0.75,
        _ => 0.0,
    };

    /// <summary>How many things happen today, over all the towns, by a roll from 0 to 1.</summary>
    public static int Today(int towns, TownChanging often, double roll)
    {
        double expected = Math.Max(0, towns) * PerTownYear(often) / DaysPerYear;
        int sure = (int)expected;
        return Math.Min(MostADay, sure + (roll < expected - sure ? 1 : 0));
    }

    /// <summary>
    /// How many days until a part works again: what a town of its size takes, by how bad it is, a third less to a third more by the roll. <paramref name="most"/> is the limit for a town the colony
    /// works with.
    /// </summary>
    public static int MendDays(double byPeople, double factor, double roll, int most = int.MaxValue) =>
        Math.Clamp((int)Math.Round(byPeople * factor * (2.0 / 3.0 + roll * 2.0 / 3.0)), Math.Min(2, most), most);

    /// <summary>The days still to wait once this much was given towards a mending that costs so much: as many fewer as the share paid, and never less than one.</summary>
    public static int DaysLeft(int left, double given, double cost) => cost <= 0 ? Math.Min(left, 1) : Math.Min(left, Math.Max(1, (int)Math.Ceiling(left * (1.0 - Math.Min(1.0, given / cost)))));

    /// <summary>What a town has put by: what it had on a day, and its own trade since.</summary>
    public static double Saved(double then, int since, int today, int people, double perPersonYear) => Math.Max(0.0, then) + Math.Max(0, today - since) * people * perPersonYear / DaysPerYear;

    /// <summary>How far along savings are, from 0 to 4: just begun, a quarter, half, three quarters, nearly there.</summary>
    public static int Along(double saved, double price) => price <= 0 ? 4 : Math.Clamp((int)Math.Round(saved / price * 4.0), 0, 4);

    /// <summary>How the voice is, by a roll. Under owners who are no friends of the old ones, more often careful or gone.</summary>
    public static TownVoiceFate Voice(bool conquered, double roll) => conquered
        ? roll < 0.35 ? TownVoiceFate.Stays : roll < 0.75 ? TownVoiceFate.Careful : TownVoiceFate.Gone
        : roll < 0.75 ? TownVoiceFate.Stays : roll < 0.85 ? TownVoiceFate.Careful : TownVoiceFate.Gone;

    /// <summary>How likely conquerors are to take the town's best set home, where it has another left to send on.</summary>
    public const double TakesSetChance = 0.3;

    /// <summary>The place of what is bought next: what towns like it most often have, then the cheaper; -1 with nothing to buy.</summary>
    public static int Next(IReadOnlyList<(double Chance, double Price)> lacks)
    {
        int best = -1;
        for (int i = 0; i < lacks.Count; i++)
            if (lacks[i].Chance > 0 && (best < 0 || lacks[i].Chance > lacks[best].Chance || lacks[i].Chance == lacks[best].Chance && lacks[i].Price < lacks[best].Price)) best = i;
        return best;
    }
}
