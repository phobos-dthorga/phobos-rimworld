using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>One rock's weight for the ELF line (VL15): how well a line over it rings the bell, 0 to 1 [A: an authored stand-in].</summary>
public class ElfRockWeight
{
    public ThingDef? rock;
    public float weight = 0.5f;
}

/// <summary>
/// The ELF line's figures (Radio 0.508.0; docs/development/submarine-signals.md, VL14 to VL16), each labelled where it is set. On <see cref="RadioRulesDef"/>, so a
/// player's own rules Def may change them.
/// </summary>
public class ElfFigures
{
    /// <summary>Its frequency, Hz [S: the American line sent on 76 Hz]. At 4 S/m the sea loses about 0.30 dB a metre there (VL5's rule).</summary>
    public float frequencyHz = 76f;
    /// <summary>How deep a line over the best rock rings the bell, metres [O, by card: "About 300 m"].</summary>
    public float fullDepthMetres = 300f;
    /// <summary>
    /// What each rock counts for [A: crystalline rock conducts worse than porous, wet sedimentary rock, so it makes the bigger antenna (I); granite in full, marble
    /// and slate in part, sandstone and limestone least].
    /// </summary>
    public List<ElfRockWeight> rocks = new();
    /// <summary>A rock no line names, from another mod [A: the middle].</summary>
    public float otherRockWeight = 0.5f;
    /// <summary>The fewest tiles of standing line it needs, both ends counted [A: the record's "two tiles or more"; a tile is 30 km, the real lines 23 to 45 km].</summary>
    public int leastTiles = 2;
    /// <summary>The most tiles of line it follows out from its hut [A: a bound on the walk; a line longer than the planet's real ones adds nothing].</summary>
    public int mostTiles = 12;
    /// <summary>A code group's game minutes on the line [S: reportedly 15 minutes for three letters; A for using it].</summary>
    public int codeGroupMinutes = 15;
    /// <summary>Letters an hour for a slow letter (arithmetic, from the reported 15 minutes for three).</summary>
    public float lettersPerHour = 12f;
    /// <summary>The most letters a slow letter holds [A].</summary>
    public int mostLetters = 24;
    /// <summary>The most items waiting on the line [A: a book of a few code groups and a letter or two].</summary>
    public int mostWaiting = 6;
}

/// <summary>
/// An ELF transmitter (Radio 0.508.0; docs/development/submarine-signals.md, VL14): a hut at a home whose aerial is the colony's power line running out from that home,
/// earthed at its far end. Its power comes two ways, the player's choice [O, by card]: the home's grid (a power comp), or fuel it burns while it sends (a refuel comp).
/// </summary>
public class CompProperties_ElfTransmitter : CompProperties
{
    /// <summary>For a hut that burns fuel: how much it burns a game day while it sends [A].</summary>
    public float fuelPerDay;

    public CompProperties_ElfTransmitter() => compClass = typeof(CompElfTransmitter);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        bool powered = parentDef.GetCompProperties<CompProperties_Power>() != null;
        bool fuelled = parentDef.GetCompProperties<CompProperties_Refuelable>() != null;
        if (powered == fuelled) yield return $"{parentDef.defName}: an ELF transmitter takes either a power comp or a refuel comp, one of them";
        if (fuelled && fuelPerDay <= 0f) yield return $"{parentDef.defName}: an ELF transmitter that burns fuel needs a fuelPerDay above 0";
        if (parentDef.tickerType == TickerType.Never) yield return $"{parentDef.defName}: an ELF transmitter needs a rare ticker";
    }
}

/// <summary>
/// One code group of the ELF line's short book (Radio 0.508.0; VL16): what the crew of a boat that hears it reads. The label is what the hut's menu shows; the
/// description what the boat's crew take it to mean. Data, so another mod may add to the book.
/// </summary>
public class PhobosElfCodeDef : Def
{
    /// <summary>Whether it calls for action now ("come up now"): told as a letter rather than a message.</summary>
    public bool urgent;
    /// <summary>The order in the menu, the lowest first.</summary>
    public int order;
}
