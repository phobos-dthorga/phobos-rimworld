using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// The radio another faction's settlements keep (life on the air RN32, Radio 0.77.0; docs/development/radio-life-on-the-air.md): by the
/// faction's tech level, or for the factions it names, which win over a tech level. A kit with no <see cref="radio"/> says the faction
/// keeps none (tribes and medieval towns). Every reach to a settlement goes through the kit (<see cref="Services.SettlementRadios"/>), so a
/// modder gives a faction of theirs its own set in XML.
/// </summary>
public class SettlementRadioKitDef : Def
{
    /// <summary>The least advanced tech level this kit fits, when it names no factions.</summary>
    public TechLevel minTechLevel = TechLevel.Undefined;
    /// <summary>The most advanced tech level this kit fits, when it names no factions.</summary>
    public TechLevel maxTechLevel = TechLevel.Archotech;
    /// <summary>The factions this kit is for, whatever their tech level; empty for a kit chosen by tech level.</summary>
    public List<FactionDef> factions = new();
    /// <summary>The set the settlement keeps on its tile, never on a map: a ThingDef with the radio's comp. None: no radio at all.</summary>
    public ThingDef? radio;
    /// <summary>The set a faction's main station keeps (Radio 0.137.0; docs/development/radio-hf-planet.md, the owner's card of 2 Dec 2026): its
    /// oldest standing town's. None: the same set as its other towns.</summary>
    public ThingDef? mainRadio;
    /// <summary>
    /// Whether each town of this kit has radios of its own mix (Radio 0.199.0; <see cref="PhobosTownRadioPartDef"/>), the kit giving how strong they are. Not said: yes for a kit chosen by
    /// tech level, no for one that names its factions, whose towns all keep its set as it is.
    /// </summary>
    public bool? mixed;
    public bool Mixes => mixed ?? factions.Count == 0;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (radio != null && radio.GetCompProperties<CompProperties_Radio>() == null) yield return $"radio {radio.defName} has no radio comp";
        if (mainRadio != null && mainRadio.GetCompProperties<CompProperties_Radio>() == null) yield return $"mainRadio {mainRadio.defName} has no radio comp";
        if (mainRadio != null && radio == null) yield return "mainRadio needs a radio for the other towns";
        if (factions.Count == 0 && minTechLevel > maxTechLevel) yield return "minTechLevel is above maxTechLevel";
    }
}
