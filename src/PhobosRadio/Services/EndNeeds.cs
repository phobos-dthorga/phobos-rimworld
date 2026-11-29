using System;
using System.Collections.Generic;

namespace Phobos.Radio.Services;

/// <summary>
/// What a tie-in adds to the signal one end needs to receive on a link between tiles, in dB (Radio 0.90.0; docs/development/
/// radio-vehicle-hf.md: a moving vehicle's own engine noise at its HF set). Each source answers 0 for an end that is not its own. Read
/// where <see cref="RadioDigital.NeedShiftDb"/> is, once an end a link weighed; with no source registered it costs an empty loop.
/// </summary>
public static class EndNeeds
{
    static readonly List<Func<RadioEndpoint, ModeDef, double>> sources = new();

    public static void Register(Func<RadioEndpoint, ModeDef, double> source)
    {
        if (!sources.Contains(source)) sources.Add(source);
    }

    /// <summary>What this end needs more to receive in this mode, from every source, in dB.</summary>
    public static double Of(RadioEndpoint end, ModeDef mode)
    {
        double total = 0;
        for (int i = 0; i < sources.Count; i++) total += sources[i](end, mode);
        return total;
    }
}
