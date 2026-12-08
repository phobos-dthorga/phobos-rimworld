using System.Collections.Generic;
using DubsBadHygiene;
using Phobos.Framework.Persistence;
using RimWorld;
using Verse;

namespace Phobos.Framework.Hygiene;

/// <summary>Dubs Bad Hygiene's side of a <see cref="PipeUnderlay"/>: what counts as plumbing on a cell, and the pipe to lay.</summary>
public static class DubsPipes
{
    /// <summary>Dubs' hidden plumbing, the pipe laid beneath things: it joins the net, shows in the plumbing overlay and draws nothing on the ground (owner,
    /// 13 Nov 2026, seeing grids of pipe under parked aircraft on 0.108.0: "You need to use the Hidden versions of them"). Framework 0.107.0 and 0.108.0 laid
    /// the visible pipe, "sewagePipeStuff"; the pieces of ours they laid are swapped for this one at the next look (PipeUnderlay.Renew).</summary>
    const string Pipe = "sewagePipeHidden";

    /// <summary>Whether a thing is the hidden plumbing our versions before 0.107.0 laid, for the once-only adoption of pieces 0.107.0's loading fault orphaned.
    /// It is the pipe we lay again now, so what is adopted is simply kept.</summary>
    public static bool IsOldHidden(Thing thing) => thing.def.defName == Pipe;

    static ThingDef? def;
    static bool looked;

    /// <summary>The pipe laid beneath things, or null without Dubs Bad Hygiene's plumbing.</summary>
    public static ThingDef? Def
    {
        get
        {
            if (!looked)
            {
                def = DefDatabase<ThingDef>.GetNamedSilentFail(Pipe);
                looked = true;
            }
            return def;
        }
    }

    /// <summary>Dubs' water and sewage share one plumbing net, whose pipes are all in Sewage mode.</summary>
    public static bool IsPiped(IntVec3 cell, Map map)
    {
        var things = cell.GetThingList(map);
        for (int i = 0; i < things.Count; i++)
        {
            if (things[i].TryGetComp<CompPipe>() is { mode: PipeType.Sewage }) return true;
        }
        return false;
    }

    /// <summary>
    /// Takes up the hidden pipe one of our underlays laid on a cell, so a stand-in with Dubs' own pipe comp (a trailer's waste tank or water feed, a crew water
    /// tank) can stand there (Framework 0.551.1; the night run of 8 Dec 2026 logged "More than 1 pipe comp in the same cell" under a parked shower trailer and a
    /// drill rig: the vehicle's underlay had piped the cell while its stand-in was up, and the stand-in was laid on top). Called before laying a stand-in, and
    /// with the stand-in itself as <paramref name="keep"/> at each look, which clears a save that already holds both. A pipe the player built is never touched.
    /// Returns whether anything was taken up; the caller redraws.
    /// </summary>
    public static bool ClearUnderlayAt(IntVec3 cell, Map map, Thing? keep = null)
    {
        if (!cell.InBounds(map)) return false;
        List<Thing> things = cell.GetThingList(map);
        bool took = false;
        for (int i = things.Count - 1; i >= 0; i--)
        {
            Thing thing = things[i];
            if (thing == keep || !PipeUnderlay.LaidByUs(thing) || thing.TryGetComp<CompPipe>() is not { mode: PipeType.Sewage }) continue;
            thing.Destroy(DestroyMode.Vanish);
            took = true;
        }
        return took;
    }

    /// <summary>
    /// Brings Dubs' drawing up to date after we laid, swapped or took up pieces on a map (Framework 0.108.3; the owner's report of 13 Nov 2026: our plumbing
    /// beneath parked vehicles showed in the plumbing overlay as loose dashes, not a joined run). Dubs' overlay joins a pipe to a neighbour only where its own
    /// zone grid says plumbing lies (HygienePipeMapComp.ZoneAt); a new pipe only marks that grid dirty, and Dubs rebuilds it once a frame, while the sections
    /// holding our pieces could be drawn without it. So the grid is rebuilt now, through Dubs' own public call (the one it makes itself in multiplayer
    /// straight after a pipe registers), and the sections under the area and around it are marked to redraw, so neighbouring runs join to ours too.
    /// Called only after a look that changed something: nothing per tick.
    /// </summary>
    public static void Redraw(Map? map, CellRect area)
    {
        if (map == null || PlumbingFeed.LiteMode) return;
        map.PipeNet().RegenPipeGrids();
        foreach (IntVec3 cell in area.ExpandedBy(1).ClipInsideMap(map)) map.mapDrawer.MapMeshDirty(cell, MapMeshFlagDefOf.Buildings);
    }

    public static Thing? Make()
    {
        ThingDef? pipe = Def;
        return pipe == null ? null : ThingMaker.MakeThing(pipe, pipe.MadeFromStuff ? GenStuff.DefaultStuffFor(pipe) : null);
    }
}

/// <summary>
/// Gives a building its own Dubs Bad Hygiene plumbing beneath it (<see cref="CompPhobosPipeUnderlay"/>), so the pipes either side of
/// it join through it. It lives in the Framework's Dubs Bad Hygiene assembly, so add it in a patch that runs only
/// with Dubs Bad Hygiene active, as our electrolyser, safety shower and conveyor oven do.
/// </summary>
public class CompProperties_PhobosPipeUnderlay : CompProperties
{
    /// <summary>For a building whose only use for water is drinking: nothing is laid while Dubs' thirst is off (Framework 0.420.0).</summary>
    public bool onlyWithThirst;

    public CompProperties_PhobosPipeUnderlay() => compClass = typeof(CompPhobosPipeUnderlay);
}

/// <summary>
/// A building's own plumbing beneath it. On load it lays them once every thing is spawned, so it sees the pipes already there and an older save converts by itself.
/// It stays out of the way when a building is lifted whole, such as on a gravship, which carries the pipes too.
/// </summary>
public class CompPhobosPipeUnderlay : ThingComp
{
    PipeUnderlay underlay = new();

    void Lay()
    {
        if (PlumbingFeed.LiteMode || !parent.Spawned) return;
        if (((CompProperties_PhobosPipeUnderlay)props).onlyWithThirst && !DubsBadHygiene.Settings.ThirstNeed) return;
        Map map = parent.Map;
        int before = underlay.Changes;
        // Once, for a building saved before Framework 0.108.0: the hidden pipe its earlier versions laid, orphaned by 0.107.0's loading fault, is taken back.
        underlay.AdoptOnce(parent.OccupiedRect(), map, DubsPipes.IsOldHidden);
        underlay.Renew(DubsPipes.Def, DubsPipes.Make);
        underlay.Fill(parent.OccupiedRect(), map, cell => DubsPipes.IsPiped(cell, map), DubsPipes.Make);
        if (underlay.Changes != before) DubsPipes.Redraw(map, parent.OccupiedRect());
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (respawningAfterLoad) LongEventHandler.ExecuteWhenFinished(Lay);
        else Lay();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        if (mode != DestroyMode.WillReplace)
        {
            int before = underlay.Changes;
            underlay.Clear();
            // The building has left its cells already, so its footprint is read from where it stood.
            if (underlay.Changes != before) DubsPipes.Redraw(map, GenAdj.OccupiedRect(parent.Position, parent.Rotation, parent.def.Size));
        }
        base.PostDeSpawn(map, mode);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Deep.Look(ref underlay, "PhobosPipeUnderlay");
        underlay ??= new PipeUnderlay();
    }
}
