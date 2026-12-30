using System.Collections.Generic;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// How a thing looks from above while it hangs on an aircraft (Framework 0.1003.0), where that is not worked out from the thing itself
/// (<see cref="Of"/>): a pylon that lies on the ground smaller than it is, or a pod. One picture, its nose up.
/// </summary>
public class HungLook
{
    /// <summary>Its picture; none: the item's own.</summary>
    [NoTranslate] public string? path;
    /// <summary>How long the thing is, cells, and how wide, which says how far apart two on one rack hang. The picture is a square as long as the thing.</summary>
    public float length = 2f;
    public float width = 0.6f;

    /// <summary>What to draw for a thing, or null for one with no single picture of its own and nothing said. A bomb is drawn just as it is when it falls.</summary>
    public static (string Path, Vector2 Size, float Width)? Of(ThingDef def)
    {
        string? own = def.graphicData is { } data && data.graphicClass == typeof(Graphic_Single) ? data.texPath : null;
        if ((PhobosCarriedStoreExtension.Of(def)?.hungLook ?? PhobosStoreCarrierExtension.Of(def)?.hungLook) is { } said)
            return (said.path ?? own) is { } path ? (path, new Vector2(said.length, said.length), said.width) : null;
        if (PhobosStoreExtension.Of(def) is { } figures)
        {
            if (figures.fallingPath is { } falling) return (falling, new Vector2(figures.drawLength, figures.drawLength), figures.drawWidth);
            return own == null ? null : (own, new Vector2(figures.drawWidth, figures.drawLength), figures.drawWidth);
        }
        return own == null ? null : (own, def.graphicData!.drawSize, def.graphicData.drawSize.x);
    }
}

/// <summary>
/// What hangs on her, drawn (JW1, JW13): each pylon, rail, bomb, missile and pod at its own station, beneath the wing or the body, so what sticks out past an
/// edge is seen and the rest is not. It is there from the moment it is carried and gone the moment it leaves. Laid again only when something on her
/// changed, the next time she is drawn. What lies in a bay is under her and is never drawn. Presentation only.
/// </summary>
public sealed partial class CompPhobosStores : ICarriedLook, IVehicleLookSwitch
{
    /// <summary>The state a design's own picture of its open bays is shown by (<see cref="NodeLook.when"/>).</summary>
    public const string BaysOpenLook = "PhobosBaysOpen";
    const string LookKey = "PhobosHungStore";
    /// <summary>How far beneath her body a carrier lies, and what hangs on it lower still: Vehicle Framework's own step between two layers.</summary>
    const float LayerStep = 0.0036585368f;

    // The pictures laid now, and whether they still show what hangs on her. Never saved.
    int laidPictures;
    bool looksStale = true;
    bool baysShown;

    public bool ShowsLook(string when) => when == BaysOpenLook && DoorsOpen;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        looksStale = true;
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        ClearLooks();
        base.PostDeSpawn(map, mode);
    }

    /// <summary>After her pictures are drawn, so changing them here shows with the next frame.</summary>
    public override void PostDraw()
    {
        base.PostDraw();
        if (looksStale) LayLooks(CarriedLooks.Shown(Vehicle));
        LookStates.Follow(Vehicle, ref baysShown, stations.Count > 0 && DoorsOpen);
    }

    public int DrawCarried(Rot8 facing)
    {
        if (CarriedLooks.LayNow(Vehicle, !looksStale)) LayLooks(true);
        return laidPictures;
    }

    void ClearLooks()
    {
        if (laidPictures > 0) Vehicle.DrawTracker?.overlayRenderer?.RemoveOverlays(LookKey);
        laidPictures = 0;
        looksStale = true;
    }

    void LayLooks(bool shown)
    {
        ClearLooks();
        if (!shown || Vehicle.DrawTracker?.overlayRenderer is not { } renderer) return;
        looksStale = false;
        int outside = 0;
        IReadOnlyList<StoreStation> all = Stations;
        for (int i = 0; i < all.Count; i++)
        {
            StoreStation station = all[i];
            if (station.Spec is not { Outside: true } spec) continue;
            if (station.Carrier is { } carrier) outside += Lay(renderer, spec, carrier.def, 1, 1);
            if (station.Store is { } store) outside += Lay(renderer, spec, store, station.Count, 2);
        }
        if (outside > 0 && Seen.Wants("aircraft.stores-drawn", Vehicle))
            Seen.Note("aircraft.stores-drawn", Vehicle, values: new List<KeyValuePair<string, double>> { new("outside", outside), new("pictures", laidPictures) });
    }

    /// <summary>Lays one thing's picture, or as many as a rack shows. Gives how many things should be seen there, whether or not each has a picture.</summary>
    int Lay(GraphicOverlayRenderer renderer, StationSpec spec, ThingDef def, int count, int beneath)
    {
        if (!HungPictureRule.Seen(spec.Outside, count)) return 0;
        if (HungLook.Of(def) is not var (path, size, width)) return 1;
        List<(float Right, float Front)> places = HungPictureRule.Places(spec.aside, spec.along, count, spec.gapCells > 0f ? spec.gapCells : width);
        for (int i = 0; i < places.Count; i++)
        {
            renderer.AddOverlay(LookKey, GraphicOverlay.Create(Picture(def, path, size, places[i], beneath * -LayerStep), Vehicle));
            laidPictures++;
        }
        return places.Count;
    }

    GraphicDataOverlay Picture(ThingDef def, string path, Vector2 size, (float Right, float Front) at, float height)
    {
        VehicleDef body = Vehicle.VehicleDef;
        // A design may draw its body off its middle; what hangs on it goes with it, as a fitting's picture does.
        Vector3 Offset(int facing)
        {
            (float x, float z) = FittingPictureRule.Turned(at.Right, at.Front, facing);
            Vector3 drawn = body.graphicData.DrawOffsetForRot(new Rot4(facing));
            return new Vector3(x + drawn.x, height, z + drawn.z);
        }
        var data = new GraphicDataRGB
        {
            texPath = path, graphicClass = typeof(Graphic_Vehicle), shaderType = ShaderTypeDefOf.Cutout, drawSize = size,
            color = def.graphicData?.color ?? Color.white,
            drawOffset = Offset(0), drawOffsetNorth = Offset(0), drawOffsetEast = Offset(1), drawOffsetSouth = Offset(2), drawOffsetWest = Offset(3),
        };
        // Vehicle Framework goes by the offsets it noted when the data was loaded: note these.
        data.PostLoad();
        return new GraphicDataOverlay { graphicData = data, renderUI = false };
    }
}

/// <summary>Keeps the pictures a design shows by a state of its own (<see cref="NodeLook.when"/>) in step with that state, asked each frame it is drawn:
/// one comparison, and the pictures laid again only when it changed.</summary>
public static class LookStates
{
    public static void Follow(VehiclePawn vehicle, ref bool shown, bool now)
    {
        if (shown == now) return;
        shown = now;
        vehicle.GetComp<CompPhobosNodeLooks>()?.Refresh();
    }
}
