using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// What is drawn while pipes are placed: the pipes under floors, and the pipe under each machine. A machine shows nothing of where it joins (Framework 0.760.0,
/// the owner's direction of 17 Dec 2026): its whole underside is laid with its pipe, so a pipe beside it anywhere joins it, as the game's own conduits do. Since
/// 0.763.0 that underside is drawn in the pipe's own picture while pipes or machines are placed and while the machine is selected, as Rimefeller's hidden pipe
/// under a machine is. It is only a picture: no pipe is laid there, so a machine with several goods on one pipe keeps them apart.
/// </summary>
public static class PipeMarks
{
    /// <summary>A pipe under the floor, drawn over it.</summary>
    public static void DrawHidden(Building_PhobosGasPipe pipe) => Draw(pipe.Position, pipe.Graphic.MatSingleFor(pipe));

    /// <summary>
    /// One cell of a machine's underside: the pipe of this kind, joined towards <paramref name="links"/>, in the colour of <paramref name="good"/>, or bare where
    /// it has none. Nothing is drawn where no pipe of this kind is installed.
    /// </summary>
    public static void DrawUnderside(PipeKind kind, IntVec3 cell, LinkDirections links, PhobosPipedDef? good)
    {
        if (MaterialFor(kind, good) is { } material) Draw(cell, MaterialAtlasPool.SubMaterialFromAtlas(material, links));
    }

    static void Draw(IntVec3 cell, Material material) =>
        Graphics.DrawMesh(MeshPool.plane10, cell.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays), Quaternion.identity, material, 0);

    /// <summary>Each kind's pipe picture and its bare colour, from the first pipe Def of that kind; null where none is installed. Found once.</summary>
    static readonly Dictionary<PipeKind, (Graphic picture, Color bare)?> looks = new();
    /// <summary>Each kind's picture in each good's colour (null for bare), found once.</summary>
    static readonly Dictionary<(PipeKind, PhobosPipedDef?), Material?> materials = new();

    static Material? MaterialFor(PipeKind kind, PhobosPipedDef? good)
    {
        if (materials.TryGetValue((kind, good), out Material? found)) return found;
        Material? material = null;
        if (LookOf(kind) is { } look)
        {
            Color colour = good?.colour ?? look.bare;
            material = look.picture.GetColoredVersion(look.picture.Shader, colour, colour).MatSingle;
        }
        materials[(kind, good)] = material;
        return material;
    }

    static (Graphic picture, Color bare)? LookOf(PipeKind kind)
    {
        if (looks.TryGetValue(kind, out (Graphic, Color)? known)) return known;
        (Graphic, Color)? look = null;
        ThingDef? def = DefDatabase<ThingDef>.AllDefsListForReading.FirstOrDefault(d =>
            d.drawerType != DrawerType.None && d.thingClass != null && typeof(Building_PhobosGasPipe).IsAssignableFrom(d.thingClass)
            && d.graphicData?.Graphic is Graphic_Linked && PlaceWorker_PhobosGasPipe.KindOf(d) == kind);
        if (def?.graphicData.Graphic is Graphic_Linked linked)
        {
            // A pipe that carries nothing gives its kind's bare colour (the heated pipe's lagging is lighter than the steel ones'), from the pipe's own class.
            Color bare = ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def)).DrawColor;
            look = (linked.SubGraphic, bare);
        }
        looks[kind] = look;
        return look;
    }
}

/// <summary>
/// Where a pipe may go, gas, liquid or heated by its class: not on another of its kind, never where it would join two goods, and never where it would bring a holder a
/// good its plant cannot hold. A pipe of the other kind may lie on the same cell: the two never join.
/// </summary>
public class PlaceWorker_PhobosGasPipe : PlaceWorker
{
    /// <summary>Which pipe a Def is, by its class.</summary>
    internal static PipeKind KindOf(BuildableDef def)
    {
        Type? type = (def as ThingDef)?.thingClass;
        return typeof(Building_PhobosHeatedPipe).IsAssignableFrom(type) ? PipeKind.Heated : typeof(Building_PhobosLiquidPipe).IsAssignableFrom(type) ? PipeKind.Liquid : PipeKind.Gas;
    }

    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null)
    {
        MapComponent_PhobosPipes pipes = MapComponent_PhobosPipes.For(map, KindOf(checkingDef));
        bool valve = typeof(Building_PhobosGasValve).IsAssignableFrom((checkingDef as ThingDef)?.thingClass);
        // A machine's underside is already laid with its pipe (Framework 0.775.0, as a parked vehicle's own wiring refuses a conduit over it).
        if (pipes.MachineOver(loc) is { } machine && !UndersideRule.PlayerMayLayUnder(hostOwnsNetworkThere: true)) return new AcceptanceReport("PhobosPipe_MachineOwnsUnderside".Translate(machine.parent.LabelShort.Named("MACHINE")));
        // A pipe of the same kind may replace another of its kind, the game's own way (their shared replace tag): a valve set into a pipe, or a pipe sunk under
        // the floor. The same piece over itself is refused.
        if (pipes.PieceAt(loc) is { } here && UndersideRule.Meets(sameNetworkHere: true, GenConstruct.CanReplace(checkingDef, here.def, null, here.Stuff)) == PieceMeeting.Refused)
            return new AcceptanceReport("PhobosPipe_AlreadyHere".Translate(here.LabelShort.Named("PIPE")));
        return pipes.MayLay(loc, valve ? rot : null);
    }

    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null) =>
        MapComponent_PhobosPipes.For(Find.CurrentMap, KindOf(def)).DrawWhilePlacing();
}

/// <summary>On a machine with ports: shows the hidden pipes while it is placed, and refuses a place where its edges would meet a pipe with another good.</summary>
public class PlaceWorker_PhobosPlantPorts : PlaceWorker
{
    static PhobosPlantDef? PlantOf(BuildableDef def) => (def as ThingDef)?.GetCompProperties<CompProperties_PhobosPlant>()?.plant;

    static IEnumerable<PipeKind> KindsOf(PhobosPlantDef plant) => plant.ports.Select(port => port.Kind).Distinct();

    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null)
    {
        if (PlantOf(checkingDef) is not { } plant) return AcceptanceReport.WasAccepted;
        foreach (PipeKind kind in KindsOf(plant))
        {
            AcceptanceReport report = MapComponent_PhobosPipes.For(map, kind).MayPlace((ThingDef)checkingDef, plant, loc, rot);
            if (!report.Accepted) return report;
        }
        return AcceptanceReport.WasAccepted;
    }

    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null)
    {
        if (PlantOf(def) is not { } plant) return;
        foreach (PipeKind kind in KindsOf(plant)) MapComponent_PhobosPipes.For(Find.CurrentMap, kind).DrawWhilePlacing();
    }
}
