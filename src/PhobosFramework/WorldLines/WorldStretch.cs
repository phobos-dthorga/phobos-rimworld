using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>
/// One stretch of a line, from a tile to the next: planned, standing, or fallen. Saved, under the names the power lines gave it (Framework 0.455.0; one for every kind of line since 0.853.0). Subclass it for a
/// line whose stretches keep something more, and call the base's <see cref="ExposeData"/>.
/// </summary>
public class WorldStretch : IExposable, IWorldStretch
{
    public PlanetTile a = PlanetTile.Invalid;
    public PlanetTile b = PlanetTile.Invalid;
    public PhobosWorldLineMaterialDef? material;
    /// <summary>Whether it stands; otherwise it is only planned.</summary>
    public bool built;
    /// <summary>Whether it carries one of the parts that every so many stretches need.</summary>
    public bool part;
    public bool down;
    /// <summary>Asked to be taken down: it stays in use until somebody does it.</summary>
    public bool takeDown;
    /// <summary>When it was put up or last seen to.</summary>
    public int tendedTick;

    PlanetTile IWorldStretch.A => a;
    PlanetTile IWorldStretch.B => b;

    public bool Live => built && !down;

    public bool Touches(PlanetTile tile) => a == tile || b == tile;

    public PlanetTile Other(PlanetTile tile) => a == tile ? b : a;

    public bool Joins(PlanetTile one, PlanetTile other) => a == one && b == other || a == other && b == one;

    public IEnumerable<ThingDefCountClass> Cost => material == null ? Enumerable.Empty<ThingDefCountClass>() : material.CostOf(part);

    /// <summary>The years since anybody saw to it.</summary>
    public float YearsUntended => (Find.TickManager.TicksGame - tendedTick) / (float)GenDate.TicksPerYear;

    /// <summary>The chance that it falls today.</summary>
    public double FallChance
    {
        get
        {
            Tile? ground = Find.WorldGrid[a];
            return WorldLineRule.FallChance(material?.line.fallChancePerDay ?? 0f, YearsUntended, ground?.rainfall ?? 0f, ground?.PrimaryBiome is { TreeDensity: > 0.3f });
        }
    }

    public virtual void ExposeData()
    {
        Scribe_Values.Look(ref a, "PhobosLineA", PlanetTile.Invalid);
        Scribe_Values.Look(ref b, "PhobosLineB", PlanetTile.Invalid);
        Scribe_Defs.Look(ref material, "PhobosLineWire");
        Scribe_Values.Look(ref built, "PhobosLineBuilt");
        Scribe_Values.Look(ref part, "PhobosLinePart");
        Scribe_Values.Look(ref down, "PhobosLineDown");
        Scribe_Values.Look(ref takeDown, "PhobosLineTakeDown");
        Scribe_Values.Look(ref tendedTick, "PhobosLineTended");
    }
}

/// <summary>A piece of line between two places, or two forks, all laid with one thing and in one state: what a list shows as one line.</summary>
public class WorldLineRun<TStretch> where TStretch : WorldStretch
{
    public WorldLineRun(List<TStretch> stretches, PlanetTile from, PlanetTile to) => (Stretches, From, To) = (stretches, from, to);

    public List<TStretch> Stretches { get; }
    public PlanetTile From { get; }
    public PlanetTile To { get; }

    public TStretch First => Stretches[0];
    public bool Built => First.built;
    public bool TakeDown => First.takeDown;
    public int Fallen => Stretches.Count(static stretch => stretch.down);
    /// <summary>The years since anybody saw to its oldest stretch.</summary>
    public float YearsUntended => Stretches.Max(static stretch => stretch.YearsUntended);

    /// <summary>What all of it takes to lay.</summary>
    public IEnumerable<ThingDefCountClass> Cost =>
        Stretches.SelectMany(static stretch => stretch.Cost).GroupBy(static one => one.thingDef).Select(static what => new ThingDefCountClass(what.Key, what.Sum(static one => one.count)));
}
