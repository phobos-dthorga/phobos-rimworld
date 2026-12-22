using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>
/// Every line written in XML (Framework 0.853.0; docs/development/world-lines.md, WL11), one <see cref="WorldLineNet"/> for each kind. Power lines keep their own.
/// <para>Cost: nothing for a kind nobody has laid or planned. Otherwise a step of 250 ticks for the caravans at work, and a chance for each stretch once a day.</para>
/// </summary>
public sealed class WorldComponent_PhobosWorldLines : WorldComponent
{
    List<WorldLineNet> saved = new();
    List<WorldLineNet>? nets;

    public WorldComponent_PhobosWorldLines(World world) : base(world) { }

    static readonly KeptWorldPart<WorldComponent_PhobosWorldLines> kept = new();

    /// <summary>The loaded world's.</summary>
    public static WorldComponent_PhobosWorldLines? Current => kept.Get();

    /// <summary>The kinds of line the kit keeps.</summary>
    public static IEnumerable<PhobosWorldLineDef> Kinds => DefDatabase<PhobosWorldLineDef>.AllDefsListForReading.Where(static kind => !kind.keptElsewhere);

    public IReadOnlyList<WorldLineNet> Nets => nets ??= Kinds.Select(kind => saved.Find(net => net.Kind == kind) ?? new WorldLineNet(kind)).ToList();

    /// <summary>The lines of a kind in the loaded world, or null with no world loaded or for a kind kept elsewhere.</summary>
    public static WorldLineNet? Of(PhobosWorldLineDef kind) => Current?.Nets.FirstOrDefault(net => net.Kind == kind);

    public override void WorldComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now % WorldLineNet.Step != 0) return;
        bool hour = now % GenDate.TicksPerHour == 0, day = now % GenDate.TicksPerDay == 0;
        foreach (WorldLineNet net in Nets)
            if (net.InUse) net.Pass(hour, day);
    }

    public override void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving) saved = Nets.Where(static net => net.InUse).ToList();
        Scribe_Collections.Look(ref saved, "PhobosWorldLineNets", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        saved ??= new List<WorldLineNet>();
        saved.RemoveAll(static net => net is not { Known: true });
        nets = null;
    }
}
