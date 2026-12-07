using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// How other factions find a jammer of ours by direction finding (Radio 0.327.0; docs/development/radio-jammers.md, "Risk and settings" and
/// "Slice 21 as built"). Game-free, with tests. Every figure is authored [A]: a gameplay feel, not a model of real direction-finding nets.
/// <para>Each game hour a sending jammer is heard, its trail grows by its loudness: the square root of its watts against the reference, so four times
/// the watts is found twice as fast, held between the rule's least and most. Each hour it is silent, the trail cools by the cooling figure,
/// never below nothing. At the bearing figure they have a bearing on it (a warning); at the fix figure they know where it is.</para>
/// </summary>
public static class JammerHuntRule
{
    /// <summary>How much an hour's sending adds to the trail.</summary>
    public static double Loudness(double watts, double referenceWatts, double least, double most)
    {
        if (watts <= 0 || referenceWatts <= 0) return 0;
        return Math.Clamp(Math.Sqrt(watts / referenceWatts), least, most);
    }

    /// <summary>The trail after one more hour: grown by the loudness while heard, cooled while silent.</summary>
    public static double Step(double trail, bool heard, double loudness, double coolPerHour) =>
        heard ? trail + loudness : Math.Max(0, trail - coolPerHour);

    /// <summary>What the trail has come to.</summary>
    public static JammerHunt Stage(double trail, double bearingAt, double fixAt) =>
        trail >= fixAt ? JammerHunt.Fixed : trail >= bearingAt ? JammerHunt.Bearing : JammerHunt.Listening;
}

/// <summary>How far another faction has come in finding a jammer.</summary>
public enum JammerHunt
{
    Listening,
    Bearing,
    Fixed,
}
