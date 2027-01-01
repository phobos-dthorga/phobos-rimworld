using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// A batch that somebody begins and somebody empties (Framework 0.1069.0; docs/development/machines-and-chemistry/chemistry-fine-chemicals.md, FC63 to FC65): what the chemist's skill is
/// worth, and what standing costs it. No dice: who begins it settles it, and the player is told before. Every figure is authored. Game-free.
/// </summary>
public static class HandBatchRule
{
    /// <summary>The least skill that may begin one, the skill from which a batch gives all it can, and the share it gives at the least.</summary>
    public const int LeastSkill = 6, MasterSkill = 10;
    public const double LeastShare = 0.7;
    /// <summary>The hours a batch may stand at no cost each time it stops, the least share of it left however long it stands, and the hours it takes to come down to that.</summary>
    public const double Grace = 6, LeastKept = 0.5, SpoilsOver = 24;

    /// <summary>The share of a whole batch that somebody of this skill gets.</summary>
    public static double Share(int skill) => LeastShare + (1 - LeastShare) * Math.Clamp((skill - LeastSkill) / (double)(MasterSkill - LeastSkill), 0, 1);

    /// <summary>How long a batch has now stood, and the share of it left, after so many hours in which it stood or went on.</summary>
    public static (double stood, double kept) Stand(double stood, double kept, double hours, bool stands)
    {
        if (!stands) return (0, kept);
        double now = stood + hours, spoiling = Math.Min(hours, Math.Max(0, now - Grace));
        return (now, Math.Max(Math.Min(kept, LeastKept), kept - spoiling * (1 - LeastKept) / SpoilsOver));
    }

    /// <summary>What a batch gives, whole things.</summary>
    public static int Gives(int whole, double share, double kept) => Math.Max(1, (int)Math.Floor(whole * share * kept + 1e-6));

    /// <summary>Whether another batch is wanted: fewer about the colony and on the way than the player would keep. At nought none ever is.</summary>
    public static bool Wanted(int keepAtLeast, int about, int onTheWay) => about + onTheWay < keepAtLeast;
}
