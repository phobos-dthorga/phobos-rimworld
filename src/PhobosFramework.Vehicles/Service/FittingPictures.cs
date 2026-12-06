using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Vehicles.Rules;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>Where a fitting's picture sits on some vehicles.</summary>
public class FittingPicturePlace
{
    /// <summary>The vehicles, by defName: plain names, so one that is not installed is passed over.</summary>
    public List<string> vehicles = new();
    /// <summary>In cells from the vehicle's middle as it faces north: to its right, and toward its front. <b>Keep the first at 0 where you can</b>: many
    /// vehicles face west by the mirror image of facing east, which puts what is on one side on the other.</summary>
    public Vector2 at;
    /// <summary>How large the picture is drawn on these vehicles, times its own drawSize (Framework 0.494.0: the early-warning dome on a big
    /// transport and a smaller one). 1: as written.</summary>
    public float scale = 1f;
}

/// <summary>A fitting's picture while a state of it holds (Framework 0.494.0: a radar's mast raised at a halt), shown in place of its own.</summary>
public class FittingStateLook
{
    /// <summary>The state, as a comp of the vehicle reports it (<see cref="IVehicleLookSwitch"/>).</summary>
    public string when = "";
    public GraphicDataOverlay? look;
}

/// <summary>
/// On a <see cref="PhobosVehicleFittingDef"/>: one small picture, seen from above, drawn on any vehicle while the fitting is on it (Framework 0.418.0; the
/// shared rule that what an upgrade adds is drawn once fitted). It turns with the vehicle. A design that has a look of its own for the fitting
/// (<see cref="CompProperties_PhobosNodeLooks"/>) keeps that one. For a picture as large as the vehicle, or one for each facing, use that comp instead.
/// </summary>
public class PhobosFittingPictureExtension : DefModExtension
{
    /// <summary>The picture: its <c>graphicData</c> names a <c>Vehicles.Graphic_Vehicle</c> with one texture, its size in cells and its layer.</summary>
    public GraphicDataOverlay? look;
    /// <summary>Where it sits. A vehicle nobody placed it on has it on its middle line (<see cref="FittingPictureRule.DefaultFront"/>).</summary>
    public List<FittingPicturePlace> places = new();
    /// <summary>Another fitting whose places this one's picture takes too, on the vehicles it names none for itself (Framework 0.436.0): two that go on one mount.</summary>
    public PhobosVehicleFittingDef? placesOf;
    /// <summary>Pictures shown in place of <see cref="look"/> while a state holds, the first that holds winning (Framework 0.494.0), drawn at the same
    /// place and scale.</summary>
    public List<FittingStateLook> states = new();

    /// <summary>Where it sits on a vehicle somebody placed it on, or null.</summary>
    public Vector2? PlaceOn(string vehicle) => PlaceFor(vehicle)?.at;

    /// <summary>How large it is drawn on this vehicle, times its drawSize.</summary>
    public float ScaleOn(string vehicle) => PlaceFor(vehicle)?.scale ?? 1f;

    FittingPicturePlace? PlaceFor(string vehicle) =>
        places.FirstOrDefault(place => place.vehicles.Contains(vehicle))
            ?? placesOf?.GetModExtension<PhobosFittingPictureExtension>()?.places.FirstOrDefault(place => place.vehicles.Contains(vehicle));

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (look?.graphicData == null) yield return "PhobosFittingPictureExtension needs a look with a graphicData";
        if (placesOf != null && placesOf.GetModExtension<PhobosFittingPictureExtension>() == null) yield return $"PhobosFittingPictureExtension: placesOf {placesOf.defName} has no picture of its own";
        foreach (string name in places.SelectMany(p => p.vehicles).GroupBy(name => name).Where(g => g.Count() > 1).Select(g => g.Key))
            yield return $"PhobosFittingPictureExtension places {name} more than once";
        if (places.Any(p => p.scale <= 0f)) yield return "PhobosFittingPictureExtension: a place's scale must be above 0";
        if (states.Any(s => s.when.Length == 0 || s.look?.graphicData == null)) yield return "PhobosFittingPictureExtension: each state look needs a when and a look with a graphicData";
    }
}

/// <summary>Gives each design the pictures of the fittings it can take, as slots of its <see cref="CompPhobosNodeLooks"/>, once at start-up.</summary>
public static class FittingPictures
{
    static List<(PhobosVehicleFittingDef Def, PhobosFittingPictureExtension Picture)>? pictured;

    internal static void Apply(VehicleDef def, CompProperties_PhobosVehicleSystems props)
    {
        if (pictured == null)
        {
            pictured = new List<(PhobosVehicleFittingDef, PhobosFittingPictureExtension)>();
            foreach (PhobosVehicleFittingDef fitting in DefDatabase<PhobosVehicleFittingDef>.AllDefsListForReading)
                if (fitting.GetModExtension<PhobosFittingPictureExtension>() is { look.graphicData: not null } picture) pictured.Add((fitting, picture));
        }
        foreach ((PhobosVehicleFittingDef fitting, PhobosFittingPictureExtension picture) in pictured)
        {
            if (!fitting.roles.Any(role => props.roleKeys.ContainsKey(role))) continue;
            CompProperties_PhobosNodeLooks? looks = def.comps.OfType<CompProperties_PhobosNodeLooks>().FirstOrDefault();
            if (looks == null) def.comps.Add(looks = new CompProperties_PhobosNodeLooks());
            if (looks.slots.Any(slot => slot.looks.Any(look => look.fitting == fitting))) continue;
            var slot = new NodeLookSlot { key = fitting.defName, ofFitting = true };
            foreach (FittingStateLook state in picture.states) slot.looks.Add(new NodeLook { when = state.when, look = Placed(def, picture, state.look!) });
            slot.looks.Add(new NodeLook { fitting = fitting, look = Placed(def, picture, picture.look!) });
            looks.slots.Add(slot);
        }
    }

    static GraphicDataOverlay Placed(VehicleDef def, PhobosFittingPictureExtension picture, GraphicDataOverlay look)
    {
        Vector2 at = picture.PlaceOn(def.defName)
            ?? new Vector2(0f, FittingPictureRule.DefaultFront(def.size.z, def.comps.Any(comp => comp is CompProperties_VehicleTurrets { turrets.Count: > 0 })));
        var data = new GraphicDataRGB();
        data.CopyFrom(look.graphicData);
        float scale = picture.ScaleOn(def.defName);
        if (scale != 1f) data.drawSize *= scale;
        // A design may draw its body off its middle (a locomotive on its rails); what sits on it goes with it.
        Vector3 Offset(int facing)
        {
            (float x, float z) = FittingPictureRule.Turned(at.x, at.y, facing);
            Vector3 body = def.graphicData.DrawOffsetForRot(new Rot4(facing));
            return new Vector3(x + body.x, 0f, z + body.z);
        }
        data.drawOffset = Offset(0);
        data.drawOffsetNorth = Offset(0);
        data.drawOffsetEast = Offset(1);
        data.drawOffsetSouth = Offset(2);
        data.drawOffsetWest = Offset(3);
        // Vehicle Framework adds the layer's height to the offsets it noted when the data was loaded: note these.
        data.PostLoad();
        data.RecacheLayerOffsets();
        return new GraphicDataOverlay { graphicData = data, rotation = look.rotation, renderUI = look.renderUI };
    }
}
