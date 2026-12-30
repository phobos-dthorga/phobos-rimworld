using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using Verse;

namespace Phobos.Industry.Pits;

/// <summary>Something built beside a finished pit (D'thorga Industry 0.13.0; docs/development/world/open-cut.md, HM379 to HM381), in stages as the pit itself is. Every figure is authored unless it says otherwise.</summary>
public abstract class PitWork
{
    [MustTranslate] public string label = "";
    [MustTranslate] public string description = "";
    public List<SiteStage> stages = new();
    public ResearchProjectDef? research;
    /// <summary>The part of a tile's pollution it puts out in a quadrum of full work, as a hall's or a place's is counted.</summary>
    public float smoke;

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

    public override IEnumerable<string> Errors()
    {
        foreach (string error in base.Errors()) yield return error;
        if (makes == null || makes.BaseMass <= 0f) yield return "a pit's press needs something to make, with a mass";
        if (rawPerKilogram <= 0f || rawPerDay <= 0f || holds <= 0f) yield return "a pit's press needs rawPerKilogram, rawPerDay and holds above 0";
    }
}

/// <summary>A power station that burns what is dug, for the power lines.</summary>
public class PitPower : PitWork
{
    public float watts = 24000f;
    /// <summary>Kilograms burnt for a kilowatt over a day.</summary>
    public float rawPerKilowattDay = 22f;

    public override IEnumerable<string> Errors()
    {
        foreach (string error in base.Errors()) yield return error;
        if (watts <= 0f || rawPerKilowattDay < 0f) yield return "a pit's power station needs watts above 0, and rawPerKilowattDay not below 0";
    }
}
