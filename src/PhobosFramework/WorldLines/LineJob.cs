using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>What a caravan does along a line.</summary>
public enum LineWorkKind
{
    Lay,
    Mend,
    Tend,
    TakeDown,
}

/// <summary>One stretch of anything laid across the world map, from a tile to the next.</summary>
public interface IWorldStretch
{
    PlanetTile A { get; }
    PlanetTile B { get; }
}

/// <summary>A caravan working along a line by itself, from stretch to stretch. Saved, by whoever keeps the line (Framework 0.455.0; one for every kind of line since 0.849.0).</summary>
public sealed class LineJob : IExposable
{
    public Caravan? caravan;
    public LineWorkKind kind;
    /// <summary>The stretch it works at, and how many hours it has put into it, in hours by hand.</summary>
    public PlanetTile a = PlanetTile.Invalid;
    public PlanetTile b = PlanetTile.Invalid;
    public float done;
    /// <summary>Where it has been sent, to work from.</summary>
    public PlanetTile stand = PlanetTile.Invalid;
    public int startedTick;
    public int finished;
    /// <summary>Told to do it by hand, and leave the machines and their fuel alone (Framework 0.849.0).</summary>
    public bool byHand;

    /// <summary>Told not to send a vehicle home for more when it runs short (Framework 0.896.0).</summary>
    public bool staysTogether;

    /// <summary>What holds it up now, said once when it changes; not saved.</summary>
    public string? heldUp;
    /// <summary>Why it does not get to the next stretch; not saved.</summary>
    public string? stuck;
    /// <summary>For how many steps in a row it has stood still on its way; not saved.</summary>
    public int stuckSteps;
    /// <summary>What the machines with it do now, in words, worked out at each step; not saved.</summary>
    public string? machines;
    /// <summary>Who fetches more for it, or why nobody does; and how many steps ago that was asked. Not saved.</summary>
    public string? fetching;
    public int fetchSteps;

    public void ExposeData()
    {
        Scribe_References.Look(ref caravan, "PhobosLineCaravan");
        Scribe_Values.Look(ref kind, "PhobosLineKind");
        Scribe_Values.Look(ref a, "PhobosLineA", PlanetTile.Invalid);
        Scribe_Values.Look(ref b, "PhobosLineB", PlanetTile.Invalid);
        Scribe_Values.Look(ref done, "PhobosLineDone");
        Scribe_Values.Look(ref stand, "PhobosLineStand", PlanetTile.Invalid);
        Scribe_Values.Look(ref startedTick, "PhobosLineStarted");
        Scribe_Values.Look(ref finished, "PhobosLineFinished");
        Scribe_Values.Look(ref byHand, "PhobosLineByHand");
        Scribe_Values.Look(ref staysTogether, "PhobosLineStaysTogether");
    }
}
