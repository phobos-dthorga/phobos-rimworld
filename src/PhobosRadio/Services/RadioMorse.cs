using System;
using System.Collections.Generic;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Morse as a way to call another faction (Radio 0.137.0; docs/development/radio-hf-planet.md, the owner's card of 2 Dec 2026, "Both"): where
/// no voice reaches, an end with a key and a caller with a callsign get a whole call through, about 14 dB further than speech. Straight, through
/// no relay. Slower than speech (the rules' <see cref="RadioRulesDef.morseCallTicks"/>). Every settlement's operators read Morse (an agent
/// default, as for digital). Cost: two reads of an end and one of a colonist, when a call is looked for.
/// </summary>
public static class RadioMorse
{
    static ModeDef? mode;

    /// <summary>The Morse mode, or null when its Def is missing.</summary>
    public static ModeDef? Mode => mode ??= DefDatabase<ModeDef>.GetNamedSilentFail("PhobosRadio_CW");

    public static bool IsMorse(ModeDef? linkMode) => linkMode != null && linkMode == Mode;

    static readonly List<Func<RadioEndpoint, bool?>> endSources = new();

    /// <summary>A tie-in answers for ends of its own (a vehicle's HF set, whose key is its fitting's): whether it has a key, or null for an end
    /// that is not its own.</summary>
    public static void RegisterEnds(Func<RadioEndpoint, bool?> source)
    {
        if (!endSources.Contains(source)) endSources.Add(source);
    }

    /// <summary>Whether this end has a Morse key.</summary>
    public static bool Can(RadioEndpoint end)
    {
        for (int i = 0; i < endSources.Count; i++)
            if (endSources[i](end) is { } answer) return answer;
        return end.Thing != null && RadioUpgrades.HasMorseKey(end.Thing);
    }

    /// <summary>Whether this colonist can work a call by Morse: practised enough on the air to have a callsign (the rules' hours).</summary>
    public static bool Practised(Pawn? pawn) => pawn != null && RadioOperators.Hours(pawn) >= RadioRulesDef.Current.operatorCallsignHours;
}
