using System.Collections.Generic;
using Phobos.Framework.WorldLines;
using Phobos.Framework.WorldMap;
using Verse;

namespace Phobos.Industry.Pits;

/// <summary>Something built beside a finished pit (D'thorga Industry 0.13.0; docs/development/world/open-cut.md, HM379 to HM383), in stages as the pit itself is. Every figure is authored unless it says otherwise.</summary>
public abstract class PitWork
{
    [MustTranslate] public string label = "";
    [MustTranslate] public string description = "";
    public List<SiteStage> stages = new();
    public ResearchProjectDef? research;
    /// <summary>The part of a tile's pollution it puts out in a quadrum of full work, as a hall's or a place's is counted.</summary>
    public float smoke;

    /// <summary>What it is called in a pit's saved keys and in the names of its texts. <b>In saves: never change one.</b></summary>
    public abstract string Key { get; }

    public virtual IEnumerable<string> Errors()
    {
        if (label.NullOrEmpty()) yield return "a work beside a pit needs a label";
        foreach (string error in SiteStage.Errors(stages)) yield return error;
    }
}

/// <summary>A works that dries and presses what is dug, in fields where it will press. Its own fuel is in <see cref="rawPerKilogram"/>.</summary>
public class PitPress : PitWork
{
    public ThingDef makes = null!;
    /// <summary>Kilograms of what is dug for one kilogram of what is made.</summary>
    public float rawPerKilogram = 2.6f;
    /// <summary>The most it takes in a day, and what can lie there of what it made, in kilograms.</summary>
    public float rawPerDay = 3000f;
    public float holds = 20000f;

    public override string Key => "Press";

    public override IEnumerable<string> Errors()
    {
        foreach (string error in base.Errors()) yield return error;
        if (makes == null || makes.BaseMass <= 0f) yield return "a pit's press needs something to make, with a mass";
        if (rawPerKilogram <= 0f || rawPerDay <= 0f || holds <= 0f) yield return "a pit's press needs rawPerKilogram, rawPerDay and holds above 0";
    }
}

/// <summary>A power station that burns what is dug, for the pit's other works and the power lines.</summary>
public class PitPower : PitWork
{
    public float watts = 24000f;
    /// <summary>Kilograms burnt for a kilowatt over a day.</summary>
    public float rawPerKilowattDay = 22f;

    public override string Key => "Power";

    public override IEnumerable<string> Errors()
    {
        foreach (string error in base.Errors()) yield return error;
        if (watts <= 0f || rawPerKilowattDay < 0f) yield return "a pit's power station needs watts above 0, and rawPerKilowattDay not below 0";
    }
}

/// <summary>
/// A gas works that turns what the press makes into town gas, or into char and a little gas (0.17.0; HM382, HM383). <b>Gas is only made where a pipe can carry it</b>: <see cref="gasLine"/> is given by a patch
/// of the mod that brings the gas and its line; without one it makes char alone.
/// </summary>
public class PitGas : PitWork
{
    /// <summary>The most of the press's goods it takes in a day, in kilograms.</summary>
    public float perDay = 800f;
    /// <summary>Run for gas: gas from a kilogram.</summary>
    public float gasEach = 0.45f;
    /// <summary>Run for char: the char, what comes of a kilogram, and the gas that comes with it.</summary>
    public ThingDef makes = null!;
    public float charEach = 0.5f;
    public float charGasEach = 0.1f;
    /// <summary>What can lie there of the char, and what its gas holder holds, in kilograms.</summary>
    public float holds = 20000f;
    public float gasHolds = 120f;
    /// <summary>What it wants to run, for its air and its pumps.</summary>
    public float watts = 4000f;
    /// <summary>The pipe across the world map that its gas goes away by, with a kilogram as its unit.</summary>
    public PhobosWorldLineDef? gasLine;

    public override string Key => "Gas";

    public override IEnumerable<string> Errors()
    {
        foreach (string error in base.Errors()) yield return error;
        if (makes == null || makes.BaseMass <= 0f) yield return "a pit's gas works needs a char to make, with a mass";
        if (perDay <= 0f || gasEach <= 0f || charEach <= 0f || charGasEach < 0f || holds <= 0f || gasHolds <= 0f || watts < 0f)
            yield return "a pit's gas works needs perDay, gasEach, charEach, holds and gasHolds above 0, and charGasEach and watts not below 0";
        if (charEach + charGasEach > 1f || gasEach > 1f) yield return "a pit's gas works must not make more than it is fed";
        if (gasLine != null && !typeof(WorldPipeWorker).IsAssignableFrom(gasLine.workerClass)) yield return gasLine.defName + " is no pipe: its workerClass must be a WorldPipeWorker";
    }
}

/// <summary>
/// A bucket-wheel dredger on the pit's floor (0.18.0; HM376 to HM378): with its power and its crew it digs many times what they could, in deeper coal than anybody reaches by hand. Without power they dig by hand.
/// </summary>
public class PitDredger : PitWork
{
    public float watts = 20000f;
    /// <summary>How many people it takes, and how many times as fast each digs with it.</summary>
    public float crew = 6f;
    public float times = 10f;
    /// <summary>How many times what the field began with lies open to it (the owner's card, 31 Dec 2026).</summary>
    public float deeper = 3f;
    /// <summary>The kilograms its teeth last, and what putting on new ones takes, as a stage of building.</summary>
    public float teethLast = 600000f;
    public List<SiteStage> refit = new();

    public override string Key => "Dredger";

    public override IEnumerable<string> Errors()
    {
        foreach (string error in base.Errors()) yield return error;
        if (watts < 0f || crew <= 0f || times < 1f || deeper < 1f || teethLast <= 0f) yield return "a pit's dredger needs crew and teethLast above 0, times and deeper of at least 1, and watts not below 0";
        if (refit.Count != 1) yield return "a pit's dredger needs a refit of one stage, for its new teeth";
        foreach (string error in SiteStage.Errors(refit)) yield return error;
    }
}

/// <summary>How a work beside one pit stands: whether it was begun, its stages, and whether the player has switched it off.</summary>
sealed class PitSite
{
    public readonly PitWork Work; // not saved: it is the Def's, and names its own keys
    public readonly SiteBuild Build;
    public bool begun, off;

    public PitSite(PitWork work) => (Work, Build) = (work, new SiteBuild(work.stages, "PhobosPit" + work.Key));

    public bool Stands => begun && Build.Finished;
    public bool Open => begun && !Build.Finished;

    /// <summary>Every key here is in saves: never rename one.</summary>
    public void ExposeData()
    {
        Scribe_Values.Look(ref begun, "PhobosPit_" + Work.Key + "Begun");
        Build.ExposeData();
        Scribe_Values.Look(ref off, "PhobosPit_" + Work.Key + "Off");
    }
}
