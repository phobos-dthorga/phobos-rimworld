using System;
using Verse;

namespace Phobos.Framework.Soil;

/// <summary>
/// Soil and seed by post (Framework 0.515.0; docs/development/radio-mail-answers.md, MA21): where whoever keeps fields' soil (D'thorga Farming) and whoever carries letters (D'thorga
/// Radio Framework) meet, so neither needs the other. Each registers what it gives at start-up; with either absent, nothing is offered and nothing changes.
/// <para>Cost: nothing by itself; each question is asked only when a reply is offered or a harvest is reckoned.</para>
/// </summary>
public static class FieldAdvice
{
    /// <summary>How long a soil reading counts as recent enough to send, in days: a game year.</summary>
    public const int ReadingDays = 60;

    /// <summary>Registered by the keeper of fields: how many fields on a map have a soil reading taken within <see cref="ReadingDays"/>.</summary>
    public static Func<Map, int>? ReadingsOn;

    /// <summary>Registered by the mail: the share a harvest on a map is raised by, from a town's advice on field care; nought for none.</summary>
    public static Func<Map, float>? HelpOn;

    /// <summary>Whether anything keeps soil readings: D'thorga Farming, or another mod that registers.</summary>
    public static bool Kept => ReadingsOn != null;

    /// <summary>How many fields on <paramref name="map"/> have a recent reading to send.</summary>
    public static int Readings(Map? map) => map == null || ReadingsOn == null ? 0 : ReadingsOn(map);

    /// <summary>The share a harvest on <paramref name="map"/> is raised by, from advice by post.</summary>
    public static float Help(Map? map) => map == null || HelpOn == null ? 0f : Math.Max(0f, HelpOn(map));
}
