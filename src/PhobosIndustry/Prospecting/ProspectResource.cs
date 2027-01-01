using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Pits;
using Phobos.Industry.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Prospecting;

/// <summary>What the ground of one tile holds of one thing.</summary>
/// <param name="Ratio">How much beside ordinary ground, 1 for ordinary: what finds are put in order by.</param>
/// <param name="Figure">The exact figure: an ore's share of all ore here, or a seam's kilograms.</param>
/// <param name="Lumps">For an ore, all ore lumps for every 10,000 cells here; else 0.</param>
/// <param name="Deep">About how much of it a survey truck read deep under the tile (0.23.0); 0 where none did.</param>
/// <param name="Left">For an ore, how much of it is left in the hills, 0 to 1, where it was mined (0.24.0).</param>
public readonly record struct ProspectReading(double Ratio, double Figure, double Lumps, int Deep = 0, double Left = 1.0)
{
    public GroundGrade Grade => ProspectRule.Grade(Ratio);
}

/// <summary>
/// One thing worth looking for in the ground (D'thorga Industry 0.21.0; docs/development/world/prospecting.md): an ore of the world's, or what a pit digs. Any mod's ore and any
/// mod's kind of pit is one, by its Def, with nothing named here.
/// <para>Cost: a reading is a few microseconds, and none is kept here. Which there are is worked out once a session.</para>
/// </summary>
public abstract class ProspectResource
{
    static List<ProspectResource>? all;

    /// <summary>Everything there is to look for: what pits dig first, then the ores by name.</summary>
    public static IReadOnlyList<ProspectResource> All => all ??= PitGround.Kinds.Select(static kind => (ProspectResource)new SeamResource(kind))
        .Concat(GroundSheets.OreNames.Select(static name => DefDatabase<ThingDef>.GetNamedSilentFail(name)).OfType<ThingDef>().Concat(DeepGround.Ores).Distinct().OrderBy(static def => def.label)
            .Select(static def => (ProspectResource)new OreResource(def))).ToList();

    /// <summary>By its saved name; null for one whose mod is gone.</summary>
    public static ProspectResource? Of(string? key) => key.NullOrEmpty() ? null : All.FirstOrDefault(each => each.Key == key);

    protected ProspectResource(string key, ThingDef good) => (Key, Good) = (key, good);

    /// <summary>Its name in saves: never change how one is made.</summary>
    public string Key { get; }
    /// <summary>What is dug.</summary>
    public ThingDef Good { get; }
    public string Label => Good.label;
    public Texture2D Icon => Good.uiIcon;

    /// <summary>What a tile holds of it, whoever knows; a caller shows it only of ground that is known.</summary>
    public abstract ProspectReading Read(PlanetTile tile);

    /// <summary>Whether it only ever lies deep under the ground, where nobody sees it from above or on foot (0.23.0).</summary>
    public virtual bool OnlyDeep => false;

    /// <summary>What is known of a tile that somebody has seen: what it holds, with what was read deep under it (PR14).</summary>
    public ProspectReading Known(PlanetTile tile)
    {
        ProspectReading reading = Read(tile);
        return DeepGround.Known(tile) is { Units: > 0 } deep && deep.Ore == Good
            ? reading with { Deep = deep.Units, Ratio = System.Math.Max(reading.Ratio, deep.Units / DeepGround.Ordinary(Good)) } : reading;
    }

    /// <summary>Whether a tile could well hold it, by what anybody can see from the map: never by the seed's own word (PR5).</summary>
    public abstract bool Could(PlanetTile tile);

    /// <summary>A reading's exact figures, in words.</summary>
    public abstract string Exact(in ProspectReading reading);

    /// <summary>Everything a tile holds that is worth a word, the best first.</summary>
    public static List<(ProspectResource What, ProspectReading Reading)> At(PlanetTile tile)
    {
        var found = new List<(ProspectResource, ProspectReading)>();
        GroundOreReading? ores = GroundSheets.OresOf(tile);
        foreach (ProspectResource what in All)
        {
            ProspectReading reading = what is OreResource ore ? ores == null ? default : ore.From(ores) : what.Read(tile);
            if (reading.Grade != GroundGrade.None) found.Add((what, reading));
        }
        found.Sort(static (a, b) => b.Item2.Ratio.CompareTo(a.Item2.Ratio));
        return found;
    }

    /// <summary>The best grade of anything a tile holds.</summary>
    public static GroundGrade Best(PlanetTile tile) => At(tile) is { Count: > 0 } found ? found[0].Reading.Grade : GroundGrade.None;

    sealed class OreResource : ProspectResource
    {
        readonly double ordinary;

        public OreResource(ThingDef good) : base("ore:" + good.defName, good) => ordinary = GroundSheets.OrdinaryShare(good.defName);

        public override bool OnlyDeep => ordinary <= 0.0;

        internal ProspectReading From(GroundOreReading ores)
        {
            double share = ores.ShareOf(Good.defName);
            // By how rich the ground is and what is left of it since 0.24.0 (PR20, PR22).
            return new ProspectReading(ProspectRule.OreRatio(ores.Present, share, ordinary), share, ores.Present, Left: ores.LeftOf(Good.defName));
        }

        public override ProspectReading Read(PlanetTile tile) => GroundSheets.OresOf(tile) is { } ores ? From(ores) : default;

        public override bool Could(PlanetTile tile) => GroundSheets.RockOf(tile) is { } rock && ProspectRule.Could(rock.Lumps, rock.Leans.TryGetValue(Good.defName, out double lean) ? lean : 1.0);

        public override string Exact(in ProspectReading reading)
        {
            string deep = reading.Deep > 0 ? "PhobosProspect_ExactDeep".Translate(reading.Deep.ToString("N0").Named("UNITS")).Resolve() : "";
            // First in the line, for a narrow row cuts its end off.
            string mined = reading.Left < 0.995 ? "PhobosProspect_ExactMined".Translate(((float)reading.Left).ToStringPercent("F0").Named("SHARE")).Resolve() + "; " : "";
            if (deep.Length > 0 && ProspectRule.Grade(ProspectRule.OreRatio(reading.Lumps, reading.Figure, ordinary)) == GroundGrade.None) return deep;
            int size = Find.World.info.initialMapSize.x;
            return mined + (deep.Length > 0 ? deep + "; " : "") + "PhobosProspect_ExactOre".Translate(((float)reading.Figure).ToStringPercent("F0").Named("SHARE"),
                ProspectRule.OnMap(reading.Lumps, reading.Figure, (double)size * size).ToString("0").Named("LUMPS")).Resolve();
        }
    }

    sealed class SeamResource : ProspectResource
    {
        readonly WorldObjectDef kind;
        readonly double ordinary;

        public SeamResource(WorldObjectDef kind) : base("seam:" + kind.defName, kind.GetModExtension<PhobosPitExtension>().good)
        {
            this.kind = kind;
            PitFigures f = kind.GetModExtension<PhobosPitExtension>().figures;
            // The middle of what a seam can hold; the richest come to over one and a half times the least that a pit is worth.
            ordinary = f.leastYears * 60.0 * f.yearsAtPerDay * 1.25;
        }

        public override ProspectReading Read(PlanetTile tile) => PitGround.Seam(kind, tile) is { Any: true } seam ? new ProspectReading(seam.Kilograms / ordinary, seam.Kilograms, 0.0) : default;

        public override bool Could(PlanetTile tile) => PitGround.Could(kind, tile);

        public override string Exact(in ProspectReading reading) => "PhobosProspect_ExactSeam".Translate(PitWords.Tonnes(reading.Figure).Named("TONNES")).Resolve();
    }
}
