using System;

namespace Phobos.Radio.Physics;

/// <summary>What one thinks of another, the good and the bad apart: two who are nothing to each other and two who think much of both have the same sum.</summary>
public readonly record struct Regard(int Well, int Ill)
{
    public int Sum => Well - Ill;
}

/// <summary>What a note to a frenemy is. Read by name in the notes' words.</summary>
public enum FrenemyNote
{
    /// <summary>It stings.</summary>
    Barb,
    /// <summary>It is so good that both laugh.</summary>
    Good,
    /// <summary>They say that the other could never do it.</summary>
    Dare,
    /// <summary>Something kind, dressed as something else.</summary>
    Kind,
    /// <summary>They have helped, and now they complain.</summary>
    Grumble,
    /// <summary>They were helped, and will not say thank you.</summary>
    Thanks,
}

/// <summary>What has become of two frenemies.</summary>
public enum FrenemyEnd { GoesOn, Friends, Enemies }

/// <summary>
/// Frenemies, game-free (Radio 0.226.0; docs/development/radio-care-mail.md, CL40): who is one, what their notes are, and what may become of them. Every figure is authored, for the owner's review.
/// </summary>
public static class FrenemyRule
{
    /// <summary>How much good and how much bad one must think of the other, both at once.</summary>
    public const int Much = 10;
    /// <summary>Below this sum it is no tease any more.</summary>
    public const int Worst = -30;
    /// <summary>How many others one is compared with in one look, however many there are.</summary>
    public const int Others = 8;
    /// <summary>How many notes there must have been before anything becomes of it.</summary>
    public const int Enough = 6;
    /// <summary>The sum from which two are friends and no less, and what is left of the bad then.</summary>
    public const int FriendsFrom = 40, LittleIll = 5;

    const double Kinds = 0.2, Dares = 0.15;

    /// <summary>Whether one thinks both much and little of the other.</summary>
    public static bool Mixed(Regard regard) => regard.Well >= Much && regard.Ill >= Much && regard.Sum > Worst;

    /// <summary>Whether these two are frenemies: it takes both, and two of an age.</summary>
    public static bool Fits(Regard one, Regard other, float age, float otherAge) => Mixed(one) && Mixed(other) && age >= PenPalRule.LoveAge == otherAge >= PenPalRule.LoveAge;

    /// <summary>What the next note is. Whoever thinks better of the other is kind sooner, and a quick tongue makes both laugh.</summary>
    /// <param name="before">What the other's last note was, or null.</param>
    /// <param name="social">How well the writer talks, from 0 to 20.</param>
    /// <param name="draw">Two draws from 0 to 1.</param>
    public static FrenemyNote Note(FrenemyNote? before, Regard regard, int social, double draw, double wit)
    {
        if (before == FrenemyNote.Grumble) return FrenemyNote.Thanks;
        double kind = Kinds * 2.0 * regard.Well / Math.Max(1, regard.Well + regard.Ill);
        if (draw < kind) return FrenemyNote.Kind;
        if (draw < kind + Dares) return FrenemyNote.Dare;
        return wit < 0.15 + 0.03 * Math.Clamp(social, 0, 20) ? FrenemyNote.Good : FrenemyNote.Barb;
    }

    /// <summary>What has become of them, after so many notes.</summary>
    public static FrenemyEnd After(int notes, Regard one, Regard other)
    {
        if (notes < Enough) return FrenemyEnd.GoesOn;
        if (one.Sum <= Worst && other.Sum <= Worst) return FrenemyEnd.Enemies;
        return Friendly(one) && Friendly(other) ? FrenemyEnd.Friends : FrenemyEnd.GoesOn;
        static bool Friendly(Regard regard) => regard.Sum >= FriendsFrom || regard.Ill <= LittleIll && regard.Well >= Much;
    }
}
