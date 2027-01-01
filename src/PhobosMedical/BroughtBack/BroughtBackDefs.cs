using System.Collections.Generic;
using Phobos.Framework.Defs;
using RimWorld;
using Verse;

namespace Phobos.Medical.BroughtBack;

/// <summary>The starting values for bringing the dead back (SV167 to SV183). One Def; the first loaded wins. Every figure is authored.</summary>
public class PhobosReturnRulesDef : PhobosRulesDef
{
    /// <summary>The Medicine a doctor needs to take a stack out with care.</summary>
    public int carefulMedicine = 8;
    /// <summary>How long it takes: an hour in game. No dice: a good doctor does it, a poor one is not allowed.</summary>
    public int carefulTicks = 2500;
    /// <summary>How long a body waits for a doctor that good before the stack is taken the quick way.</summary>
    public float doctorWaitHours = 6f;
    /// <summary>How many people are operated on at once to be brought back.</summary>
    public int atOnce = 2;
    /// <summary>A body carried to the cold goes where it is at or under this, in degrees C: the game's own freezing point for rot.</summary>
    public float coldCelsius;
    /// <summary>How long what was kept of somebody is held when nobody brings them back: a year in game.</summary>
    public int keepTicks = 3600000;
    /// <summary>How long a letter waits for others who died or woke in the same hours, so a battle is one letter.</summary>
    public int gatherTicks = 2500;
    /// <summary>After the player stops a gestator that was working on somebody, how long the doctors leave it before they ask for one again: six hours in game.</summary>
    public int afterStoppedTicks = 15000;
    /// <summary>What a gestator is taken to need for a body before the body is in it, in units of its fuel: Altered Carbon's own base figure.</summary>
    public float mendCostGuess = 25f;
    /// <summary>The youngest a new body is grown to.</summary>
    public int grownAgeLeast = 18;
    /// <summary>Beliefs whose holders stay dead while beliefs are respected.</summary>
    public List<PreceptDef> neverBack = new();
    /// <summary>Beliefs whose holders are never given a body of the other sex.</summary>
    public List<PreceptDef> sameSexOnly = new();
    /// <summary>Beliefs whose holders are never given a body of another kind of people by its genes, a newly grown one among them.</summary>
    public List<PreceptDef> sameXenotypeOnly = new();
    /// <summary>Beliefs whose holders are never given a body of another race.</summary>
    public List<PreceptDef> sameRaceOnly = new();

    public static PhobosReturnRulesDef Current => Current<PhobosReturnRulesDef>();
}

[DefOf]
public static class BroughtBackDefOf
{
    public static JobDef PhobosMedical_TakeStackWithCare = null!;
    public static LetterDef PhobosMedical_AskToBringBack = null!;

    static BroughtBackDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(BroughtBackDefOf));
}
