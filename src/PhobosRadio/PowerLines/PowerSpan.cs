using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldLines;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.PowerLines;

/// <summary>One stretch of a power line. What every line's stretch keeps is <see cref="WorldStretch"/>'s; this adds who taps it, and what flows. Saved.</summary>
public sealed class PowerSpan : WorldStretch
{
    /// <summary>Who takes power from it on the quiet, and how much they want, in watts (Framework 0.457.0, RP10).</summary>
    public Faction? tappedBy;
    public int tapWatts;

    /// <summary>What they get now; written with <see cref="flow"/>, never saved.</summary>
    public FlowUser? tap;

    /// <summary>What it carries now; written by <see cref="WorldComponent_PhobosPowerLines.Settle"/>, never saved.</summary>
    public FlowSpan? flow;

    /// <summary>The wire it is strung with.</summary>
    public PhobosPowerWireDef? Wire => material as PhobosPowerWireDef;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref tappedBy, "PhobosLineTappedBy");
        Scribe_Values.Look(ref tapWatts, "PhobosLineTapWatts");
    }
}

/// <summary>A town that was asked whether a line may pass near it, or that minded when nobody asked. Saved.</summary>
public sealed class PowerLeave : IExposable
{
    public Settlement? town;
    public bool given;
    public bool minded;

    public void ExposeData()
    {
        Scribe_References.Look(ref town, "PhobosLeaveTown");
        Scribe_Values.Look(ref given, "PhobosLeaveGiven");
        Scribe_Values.Look(ref minded, "PhobosLeaveMinded");
    }
}

/// <summary>What a place on the lines sends or gets now, in watts.</summary>
public sealed class PowerPlace
{
    public float Wants;
    public float Gets;
    public float Sends;
    /// <summary>Whether standing wire joins it to a home that sends.</summary>
    public bool Reached;
}

/// <summary>A piece of power line as a list shows it, with what flows along it.</summary>
public sealed class PowerRun : WorldLineRun<PowerSpan>
{
    public PowerRun(WorldLineRun<PowerSpan> run) : base(run.Stretches, run.From, run.To) { }

    public double Ohms => Stretches.Sum(static span => span.Wire?.OhmsPerTile ?? 0);
    public float Into => (float)Stretches.Select(static span => span.flow?.Flow ?? 0).DefaultIfEmpty(0).Max();
    /// <summary>What the wire itself turns to heat.</summary>
    public float Warms => (float)Stretches.Sum(static span => span.flow?.Lost ?? 0);
    /// <summary>What goes in and does not come out: the wire's own, and what somebody takes on the way.</summary>
    public float Lost => Warms + (float)Stretches.Sum(static span => span.tap?.Gets ?? 0);
}

/// <summary>
/// The far places that take power from a line (Framework 0.455.0; docs/development/remote-power.md, RP4). A mod says what its own places want with <see cref="Register"/>; what one gets is
/// <see cref="WorldComponent_PhobosPowerLines.At"/> its tile.
/// </summary>
public static class PowerLinePlaces
{
    static readonly List<System.Func<WorldObject, float>> sources = new();

    /// <summary>From now on this is asked what a place on a line wants, in watts; 0 for one it knows nothing of. Asked when something changes and once a game hour.</summary>
    public static void Register(System.Func<WorldObject, float> wants) => sources.Add(wants);

    public static float WantedAt(PlanetTile tile)
    {
        if (sources.Count == 0) return 0f;
        float wants = 0f;
        foreach (WorldObject place in Find.WorldObjects.ObjectsAt(tile))
        {
            for (int i = sources.Count - 1; i >= 0; i--)
            {
                try
                {
                    wants += UnityEngine.Mathf.Max(0f, sources[i](place));
                }
                catch (System.Exception error)
                {
                    Phobos.Radio.RadioMod.Logger.Warn("A kind of place on power lines failed and takes no power from now on: " + error);
                    sources.RemoveAt(i);
                }
            }
        }
        return wants;
    }

    /// <summary>What stands at a tile, in words: a home, a town, a power place or another that takes power by its name, or where it is.</summary>
    public static string Name(PlanetTile tile) => WorldLineRoutes.PlaceName(tile, place => place is WorldObject_PhobosPowerStation or IPhobosPowerMaker { MakesPower: true } || place is not Caravan && WantedAt(tile) > 0f);
}
