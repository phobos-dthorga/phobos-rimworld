using System;
using System.Collections.Generic;
using Phobos.Framework.Environment;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>A works that needs neutrons from a source beside it: how near that must stand, in cells from wall to wall.</summary>
public class CompProperties_PhobosNeutronUser : CompProperties
{
    public int reach = 8;

    public CompProperties_PhobosNeutronUser() => compClass = typeof(CompPhobosNeutronUser);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (parentDef.GetCompProperties<CompProperties_PhobosPlant>()?.plant is not { } plant || !plant.plant.devices.Exists(static device => device.linked))
            yield return parentDef.defName + ": CompProperties_PhobosNeutronUser is on no plant with a neutron source that stands outside it (linked)";
    }
}

/// <summary>
/// The link between a kettle and its neutron source (Framework 0.1069.0; docs/development/machines-and-chemistry/chemistry-fine-chemicals.md, FC58 and FC70). While its batch asks for
/// neutrons it keeps the source it has, or takes the strongest free one in reach; a source serves one works at a time, so others wait their turn. It lets go as its step ends.
/// </summary>
public class CompPhobosNeutronUser : ThingComp, ISteadyLook
{
    [Unsaved]
    CompPhobosPlant? plant;
    /// <summary>The source it has now. Found again after a load, so not saved.</summary>
    public CompPhobosNeutronSource? Source { get; private set; }
    /// <summary>Whether every source in reach that could serve it is busy with another works: it waits its turn, and nothing is wrong.</summary>
    public bool WaitsTurn { get; private set; }

    CompProperties_PhobosNeutronUser Props => (CompProperties_PhobosNeutronUser)props;
    public int Reach => Props.reach;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        plant = parent.GetComp<CompPhobosPlant>();
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<ISteadyLook>.Remove(map, this);
        LetGo();
        base.PostDeSpawn(map, mode);
    }

    public void SteadyLook()
    {
        WaitsTurn = false;
        if (!parent.Spawned || plant?.Run is not { } run) return;
        if (!run.WantsNeutrons)
        {
            LetGo();
            run.Neutrons = 0;
            return;
        }
        if (Source is { } held && !(held.Ready && Near(held.parent) && (held.Serves == null || held.Serves == this))) LetGo();
        if (Source == null)
        {
            Source = Strongest(out bool busy);
            WaitsTurn = Source == null && busy;
            Source?.Call(this);
        }
        run.Neutrons = Source?.Strength ?? 0;
        if (run.Neutrons > 0 && Source is { } source && Seen.Wants("chemistry.neutron-link", parent, source.parent.def.defName))
        {
            Seen.Note("chemistry.neutron-link", parent, null, source.parent.def.defName, new[] { new KeyValuePair<string, double>("micromolesPerHour", run.Neutrons * 1e6) });
        }
    }

    void LetGo()
    {
        Source?.Call(null);
        Source = null;
    }

    /// <summary>The strongest source in reach that is ready and serves nobody else, and whether one that is ready does.</summary>
    CompPhobosNeutronSource? Strongest(out bool busy)
    {
        busy = false;
        CompPhobosNeutronSource? best = null;
        IReadOnlyList<CompPhobosNeutronSource> all = MapRegistry<CompPhobosNeutronSource>.On(parent.Map);
        for (int i = 0; i < all.Count; i++)
        {
            if (!all[i].Ready || !Near(all[i].parent)) continue;
            if (all[i].Serves is { } other && other != this) busy = true;
            else if (best == null || all[i].Props.neutronsPerHour > best.Props.neutronsPerHour) best = all[i];
        }
        return best;
    }

    /// <summary>Whether any source stands in reach, at work or not.</summary>
    public bool AnyNear
    {
        get
        {
            IReadOnlyList<CompPhobosNeutronSource> all = MapRegistry<CompPhobosNeutronSource>.On(parent.Map);
            for (int i = 0; i < all.Count; i++) if (Near(all[i].parent)) return true;
            return false;
        }
    }

    bool Near(Thing other)
    {
        CellRect mine = parent.OccupiedRect(), theirs = other.OccupiedRect();
        int across = Math.Max(0, Math.Max(theirs.minX - mine.maxX, mine.minX - theirs.maxX)), along = Math.Max(0, Math.Max(theirs.minZ - mine.maxZ, mine.minZ - theirs.maxZ));
        return across * across + along * along <= Props.reach * Props.reach;
    }

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned) return "";
        if (Source is { } source) return "PhobosNeutron_From".Translate(source.parent.LabelNoParenthesis.Named("SOURCE")).Resolve();
        if (WaitsTurn) return "PhobosNeutron_Turn".Translate().Resolve();
        return AnyNear ? "" : "PhobosNeutron_None".Translate(Props.reach.Named("CELLS")).Resolve();
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        IReadOnlyList<CompPhobosNeutronSource> all = MapRegistry<CompPhobosNeutronSource>.On(parent.Map);
        for (int i = 0; i < all.Count; i++)
        {
            if (Near(all[i].parent)) GenDraw.DrawLineBetween(parent.TrueCenter(), all[i].parent.TrueCenter(), all[i] == Source ? SimpleColor.Magenta : SimpleColor.White);
        }
    }
}
