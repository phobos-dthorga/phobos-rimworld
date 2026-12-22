using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldLines;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.PowerLines;

/// <summary>One stretch of a line, from a tile to the next: planned, standing, or fallen. Saved.</summary>
public sealed class PowerSpan : IExposable, IWorldStretch
{
    public PlanetTile a = PlanetTile.Invalid;
    public PlanetTile b = PlanetTile.Invalid;
    public PhobosPowerWireDef? wire;
    /// <summary>Whether it stands; otherwise it is only planned.</summary>
    public bool built;
    /// <summary>Whether it carries one of the parts that every so many stretches need.</summary>
    public bool part;
    public bool down;
    /// <summary>Asked to be taken down: it carries on until somebody does it.</summary>
    public bool takeDown;
    /// <summary>When it was put up or last seen to.</summary>
    public int tendedTick;

    /// <summary>Who takes power from it on the quiet, and how much they want, in watts (Framework 0.457.0, RP10).</summary>
    public Faction? tappedBy;
    public int tapWatts;

    /// <summary>What they get now; written with <see cref="flow"/>, never saved.</summary>
    public FlowUser? tap;

    /// <summary>What it carries now; written by <see cref="WorldComponent_PhobosPowerLines.Settle"/>, never saved.</summary>
    public FlowSpan? flow;

    PlanetTile IWorldStretch.A => a;
    PlanetTile IWorldStretch.B => b;

    public bool Live => built && !down;

    public bool Touches(PlanetTile tile) => a == tile || b == tile;

    public PlanetTile Other(PlanetTile tile) => a == tile ? b : a;

    public bool Joins(PlanetTile one, PlanetTile other) => a == one && b == other || a == other && b == one;

    public IEnumerable<ThingDefCountClass> Cost => wire == null ? Enumerable.Empty<ThingDefCountClass>() : wire.CostOf(part);

    /// <summary>The years since anybody saw to it.</summary>
    public float YearsUntended => (Find.TickManager.TicksGame - tendedTick) / (float)GenDate.TicksPerYear;

    /// <summary>The chance that it falls today.</summary>
    public double FallChance
    {
        get
        {
            Tile? ground = Find.WorldGrid[a];
            return PowerLineRule.FallChance(PhobosPowerLineRulesDef.Current.fallChancePerDay, YearsUntended, ground?.rainfall ?? 0f, ground?.PrimaryBiome is { TreeDensity: > 0.3f });
        }
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref a, "PhobosLineA", PlanetTile.Invalid);
        Scribe_Values.Look(ref b, "PhobosLineB", PlanetTile.Invalid);
        Scribe_Defs.Look(ref wire, "PhobosLineWire");
        Scribe_Values.Look(ref built, "PhobosLineBuilt");
        Scribe_Values.Look(ref part, "PhobosLinePart");
        Scribe_Values.Look(ref down, "PhobosLineDown");
        Scribe_Values.Look(ref takeDown, "PhobosLineTakeDown");
        Scribe_Values.Look(ref tendedTick, "PhobosLineTended");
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

/// <summary>A piece of line between two places, or two forks, all of one wire and in one state: what a list shows as one line.</summary>
public sealed record PowerRun(List<PowerSpan> Spans, PlanetTile From, PlanetTile To)
{
    public PowerSpan First => Spans[0];
    public bool Built => First.built;
    public bool TakeDown => First.takeDown;
    public int Fallen => Spans.Count(static span => span.down);
    public double Ohms => Spans.Sum(static span => span.wire?.OhmsPerTile ?? 0);
    public float Into => (float)Spans.Select(static span => span.flow?.Flow ?? 0).DefaultIfEmpty(0).Max();
    /// <summary>What the wire itself turns to heat.</summary>
    public float Warms => (float)Spans.Sum(static span => span.flow?.Lost ?? 0);
    /// <summary>What goes in and does not come out: the wire's own, and what somebody takes on the way.</summary>
    public float Lost => Warms + (float)Spans.Sum(static span => span.tap?.Gets ?? 0);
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
                    FrameworkMod.Logger.Warn("A kind of place on power lines failed and takes no power from now on: " + error);
                    sources.RemoveAt(i);
                }
            }
        }
        return wants;
    }

    /// <summary>What stands at a tile, in words: a home, a town or another place by its name, or where it is.</summary>
    public static string Name(PlanetTile tile) =>
        Find.WorldObjects.ObjectsAt(tile).FirstOrDefault(static place => place is MapParent) is { } here ? here.LabelCap
        : Find.WorldObjects.ObjectsAt(tile).FirstOrDefault(place => place is WorldObject_PhobosPowerStation || place is not Caravan && WantedAt(tile) > 0f) is { } far ? far.LabelCap
        : WorldPlaces.Describe(tile).CapitalizeFirst();
}
