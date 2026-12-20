using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>What happened at home, as a letter to someone at sea weighs it.</summary>
public enum SeaNews
{
    /// <summary>Nothing to tell: "all well".</summary>
    Quiet,
    /// <summary>A raid or a great threat lived through.</summary>
    RaidLivedThrough,
    /// <summary>A child born.</summary>
    Birth,
    /// <summary>A wedding.</summary>
    Wedding,
    /// <summary>Two people fell for each other.</summary>
    NewLovers,
    /// <summary>Someone new joined the colony.</summary>
    NewColonist,
    /// <summary>A bond with an animal, or an animal tamed.</summary>
    Animal,
    /// <summary>A long piece of work done: a building, a craft, a research project.</summary>
    WorkDone,
    /// <summary>Bad news: a death of someone close, or a partner leaving. Held at the station (PE28).</summary>
    Bad,
}

/// <summary>
/// Letters home to someone at sea, game-free (Radio 0.512.0; PE26 to PE29 of docs/development/strategic-submarine-people.md, slice sub-pe-s5). One letter a
/// week for each person, held to sixty words [S for the Royal Navy's familygrams; A for ours]; answers wait for periscope depth; after two weeks without
/// word, home feels the silence, more as it goes on, to a limit [A].
/// </summary>
/// <remarks>For the next game: news as a kind, word counts and days. Nothing here is RimWorld's.</remarks>
public static class SeaLetterRule
{
    /// <summary>The most words in one letter [S: the Royal Navy's familygram].</summary>
    public const int MostWords = 60;
    /// <summary>Days between one person's letters [A, after the familygram's week].</summary>
    public const int DaysBetween = 7;
    /// <summary>Days without word before home feels the silence [A].</summary>
    public const int NoWordAfterDays = 14;
    /// <summary>Days for each further step of the silence, and the steps there are [A].</summary>
    public const int NoWordStepDays = 14;
    public const int NoWordStages = 3;

    /// <summary>Whether a letter is due: the first a week after leaving, then a week after the last.</summary>
    public static bool Due(double daysSinceLast) => daysSinceLast >= DaysBetween - 1e-9;

    /// <summary>The words in a text, as the familygram counted them: runs of letters and figures between spaces.</summary>
    public static int Words(string text)
    {
        int count = 0;
        bool inWord = false;
        foreach (char c in text)
        {
            bool part = !char.IsWhiteSpace(c);
            if (part && !inWord) count++;
            inWord = part;
        }
        return count;
    }

    /// <summary>
    /// The sentences that go into one letter, in the order given (most telling first), as many as fit in <see cref="MostWords"/> after the opening;
    /// the rest wait for next week. Never empty while there is a sentence that fits on its own.
    /// </summary>
    public static List<string> Fit(string opening, IEnumerable<string> sentences)
    {
        var chosen = new List<string>();
        int used = Words(opening);
        foreach (string sentence in sentences)
        {
            int words = Words(sentence);
            if (used + words > MostWords) continue;
            chosen.Add(sentence);
            used += words;
        }
        return chosen;
    }

    /// <summary>Which order news is told in: births and weddings first, then the colony's news; "all well" only when nothing else is told.</summary>
    public static int Weight(SeaNews news) => news switch
    {
        SeaNews.Birth => 7,
        SeaNews.Wedding => 6,
        SeaNews.NewLovers => 5,
        SeaNews.RaidLivedThrough => 4,
        SeaNews.NewColonist => 3,
        SeaNews.Animal => 2,
        SeaNews.WorkDone => 1,
        _ => 0,
    };

    /// <summary>Whether this news is held at the station until she is home (PE28): bad news only.</summary>
    public static bool Held(SeaNews news) => news == SeaNews.Bad;

    /// <summary>The silence's stage for home after this many days without word: -1 for none yet, then 0 up to <see cref="NoWordStages"/> - 1.</summary>
    public static int NoWordStage(double daysWithoutWord)
    {
        if (daysWithoutWord < NoWordAfterDays) return -1;
        return Math.Min(NoWordStages - 1, (int)((daysWithoutWord - NoWordAfterDays) / NoWordStepDays));
    }
}
