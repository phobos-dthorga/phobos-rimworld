using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Upgrades;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A small beam clamped to an antenna's mast (Radio 0.187.0; docs/development/radio-upgrades-review.md, RU2): what it does once the upgrade that sets
/// <see cref="RadioUpgrades.LinkBeamDbi"/> is fitted. A five-element beam for 2 m on a 1.5 m boom: DK7ZB's own design has 8.48 dBd (10.6 dBi), half its power
/// 51 degrees wide and 24 dB less behind.
/// </summary>
public class CompProperties_LinkBeam : CompProperties
{
    public float halfPowerWidthDegrees = 51f;
    public float frontToBackDb = 24f;
    /// <summary>Its pictures, one for each sixteenth of a turn from north by east, named 00 to 15 in this folder; each as wide as it is high, in cells.</summary>
    [NoTranslate] public string texFolder = "Phobos/Radio/Things/MastLinkBeam/";
    public float drawCells = 2f;
    /// <summary>How high over the cell's centre it is clamped, in cells, on the mast as built and with a taller one.</summary>
    public float heightCells = 1.5f, raisedHeightCells = 3f;

    public CompProperties_LinkBeam() => compClass = typeof(CompLinkBeam);
}

/// <summary>
/// The link beam: aimed once, by the player, at one far place, and there it stays. Along that way the antenna hears and is heard by whichever of the two is better;
/// every other way it is as it was [simplification: real ones are switched or joined, and cost a little]. It works the antenna's own bands from VHF up, with one
/// gain on each [simplification], and not those an aviation or marine antenna of its own brings.
/// <para>Cost: one bearing when a link between tiles is weighed; its picture is in the map's mesh.</para>
/// </summary>
public class CompLinkBeam : ThingComp, IPhobosUpgradePicture
{
    const int Pictures = 16;

    PlanetTile target = PlanetTile.Invalid;
    float gain = -1f;

    public CompProperties_LinkBeam Props => (CompProperties_LinkBeam)props;

    /// <summary>Its gain, in dBi; 0 while none is fitted. Read again when an upgrade changes.</summary>
    float Gain => gain >= 0f ? gain : gain = RadioUpgrades.Figure(parent, RadioUpgrades.LinkBeamDbi, 0f);

    /// <summary>The bearing it is aimed along, in degrees clockwise from north, or null: not aimed, or its place is on another layer or this very tile (a mast moved
    /// to another home keeps its place, and so turns).</summary>
    float? Bearing => parent.Spawned && Refusal(target) == null ? SpacePath.Heading(parent.Map.Tile, target) : null;

    /// <summary>What soot on it costs, in dB: as on the antenna it is clamped under (Radio 0.634.0).</summary>
    float Soot => parent.GetComp<CompAntenna>()?.SootDb ?? 0f;

    /// <summary>Whether it is fitted and aimed.</summary>
    public bool Works => Gain > 0f && Bearing != null;

    /// <summary>What the antenna and the beam together gain toward a bearing on a band, where the antenna alone gains <paramref name="plain"/>.</summary>
    public float GainToward(BandDef band, double bearing, float plain, float tunedDb) =>
        band.path == BandPath.Hf || !band.upgradeFigure.NullOrEmpty() || Bearing is not { } aimed ? plain
            : Math.Max(plain, (float)BeamRule.GainDbi(Gain + tunedDb - Soot, aimed, bearing, Props.halfPowerWidthDegrees, Props.frontToBackDb));

    internal void NoteUse(BandDef band, double? toward, float plain)
    {
        if (toward is not { } bearing) return;
        float more = GainToward(band, bearing, plain, 0f) - plain;
        if (more > 0.5f && Seen.Wants("radio.link-beam", parent))
            Seen.Note("radio.link-beam", parent, band.label, null, new[] { new KeyValuePair<string, double>("moreDb", more) });
    }

    public override void ReceiveCompSignal(string signal)
    {
        if (signal == CompPhobosBuildingUpgrades.ChangedSignal) gain = -1f;
    }

    // ---- Aiming ----

    void Aim(PlanetTile tile)
    {
        target = tile;
        RadioUpgrades.Notice(parent, CompPhobosBuildingUpgrades.ChangedSignal);
        parent.DirtyMapMesh(parent.Map);
        Messages.Message("PhobosRadioBeam_Aimed".Translate(parent.LabelShort.Named("ANTENNA"), PlaceName(tile).Named("PLACE")), parent, MessageTypeDefOf.SilentInput, historical: false);
    }

    /// <summary>Why a tile cannot be aimed at, or null.</summary>
    string? Refusal(PlanetTile tile) => !tile.Valid || tile == parent.Map.Tile ? "PhobosRadioBeam_RefusedHere"
        : !SpacePath.Pairs(parent.Map.Tile, tile) ? "PhobosRadioBeam_RefusedLayer" : null;

    static string PlaceName(PlanetTile tile) =>
        Find.WorldObjects.ObjectsAt(tile).OrderByDescending(place => place.Faction is { IsPlayer: true }).FirstOrDefault()?.LabelCap ?? "PhobosRadioBeam_OpenCountry".Translate().Resolve();

    string LabelAt(PlanetTile tile) =>
        "PhobosRadioBeam_PlaceKm".Translate(PlaceName(tile).Named("PLACE"), WorldDistance.Text(WorldDistance.Km(parent.Map.Tile, tile)).Named("KM")).Resolve();

    bool Picked(GlobalTargetInfo picked)
    {
        if (Refusal(picked.Tile) is { } why)
        {
            Messages.Message(why.Translate(), MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        Aim(picked.Tile);
        return true;
    }

    /// <summary>The colony's own places, nearest first, after any place on the map.</summary>
    List<FloatMenuOption> Places()
    {
        PlanetTile here = parent.Map.Tile;
        var options = new List<FloatMenuOption>
        {
            new("PhobosRadioBeam_OnTheMap".Translate(), () =>
            {
                CameraJumper.TryJump(new GlobalTargetInfo(here));
                Find.WorldTargeter.BeginTargeting(Picked, canTargetTiles: true,
                    extraLabelGetter: at => at.Tile.Valid ? Refusal(at.Tile)?.Translate() ?? (TaggedString)LabelAt(at.Tile) : TaggedString.Empty);
            }),
        };
        foreach (WorldObject place in Backbone.Places().Where(place => Refusal(place.Tile) == null).OrderBy(place => WorldDistance.Km(here, place.Tile)))
            options.Add(new FloatMenuOption(LabelAt(place.Tile), () => Aim(place.Tile)));
        return options;
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (!parent.Spawned || parent.Faction is not { IsPlayer: true } || Gain <= 0f) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosRadioBeam_Gizmo".Translate(),
            defaultDesc = "PhobosRadioBeam_GizmoDesc".Translate(),
            icon = KitIcons.Get(Props.texFolder + "02"),
            action = () => Find.WindowStack.Add(new FloatMenu(Places())),
        };
    }

    public override string? CompInspectStringExtra()
    {
        if (!parent.Spawned || Gain <= 0f) return null;
        return Bearing is { } bearing
            ? "PhobosRadioBeam_Inspect".Translate(PlaceName(target).Named("PLACE"), RadarWarning.CompassOf(bearing).Named("DIRECTION")).Resolve()
            : "PhobosRadioBeam_InspectNone".Translate().Resolve();
    }

    // ---- Its picture ----

    /// <summary>The picture for where it points, north-east until it is aimed, and where it stands from the cell's centre.</summary>
    (Material Picture, Vector3 Offset) Look(UpgradeView view)
    {
        int sixteenth = Mathf.RoundToInt(Mathf.Repeat(Bearing ?? 45f, 360f) / (360f / Pictures)) % Pictures;
        float own = parent.GetComp<CompAntenna>().Props.heightMetres;
        float high = view.Figure(RadioUpgrades.HeightMetres, own) > own ? Props.raisedHeightCells : Props.heightCells;
        // Pointing away from the player it goes behind the mast, else before it.
        bool behind = sixteenth is 0 or 1 or 15;
        return (MaterialPool.MatFrom(Props.texFolder + sixteenth.ToString("00"), ShaderDatabase.Cutout), new Vector3(0f, behind ? -0.01f : 0.05f, high));
    }

    public override void PostPrintOnto(SectionLayer layer)
    {
        base.PostPrintOnto(layer);
        if (Gain <= 0f) return;
        (Material picture, Vector3 offset) = Look(UpgradeView.Now(parent));
        Printer_Plane.PrintPlane(layer, parent.DrawPos + offset, new Vector2(Props.drawCells, Props.drawCells), picture);
    }

    public bool AddPieces(UpgradeView view, List<UpgradePiece> pieces)
    {
        if (view.Figure(RadioUpgrades.LinkBeamDbi, 0f) <= 0f) return false;
        (Material picture, Vector3 offset) = Look(view);
        pieces.Add(new UpgradePiece(picture.mainTexture, new Vector2(offset.x, offset.z), new Vector2(Props.drawCells, Props.drawCells), 0f, Color.white));
        return false;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref target, "PhobosLinkBeam_Target", PlanetTile.Invalid);
    }
}
