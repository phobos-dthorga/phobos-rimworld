using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>A crew that has run short of materials sends for more by itself (Framework 0.896.0; docs/development/world-lines.md, WL20), where something in the caravan can go: the vehicles part says how.</summary>
public static class CrewFetch
{
    /// <summary>
    /// Sends one of a caravan's vehicles home: for all the work left, and for the next piece of it, in what the caravan lacks. Answers what goes on now, in words, whether one went or why none can;
    /// null for a caravan with nothing that could go at all.
    /// </summary>
    public static Func<Caravan, IReadOnlyList<ThingDefCountClass>, IReadOnlyList<ThingDefCountClass>, string?>? Send { get; set; }

    /// <summary>Whether a caravan has anything of the kind that could go, so that it is asked about at all.</summary>
    public static Func<Caravan, bool>? Has { get; set; }

    internal static bool HasAny(Caravan caravan) => Has?.Invoke(caravan) ?? false;
}
