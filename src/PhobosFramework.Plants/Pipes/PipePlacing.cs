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
/// What is drawn while pipes are placed: every pipe, over what stands on it (Framework 0.915.0; before it, those under floors), and the pipe under each machine. A machine shows nothing of where it joins (Framework 0.760.0,
/// the owner's direction of 17 Dec 2026): its whole underside is laid with its pipe, so a pipe beside it anywhere joins it, as the game's own conduits do. Since
/// 0.763.0 that underside is drawn in the pipe's own picture while pipes or machines are placed and while the machine is selected, as Rimefeller's hidden pipe
/// under a machine is. It is only a picture: no pipe is laid there, so a machine with several goods on one pipe keeps them apart.
/// </summary>
public static class PipeMarks
{
    /// <summary>
    /// How high above its layer a good's pipe is drawn, in the game's units (Framework 0.806.1, <see cref="PipeLayerRule.Lift"/>): each good has a height of its
    /// own, so two goods' pipes on one cell never fight over which shows. Nothing for a pipe that names no good.
    /// </summary>
    public static float Lift(PipeKind kind, PhobosPipedDef? good) => PipeLayerRule.Lift((int)kind, good?.index) * Altitudes.AltInc;

    /// <summary>A pipe, buried or not, drawn over what stands on it, at its good's height.</summary>
    public static void DrawLaid(Building_PhobosGasPipe pipe) => Draw(pipe.Position, pipe.Graphic.MatSingleFor(pipe), Lift(pipe.Kind, pipe.Good), 0f);

    /// <summary>
    /// One cell of a machine's underside: the pipe of this kind, joined towards <paramref name="links"/>, in the colour of <paramref name="good"/>, or bare where
    /// it has none. Since 0.806.1 each good of a machine has an underside of its own, drawn at the good's height and, where several are shown at once, moved
    /// <paramref name="lane"/> cells across the cell, so they lie side by side. Nothing is drawn where no pipe of this kind is installed.
    /// </summary>
    public static void DrawUnderside(PipeKind kind, IntVec3 cell, LinkDirections links, PhobosPipedDef? good, float lane = 0f)
    {
        if (MaterialFor(kind, good) is { } material) Draw(cell, MaterialAtlasPool.SubMaterialFromAtlas(material, links), Lift(kind, good), lane);
    }

    /// <summary>A mark on a cell, raised by <paramref name="lift"/> and moved <paramref name="lane"/> cells both across and up, so a lane stays a lane along a run whichever way it turns.</summary>
    static void Draw(IntVec3 cell, Material material, float lift, float lane) =>
        Graphics.DrawMesh(MeshPool.plane10, cell.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays) + new Vector3(lane, lift, lane), Quaternion.identity, material, 0);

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
        // A single pipe of before, where the kind has one, gives the bare steel: a good's own pipe is drawn in its colour.
        ThingDef? def = DefDatabase<ThingDef>.AllDefsListForReading.OrderBy(d => PhobosPipeCarries.Of(d) != null).FirstOrDefault(d =>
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
/// Where a pipe, a pipe under the floor or a valve may go (Framework 0.805.0: as the game's own conduits, nothing is refused for what it would join, since a pipe
/// joins only pipes and machines of its own good). Only two things are: a piece of a good on a cell that already has that very piece, and a piece under a
/// machine that has its own pipe of that kind beneath it. A piece of a good may replace another of its good, the game's own way (their shared replace tag): a
/// valve set into a pipe, or a pipe sunk under the floor. Pipes of other goods may lie on the same cell: they never join.
/// </summary>
public class PlaceWorker_PhobosGasPipe : PlaceWorker
{
    /// <summary>Which pipe a Def is: by the good it carries, or, for a single pipe of before, by its class.</summary>
    internal static PipeKind KindOf(BuildableDef def)
    {
        if (PhobosPipeCarries.Of(def) is { } good) return PhobosPipeCarries.KindOf(good);
        Type? type = (def as ThingDef)?.thingClass;
        return typeof(Building_PhobosHeatPipe).IsAssignableFrom(type) ? PipeKind.Heat : typeof(Building_PhobosHeatedPipe).IsAssignableFrom(type) ? PipeKind.Heated
            : typeof(Building_PhobosLiquidPipe).IsAssignableFrom(type) ? PipeKind.Liquid : PipeKind.Gas;
    }

    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null)
    {
        MapComponent_PhobosPipes pipes = MapComponent_PhobosPipes.For(map, KindOf(checkingDef));
        // A machine's underside is already laid with its pipe (Framework 0.775.0, as a parked vehicle's own wiring refuses a conduit over it).
        if (pipes.MachineOver(loc) is { } machine && !UndersideRule.PlayerMayLayUnder(hostOwnsNetworkThere: true)) return new AcceptanceReport("PhobosPipe_MachineOwnsUnderside".Translate(machine.Building.LabelShort.Named("MACHINE")));
        if (pipes.PieceAt(loc, PhobosPipeCarries.Of(checkingDef)?.defName ?? "") is { } here && UndersideRule.Meets(sameNetworkHere: true, GenConstruct.CanReplace(checkingDef, here.def, null, here.Stuff)) == PieceMeeting.Refused)
            return new AcceptanceReport("PhobosPipe_AlreadyHere".Translate(here.LabelShort.Named("PIPE")));
        return AcceptanceReport.WasAccepted;
    }

    /// <summary>Shows the pipes and machine undersides of the good being placed only (Framework 0.806.1), so laying liquid oxygen shows only liquid oxygen.</summary>
    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null) =>
        MapComponent_PhobosPipes.For(Find.CurrentMap, KindOf(def)).DrawWhilePlacing(PhobosPipeCarries.Of(def));
}

/// <summary>
/// On a machine with ports, a let-down valve or a radiator: shows the pipes while it is placed. Since Framework 0.805.0 it refuses nothing: each store joins only the pipes of its own
/// good, so a machine may stand beside any pipe, as the game's own buildings stand beside any conduit.
/// </summary>
public class PlaceWorker_PhobosPlantPorts : PlaceWorker
{
    static PhobosPlantDef? PlantOf(BuildableDef def) => (def as ThingDef)?.GetCompProperties<CompProperties_PhobosPlant>()?.plant;

    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null)
    {
        if (def.comps.Exists(comp => comp is IPhobosHeatJointProperties)) MapComponent_PhobosPipes.For(Find.CurrentMap, PipeKind.Heat).DrawWhilePlacing();
        if (PlantOf(def) is not { } plant) return;
        foreach (PipeKind kind in plant.ports.Select(port => port.Kind).Distinct()) MapComponent_PhobosPipes.For(Find.CurrentMap, kind).DrawWhilePlacing();
    }
}
