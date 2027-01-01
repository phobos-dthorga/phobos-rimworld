using Phobos.Framework.Buildings;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Effects;
using Phobos.Framework.Upgrades;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>What a part of a head is: a round plate across the way it looks, or a straight part between two places of it.</summary>
public enum SkyPartKind { Disc, Rod }

/// <summary>
/// One part of a head drawn as a solid thing (Radio 0.172.0; docs/development/radio-orbit-gear.md, SG9 and SG11). Its places are the head's own: to its right, up
/// it and ahead of it, in cells, from where it turns.
/// </summary>
public class SkyPart
{
    /// <summary>The upgrades that must all be fitted for it to show (Radio 0.412.0: the dish's X-band feed), as an upgrade look's are; none: always.</summary>
    public List<PhobosBuildingUpgradeDef> with = new();
    /// <summary>The upgrades that must not be fitted, where another part takes its place with them.</summary>
    public List<PhobosBuildingUpgradeDef> without = new();

    /// <summary>Whether it shows with the building's upgrades as they are, or would be.</summary>
    public bool Shows(UpgradeView view) => with.All(view.Has) && !without.Any(view.Has);
    public SkyPartKind kind = SkyPartKind.Rod;
    public string texPath = "";
    /// <summary>Other pictures of the same part (Radio 0.417.0; the owner's pick of 12 Dec 2026, "Tries #1 &lt;-&gt; #3, for many different variants"):
    /// each building shows one of these or <see cref="texPath"/>, the same one always, by its id. None: always <see cref="texPath"/>.</summary>
    public List<string> variants = new();
    /// <summary>A disc's picture from behind; none shows the same from both sides.</summary>
    public string? backTexPath;
    /// <summary>How wide its picture is drawn, in cells: a disc's across, a rod's from side to side.</summary>
    public float width = 0.1f;
    /// <summary>A disc's middle.</summary>
    public Vector3 at = Vector3.zero;
    /// <summary>A disc that is hidden when the head is seen from behind.</summary>
    public bool frontOnly;
    /// <summary>A rod's ends. Its picture's top is at the second.</summary>
    public Vector3 from = Vector3.zero, to = Vector3.zero;
    /// <summary>The least share of its length a rod is drawn at, for one seen end-on.</summary>
    public float shortest;

    Material? front, back;
    Material?[]? others;

    /// <summary>Its picture, from either side, for the building with this id (which of its variants it shows).</summary>
    public Material Picture(bool behind, int buildingId)
    {
        if (behind && backTexPath != null) return back ??= MaterialPool.MatFrom(backTexPath, ShaderDatabase.Cutout);
        int pick = variants.Count == 0 ? 0 : (buildingId & int.MaxValue) % (variants.Count + 1);
        if (pick == 0) return front ??= MaterialPool.MatFrom(texPath, ShaderDatabase.Cutout);
        others ??= new Material?[variants.Count];
        return others[pick - 1] ??= MaterialPool.MatFrom(variants[pick - 1], ShaderDatabase.Cutout);
    }
}

/// <summary>
/// A mount that turns and tilts an antenna across the sky (Radio 0.155.0; docs/development/radio-orbit-gear.md, SG2). The antenna comp beside it says what it
/// hears (<see cref="CompProperties_Antenna.skyGainDbi"/>); this says what it follows and draws it. Paces and sizes authored.
/// </summary>
public class CompProperties_SkyMount : CompProperties
{
    /// <summary>The turning head's picture, pointing up the canvas, its mount at the middle; none draws nothing.</summary>
    public string? headTexPath;
    public Vector2 headDrawSize = new(2f, 2f);
    /// <summary>Where the head turns, from the building's centre, in cells.</summary>
    public Vector3 headOffset = Vector3.zero;
    /// <summary>How fast it turns and tilts, in degrees a tick, for looks: a link takes it as pointed.</summary>
    public float degreesPerTick = 0.4f;
    /// <summary>The head as a solid thing of discs and rods (Radio 0.172.0), in place of <see cref="headTexPath"/>.</summary>
    public List<SkyPart> parts = new();
    /// <summary>It is built for bounces: it follows what the best open one comes off, and satellites only between them (Radio 0.172.0).</summary>
    public bool followsBounces;

    bool? changes;
    /// <summary>Whether a part of its head comes and goes with an upgrade (Radio 0.412.0); worked out once.</summary>
    public bool Changes => changes ??= parts.Any(part => part.with.Count > 0 || part.without.Count > 0);

    public CompProperties_SkyMount() => compClass = typeof(CompSkyMount);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (parts.Exists(part => part.texPath.NullOrEmpty())) yield return $"{parentDef.defName}: a part of a sky mount's head has no texPath";
        if (parts.Exists(part => part.width <= 0f)) yield return $"{parentDef.defName}: a part of a sky mount's head has no width";
    }
}

/// <summary>What a mount follows: something in orbit, how high, whether it stands still in the sky, whether it is up now, and, where a bounce comes off it, whom
/// the bounce reaches.</summary>
public sealed record SkyTarget(WorldObject Object, string Label, double HeightMetres, bool Still, bool Up, int RisesInTicks, string? BounceTo = null);

/// <summary>
/// The turning mount of a tracking beam: it follows the satellite that passes over, the one with this home's mail first, then rests on a geostationary one, or
/// waits where the next one rises. Without power it stays as it is, and its antenna hears only what its sides do.
/// <para>A link to any satellite takes the beam as pointed at it [simplification]: a real one serves one satellite at a time.</para>
/// <para>Cost: what to follow, once a rare tick for a map and a kind of mount; the aim's few sines and one mesh a frame, only while it is on screen. A head of
/// parts is one mesh and a few sums for each (seven for the dish, eight for the bounce array).</para>
/// </summary>
public class CompSkyMount : ThingComp, IPhobosUpgradePicture
{
    /// <summary>How high above the horizon it waits for a satellite to rise, in degrees.</summary>
    const float WaitingDegrees = 5f;
    /// <summary>How far each part of a head lies above the one behind it: far less than the game's own layers are apart.</summary>
    const float PartStep = 0.004f;

    CompPowerTrader? power;
    ISkyAim? aim;
    Material? headMat;
    readonly TurningPart bearing = new(), elevation = new();

    public CompProperties_SkyMount Props => (CompProperties_SkyMount)props;

    /// <summary>Whether it can turn: it has power, or needs none.</summary>
    public bool HasPower => (power ??= parent.GetComp<CompPowerTrader>()) is not { PowerOn: false };

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
    }

    /// <summary>Its antenna is heard by the net again at once when its power comes or goes.</summary>
    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        if (parent.Spawned && signal is CompPowerTrader.PowerTurnedOnSignal or CompPowerTrader.PowerTurnedOffSignal) RadioNet.For(parent.Map).MarkDirty();
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (!parent.Spawned || !HasPower || SkyMounts.Target(this) is not { Up: true } target) return;
        string kind = target.BounceTo != null ? "bounce" : target.Still ? "geostationary" : "passing";
        if (!Seen.Wants("radio.sky-mount", parent, kind)) return;
        (float at, float high) = SkyMounts.AimAt(parent.Map.Tile, target);
        Seen.Note("radio.sky-mount", parent, target.Label, kind,
            new[] { new KeyValuePair<string, double>("bearing", at), new KeyValuePair<string, double>("elevation", high) });
    }

    public override void PostDraw()
    {
        base.PostDraw();
        if (Props.parts.Count > 0)
        {
            DrawParts();
            return;
        }
        if (Props.headTexPath.NullOrEmpty()) return;
        headMat ??= MaterialPool.MatFrom(Props.headTexPath, ShaderDatabase.Cutout);
        (float at, float high) = Turn();
        (double onScreen, double length) = SkyAim.OnScreen(at, high);
        // The head stands where the picture has it, turned with the building (Radio 0.507.1); where it points is the sky's.
        Vector3 pos = parent.DrawPos + BuildingFacing.Place(parent, Props.headOffset);
        pos.y = AltitudeLayer.BuildingOnTop.AltitudeFor();
        // Never drawn so short that it cannot be seen.
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, Quaternion.AngleAxis((float)onScreen, Vector3.up),
            new Vector3(Props.headDrawSize.x, 1f, Props.headDrawSize.y * Mathf.Max(0.35f, (float)length))), headMat, 0);
    }

    /// <summary>
    /// Its head for the upgrades' window (Radio 0.412.0), looking straight up as a mount at rest does, with the parts the upgrades shown would give: so
    /// a part an upgrade adds to the head, such as the dish's X-band feed, is seen before it is paid for. The stand is drawn too.
    /// </summary>
    public bool AddPieces(UpgradeView view, List<UpgradePiece> pieces)
    {
        if (Props.parts.Count == 0) return false;
        var head = new SkySolid(0f, 90f);
        var shown = new List<(SkyPlate Plate, SkyPart Part)>();
        foreach (SkyPart part in Props.parts)
        {
            if (!part.Shows(view)) continue;
            SkyPlate plate = part.kind == SkyPartKind.Disc ? head.Disc(part.at.x, part.at.y, part.at.z, part.width)
                : head.Rod(part.from.x, part.from.y, part.from.z, part.to.x, part.to.y, part.to.z, part.width, part.shortest);
            int place = shown.Count;
            while (place > 0 && shown[place - 1].Plate.Near > plate.Near) place--;
            shown.Insert(place, (plate, part));
        }
        foreach ((SkyPlate plate, SkyPart part) in shown)
        {
            bool behind = part.kind == SkyPartKind.Disc && plate.Area > 0;
            if (behind && part.frontOnly) continue;
            var size = new Vector2((float)System.Math.Sqrt(plate.RightX * plate.RightX + plate.RightY * plate.RightY),
                (float)System.Math.Sqrt(plate.TopX * plate.TopX + plate.TopY * plate.TopY));
            float angle = (float)(System.Math.Atan2(plate.RightY, plate.RightX) * 180.0 / System.Math.PI);
            pieces.Add(new UpgradePiece(part.Picture(behind, parent.thingIDNumber).mainTexture,
                new Vector2(Props.headOffset.x + (float)plate.X, Props.headOffset.z + (float)plate.Y), size, angle, Color.white));
        }
        return false;
    }

    /// <summary>One frame's parts, the farthest first. Shared, as drawing is on one thread.</summary>
    static readonly List<(SkyPlate Plate, Material Picture, bool Turned)> drawn = new();

    /// <summary>Its head's parts as they show from here, the nearer over the farther.</summary>
    void DrawParts()
    {
        (float at, float high) = Turn();
        var head = new SkySolid(at, high);
        drawn.Clear();
        // Radio 0.412.0: a part that comes and goes with an upgrade is asked of the upgrades as they are; a head with none asks nothing.
        UpgradeView view = Props.Changes ? UpgradeView.Now(parent) : default;
        foreach (SkyPart part in Props.parts)
        {
            if (Props.Changes && !part.Shows(view)) continue;
            // Test row 2341: a part an upgrade put on the head is drawn.
            if (part.with.Count > 0 && Seen.Wants("radio.sky-part-upgrade", parent, part.texPath)) Seen.Note("radio.sky-part-upgrade", parent, part.texPath);
            // Radio 0.417.0: which look of a part with variants this building shows (row 2355).
            if (part.variants.Count > 0 && Seen.Wants("radio.sky-part-variant", parent, part.texPath)) Seen.Note("radio.sky-part-variant", parent, part.Picture(false, parent.thingIDNumber).mainTexture?.name ?? "");
            SkyPlate plate = part.kind == SkyPartKind.Disc ? head.Disc(part.at.x, part.at.y, part.at.z, part.width)
                : head.Rod(part.from.x, part.from.y, part.from.z, part.to.x, part.to.y, part.to.z, part.width, part.shortest);
            bool behind = part.kind == SkyPartKind.Disc && plate.Area > 0;
            if (behind && part.frontOnly) continue;
            int place = drawn.Count;
            while (place > 0 && drawn[place - 1].Plate.Near > plate.Near) place--;
            // A picture seen from its front would be a mirror image as the head's own sides run, so its right is turned round.
            drawn.Insert(place, (plate, part.Picture(behind, parent.thingIDNumber), plate.Area < 0));
        }
        Vector3 middle = parent.DrawPos + BuildingFacing.Place(parent, Props.headOffset);
        float height = AltitudeLayer.BuildingOnTop.AltitudeFor();
        for (int i = 0; i < drawn.Count; i++)
        {
            (SkyPlate plate, Material picture, bool turned) = drawn[i];
            float right = turned ? -1f : 1f;
            var matrix = Matrix4x4.identity;
            matrix.SetColumn(0, new Vector4((float)plate.RightX * right, 0f, (float)plate.RightY * right, 0f));
            matrix.SetColumn(2, new Vector4((float)plate.TopX, 0f, (float)plate.TopY, 0f));
            matrix.SetColumn(3, new Vector4(middle.x + (float)plate.X, height + i * PartStep, middle.z + (float)plate.Y, 1f));
            Graphics.DrawMesh(MeshPool.plane10, matrix, picture, 0);
        }
    }

    /// <summary>Where it points as drawn now: turned and tilted toward what it follows, its bearing and its height in degrees.</summary>
    (float Bearing, float Elevation) Turn()
    {
        // Radio 0.193.0: a huge telescope looks where its work is.
        if (HasPower && (aim ??= parent.GetComp<CompTelescope>()) is { Aim: var looks })
            return (bearing.Follow(parent, looks.Bearing, Props.degreesPerTick), elevation.Follow(parent, looks.Elevation, Props.degreesPerTick));
        // One that never had anything to follow rests where its own number says, so a row of them does not stand in step.
        if (!HasPower || SkyMounts.Target(this) is not { } target) return (bearing.Rest(parent.thingIDNumber * 37f), elevation.Rest(WaitingDegrees));
        (float at, float high) = target.Up ? SkyMounts.AimAt(parent.Map.Tile, target) : (SkyMounts.RisesAt(parent.Map.Tile, target), WaitingDegrees);
        (float Bearing, float Elevation) drawn = (bearing.Follow(parent, at, Props.degreesPerTick), elevation.Follow(parent, high, Props.degreesPerTick));
        // Test row 1209: how high the beam is drawn pointing once it has turned to a ship overhead, which it follows only with no satellite up.
        if (target.Object == parent.Map.Parent && target.BounceTo == null && Mathf.Abs(drawn.Elevation - high) < 0.5f && Seen.Wants("radio.sky-mount-ship", parent))
            Seen.Note("radio.sky-mount-ship", parent, target.Label, null, new[] { new KeyValuePair<string, double>("elevation", drawn.Elevation) });
        return drawn;
    }

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned || parent.Faction is not { IsPlayer: true } || !HasPower || parent.GetComp<CompTelescope>() != null) return string.Empty;
        if (SkyMounts.Target(this) is not { } target)
            return (Props.followsBounces ? "PhobosRadioSky_NoBounce" : "PhobosRadioSky_NothingPasses").Translate().Resolve();
        NamedArgument call = target.Label.Named("CALL");
        if (!target.Up) return "PhobosRadioSky_Waiting".Translate(call, target.RisesInTicks.ToStringTicksToPeriod().Named("TIME")).Resolve();
        (float at, float high) = SkyMounts.AimAt(parent.Map.Tile, target);
        NamedArgument direction = RadarWarning.CompassOf(at).Named("DIRECTION"), degrees = high.ToString("0").Named("DEGREES");
        if (target.BounceTo is { } far) return "PhobosRadioSky_BouncesOff".Translate(call, direction, degrees, far.Named("PLACE")).Resolve();
        return (target.Still ? "PhobosRadioSky_RestsOn" : "PhobosRadioSky_Follows").Translate(call, direction, degrees).Resolve();
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Spawned && parent.Faction is { IsPlayer: true }) yield return UI.Window_SatellitePasses.Button();
    }
}
