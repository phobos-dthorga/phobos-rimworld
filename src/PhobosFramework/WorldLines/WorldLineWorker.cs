using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>
/// What a line written in XML does (Framework 0.853.0; docs/development/world-lines.md, WL11). Subclass it, override what you need, and name it as the Def's <c>workerClass</c>. One is made for each world and is
/// not saved: what your line must remember goes in a stretch of your own (<c>stretchClass</c>) or in a component of yours. One that throws is named once in the log and rests; the line stays.
/// </summary>
public class WorldLineWorker
{
    /// <summary>The lines of this kind in the loaded world: their stretches, and whether they join two places.</summary>
    public WorldLineNet Net { get; internal set; } = null!;

    public PhobosWorldLineDef Kind => Net.Kind;

    /// <summary>Whether it is spoken of at all yet (Framework 0.894.0): while it is not, and none is planned or stands, homes and caravans have no button for it. A pipe waits for the first pump. Asked every
    /// frame while a home or a caravan is selected.</summary>
    public virtual bool Offered => true;

    /// <summary>Why a line cannot be planned from this tile now, in the player's words, or null. Asked while a caravan or a home is selected.</summary>
    public virtual string? PlanRefusal(PlanetTile from) => null;

    /// <summary>Why this route will not do, in the player's words, or null (Framework 0.1044.0): it is then shown and told, and cannot be planned. One that may be only so long says so here.</summary>
    public virtual string? RouteRefusal(WorldLineFigures figures) => null;

    /// <summary>What else to tell the player of a route before it is planned.</summary>
    public virtual IEnumerable<string> RouteNotes(WorldLineFigures figures) => Enumerable.Empty<string>();

    /// <summary>What a route takes laid with one thing, and what it would be worth (Framework 0.894.0); null for the kit's own words, which say what it takes.</summary>
    public virtual string? MaterialText(PhobosWorldLineMaterialDef material, WorldLineFigures figures) => null;

    /// <summary>A caravan has laid, mended, gone over or taken down a stretch; it is changed already. The caravan is null for a developer's click.</summary>
    public virtual void Worked(WorldStretch stretch, LineWorkKind kind, Caravan? caravan) { }

    /// <summary>A stretch has just come down, and the letter about it is being written (Framework 0.894.0): another title for it and what to add to it, or nulls. What else comes of it is done here.
    /// <paramref name="worst"/> is a developer's click, asking for the worst that can.</summary>
    public virtual (string? Title, string? Text) WhatElse(WorldStretch stretch, Settlement? cutBy, bool worst) => (null, null);

    /// <summary>A stretch has come down, by itself or cut by this town's people.</summary>
    public virtual void Fell(WorldStretch stretch, Settlement? cutBy) { }

    /// <summary>Once a game hour, while there is any line of this kind.</summary>
    public virtual void Hour() { }

    /// <summary>Once a day, while there is any line of this kind.</summary>
    public virtual void Day() { }

    /// <summary>A figure of a line that stands, for its card in the window: what goes through it, or what it is worth. Null for none.</summary>
    public virtual WorldLineTile? Tile(WorldLineRun<WorldStretch> run) => null;
}

/// <summary>The lines of a kind written in XML, in the loaded world: what a <see cref="WorldLineWorker"/> and other code of yours read (Framework 0.853.0).</summary>
public sealed class WorldLineNet : WorldLineNet<WorldStretch>, IExposable
{
    PhobosWorldLineDef? kind;
    WorldLineWorker? worker;

    /// <summary>For loading a save.</summary>
    public WorldLineNet() { }

    internal WorldLineNet(PhobosWorldLineDef kind) => this.kind = kind;

    public override PhobosWorldLineDef Kind => kind!;

    /// <summary>Whether its kind is still there: false once the mod that brought it is gone.</summary>
    internal bool Known => kind is { keptElsewhere: false };

    /// <summary>Whether anything is planned, stands or is being worked on.</summary>
    public bool InUse => All.Count > 0 || Jobs.Count > 0;

    public WorldLineWorker Worker => DefWorkers.Made(ref worker, Kind.workerClass, typeof(WorldLineWorker), this, static (made, net) => made.Net = net);

    /// <summary>Whether homes and caravans have its buttons.</summary>
    public bool Offered => InUse || (Kind.ground.water != Rules.LineWater.Only || CaravanMachines.AnyBoats) && OthersCode.Ask(Kind, () => Worker.Offered, false);

    /// <summary>Why a line cannot be planned from here now, or null.</summary>
    public string? PlanRefusal(PlanetTile from) =>
        Kind.Wants is { } project ? Texts.Of("Research", project.LabelCap.Named("PROJECT")) : OthersCode.Ask(Kind, () => Worker.PlanRefusal(from), null);

    protected override WorldStretch NewStretch() => DefWorkers.Make<WorldStretch>(Kind.stretchClass, typeof(WorldStretch));

    protected override void Worked(WorldStretch stretch, LineWorkKind work, Caravan? caravan)
    {
        OthersCode.Run(Kind, () => Worker.Worked(stretch, work, caravan));
        Note(work.ToString(), WorldPlaces.Describe(stretch.a));
    }

    protected override void Fallen(WorldStretch stretch, Settlement? cutBy)
    {
        OthersCode.Run(Kind, () => Worker.Fell(stretch, cutBy));
        Note(cutBy == null ? "fell" : "cut", WorldPlaces.Describe(stretch.a));
    }

    protected override (string? Title, string? Text) WhatElse(WorldStretch stretch, Settlement? cutBy, bool worst) =>
        OthersCode.Ask<(string?, string?)>(Kind, () => Worker.WhatElse(stretch, cutBy, worst), (null, null));

    protected override string MaterialText(PhobosWorldLineMaterialDef material, WorldLineFigures figures) =>
        OthersCode.Ask(Kind, () => Worker.MaterialText(material, figures), null) ?? base.MaterialText(material, figures);

    public override string? RouteRefusal(WorldLineFigures figures) => OthersCode.Ask(Kind, () => Worker.RouteRefusal(figures), null);

    protected override IEnumerable<string> RouteNotes(WorldLineFigures figures) => OthersCode.Ask(Kind, () => Worker.RouteNotes(figures).ToList(), new List<string>());

    public override void Planned(int count, PhobosWorldLineMaterialDef material) => Note("planned", count + " stretches of " + material.label);

    void Note(string what, string detail)
    {
        if (Seen.Wants("framework.world-line", null, what)) Seen.Note("framework.world-line", null, Kind.defName + ": " + detail, what);
    }

    /// <summary>One step of 250 ticks.</summary>
    internal void Pass(bool hour, bool day)
    {
        AdvanceAll();
        if (day)
        {
            Wear();
            WorldLineEnemies.Day(this);
            OthersCode.Run(Kind, () => Worker.Day());
        }
        if (hour) OthersCode.Run(Kind, () => Worker.Hour());
    }

    public void ExposeData()
    {
        Scribe_Defs.Look(ref kind, "PhobosWorldLine");
        Expose();
    }
}
