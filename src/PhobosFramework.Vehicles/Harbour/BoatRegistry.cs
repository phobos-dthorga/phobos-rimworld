using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Identity;
using RimWorld;
using RimWorld.Planet;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Where a boat's name and port are lettered, per facing, in cells from her middle (working boats WB58; Framework 0.590.0). The stern box is used
/// facing north and south (her stern across the bottom or top of the picture), the side box facing east and west and on the diagonals (low on her
/// hull towards the stern). A box of zero width letters nothing that way. Without this extension a boat takes the defaults from her drawn size
/// [A]; a boat whose art has a better place, or none, says so here. Other authors' art is never changed: the lettering is laid over it.
/// </summary>
public class PhobosSternLetteringExtension : DefModExtension
{
    /// <summary>Facing north, the middle of the lettering; facing south the same place turned round. Null: three-quarters of the way aft.</summary>
    public Vector2? stern;
    /// <summary>The box it is fitted into, width and height in cells. Null: half her beam wide, a fourteenth of her length high.</summary>
    public Vector2? sternBox;
    /// <summary>Facing south, if her picture is not the north one turned round: the middle of the lettering. Null: the stern place turned round.</summary>
    public Vector2? southStern;
    public Vector2? southSternBox;
    /// <summary>Facing east, the middle of the lettering; facing west the same place mirrored. Null: aft and low on her side.</summary>
    public Vector2? side;
    public Vector2? sideBox;
}

/// <summary>Her name and port painted once and drawn on her: <see cref="CompPhobosRegistry"/>'s props.</summary>
public class CompProperties_PhobosRegistry : CompProperties
{
    public CompProperties_PhobosRegistry() => compClass = typeof(CompPhobosRegistry);
}

/// <summary>
/// A boat's port of registry and the lettering on her stern (working boats WB58; Framework 0.590.0; docs/development/working-boats.md). The colony's
/// boat is registered at the first colony she is at, and again at another's harbour board (<see cref="BoatRegistry"/>); another side's boat is out
/// of her faction's home, read and never saved. Her name is Vehicle Framework's own, given with its rename button. Once she has a name, her name and
/// port are painted into a small picture once, kept until either changes, and drawn over her each frame: no text is drawn per frame.
/// Saves two fields: the port's world object and its name as written then, for a colony since abandoned.
/// </summary>
public sealed class CompPhobosRegistry : ThingComp
{
    /// <summary>The port's world object ID, or -1 while she has none; and its name when she was registered.</summary>
    int portId = -1;
    string portName = "";
    /// <summary>The post she was moored at when the harbourmaster's ledger last looked, or -1 (WB59): saved, so a loaded game writes no entry again.</summary>
    int mooredAt = -1;

    // Derived, never saved.
    MapParent? portPlace;
    bool portLooked;
    string? otherPort;
    Faction? otherPortOf;
    Texture2D? picture;
    Material? material;
    Name? paintedName;
    string? paintedPort;
    bool painted;

    VehiclePawn Boat => (VehiclePawn)parent;

    public bool Registered => portId >= 0;

    /// <summary>The post she was moored at at the ledger's last look; only <see cref="GameComponent_PhobosHarbourLedger"/> sets it.</summary>
    public int MooredAt { get => mooredAt; internal set => mooredAt = value; }

    /// <summary>
    /// Her port's name now: the place's own name while it stands, else the name it had. For another side's boat, the town that sent her when one did
    /// (a caller, WB48), else one of her faction's towns.
    /// </summary>
    public string? Port
    {
        get
        {
            if (parent.Faction != Faction.OfPlayer && !Registered) return OtherPort();
            if (!Registered) return null;
            return PortPlace is { } place ? place.Label : portName;
        }
    }

    /// <summary>Her port's world object while it stands, else null: the colony she is registered at, or the town that sent a caller (WB48).</summary>
    public MapParent? PortPlace
    {
        get
        {
            if (!Registered) return null;
            if (!portLooked)
            {
                portLooked = true;
                portPlace = Find.WorldObjects.AllWorldObjects.OfType<MapParent>().FirstOrDefault(o => o.ID == portId);
            }
            return portPlace is { Destroyed: false } place ? place : null;
        }
    }

    /// <summary>Whether this place is her port.</summary>
    public bool RegisteredAt(MapParent place) => portId == place.ID;

    string? OtherPort()
    {
        Faction? faction = parent.Faction;
        if (faction == null) return null;
        if (otherPortOf != faction)
        {
            otherPortOf = faction;
            otherPort = Find.WorldObjects.SettlementAt(IdentityCardWorker.HomeOf(Boat, ours: false))?.Label;
        }
        return otherPort;
    }

    /// <summary>Sets her port: only through <see cref="BoatRegistry"/>.</summary>
    internal void SetPort(MapParent place)
    {
        portId = place.ID;
        portName = place.Label;
        portPlace = place;
        portLooked = true;
        painted = false;
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        // The first colony she is at is her port: built there, bought there, or come home. Only a field is set here; nothing is spawned.
        if (!Registered && parent.Faction == Faction.OfPlayer && parent.Map is { IsPlayerHome: true } map) BoatRegistry.Register(Boat, map.Parent, first: true);
        painted = false;
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        Lettering.Release(ref picture, ref material);
        painted = false;
        // She has left the map, so she is no longer at any berth there; the ledger's next look on another map starts afresh.
        mooredAt = -1;
        base.PostDeSpawn(map, mode);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref portId, "phobosPortId", -1);
        Scribe_Values.Look(ref portName, "phobosPortName", "");
        Scribe_Values.Look(ref mooredAt, "phobosMooredAt", -1);
        portName ??= "";
    }

    /// <summary>Paints her lettering again when her name or her port's name has changed (a reference check each frame), then draws the kept picture.</summary>
    public override void PostDraw()
    {
        base.PostDraw();
        Name? name = Boat.Name;
        string? port = Port;
        if (!painted || !ReferenceEquals(name, paintedName) || !ReferenceEquals(port, paintedPort)) Paint(name, port);
        if (material == null || picture == null) return;
        if (BoatLettering.Place(Boat, picture.width, picture.height) is not { } place) return;
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(place.at, Quaternion.AngleAxis(place.angle, Vector3.up), new Vector3(place.size.x, 1f, place.size.y)), material, 0);
    }

    void Paint(Name? name, string? port)
    {
        painted = true;
        paintedName = name;
        paintedPort = port;
        Lettering.Release(ref picture, ref material);
        // A boat with no name of her own carries no lettering; her port alone on a stern would read as her name.
        if (name == null) return;
        string shown = name.ToStringShort;
        picture = Lettering.Paint(new[] { shown, port }, BoatLettering.Ink(Boat));
        if (picture == null) return;
        material = Lettering.Material(picture);
        string side = parent.Faction == Faction.OfPlayer ? "ours" : "other";
        if (Seen.Wants("vehicles.boat-name.lettered", parent, side))
            Seen.Note("vehicles.boat-name.lettered", parent, shown + (port != null ? ", " + port : ""), side);
    }

    /// <summary>A boat of the colony lost goes into the harbourmaster's ledger (WB59).</summary>
    public override void Notify_Killed(Map prevMap, DamageInfo? dinfo = null)
    {
        base.Notify_Killed(prevMap, dinfo);
        if (parent.Faction == Faction.OfPlayer) HarbourLedger.BoatLost(Boat, prevMap?.Tile ?? parent.Tile);
    }

    public override string CompInspectStringExtra()
    {
        string? port = Port;
        if (port != null) return "PhobosHarbour_PortLine".Translate(port.Named("PORT")).Resolve();
        return parent.Faction == Faction.OfPlayer ? "PhobosHarbour_NoPortYet".Translate().Resolve() : "";
    }
}

/// <summary>Where and in what colour a boat's lettering is drawn (WB58). Presentation only.</summary>
public static class BoatLettering
{
    /// <summary>How far above her body the lettering is drawn, so it lies on her and under nothing drawn over her [A].</summary>
    const float Lift = 0.02f;

    /// <summary>Her second paint colour, as the pattern gives it: lettering in her own colours, ringed so it reads on the first.</summary>
    public static Color Ink(VehiclePawn boat) => boat.DrawColorTwo;

    /// <summary>Where the picture goes now, its size in cells fitted into the box for her facing, and its turn; null where nothing is lettered that way.</summary>
    public static (Vector3 at, Vector2 size, float angle)? Place(VehiclePawn boat, int pixelsWide, int pixelsHigh)
    {
        VehicleDef def = boat.VehicleDef;
        PhobosSternLetteringExtension? ext = def.GetModExtension<PhobosSternLetteringExtension>();
        // Her drawn size facing north: beam across, length along.
        Vector2 drawn = def.graphicData?.drawSize ?? new Vector2(def.size.x, def.size.z);
        float beam = drawn.x, length = drawn.y;
        Rot8 facing = boat.FullRotation;
        float angle = facing.AsRotationAngle;
        Vector2 middle, box;
        if (facing == Rot8.North)
        {
            middle = ext?.stern ?? new Vector2(0f, -length * 0.375f);
            box = ext?.sternBox ?? new Vector2(beam * 0.5f, length / 14f);
        }
        else if (facing == Rot8.South)
        {
            Vector2 north = ext?.stern ?? new Vector2(0f, -length * 0.375f);
            middle = ext?.southStern ?? new Vector2(-north.x, -north.y);
            box = ext?.southSternBox ?? ext?.sternBox ?? new Vector2(beam * 0.5f, length / 14f);
        }
        else
        {
            // East, west and the diagonals, which Vehicle Framework draws as the east or west picture turned.
            Vector2 east = ext?.side ?? new Vector2(-length * 0.2f, -beam * 0.3f);
            bool west = facing == Rot8.West || facing == Rot8.SouthWest || facing == Rot8.NorthWest;
            middle = west ? new Vector2(-east.x, east.y) : east;
            box = ext?.sideBox ?? new Vector2(length * 0.4f, beam / 10f);
        }
        if (box.x <= 0f || box.y <= 0f || pixelsWide <= 0 || pixelsHigh <= 0) return null;
        float aspect = (float)pixelsWide / pixelsHigh;
        Vector2 size = new(box.x, box.x / aspect);
        if (size.y > box.y) size = new Vector2(box.y * aspect, box.y);
        Vector3 offset = Quaternion.AngleAxis(angle, Vector3.up) * new Vector3(middle.x, 0f, middle.y);
        Vector3 at = boat.DrawPos + offset;
        at.y += Lift;
        return (at, size, angle);
    }
}

/// <summary>
/// The register of the colony's boats (working boats WB58; Framework 0.590.0): who is out of which port, and the words for her. Every sea vehicle
/// of any mod gains the registry comp at start-up, and may be named: Vehicle Framework's own naming, which some boats' authors switch off and the
/// player can still switch off again in Vehicle Framework's settings.
/// </summary>
[StaticConstructorOnStartup]
public static class BoatRegistry
{
    static BoatRegistry()
    {
        int given = 0;
        foreach (VehicleDef def in DefDatabase<VehicleDef>.AllDefsListForReading)
        {
            if (def.type != VehicleType.Sea) continue;
            def.comps ??= new List<CompProperties>();
            if (!def.comps.Exists(c => c is CompProperties_PhobosRegistry)) def.comps.Add(new CompProperties_PhobosRegistry());
            // A boat is named for her name to go on her stern; Vehicle Framework's own setting for each vehicle still decides, as the player sets it.
            def.nameable = true;
            given++;
        }
        if (VehicleSystemsMod.Logger.DebugEnabled) VehicleSystemsMod.Logger.Debug("Boats' register: " + given + " kinds of boat carry a name and a port.");
    }

    public static CompPhobosRegistry? Of(VehiclePawn boat) => boat.GetComp<CompPhobosRegistry>();

    /// <summary>Her port's name, or null.</summary>
    public static string? PortOf(VehiclePawn boat) => Of(boat)?.Port;

    /// <summary>What she is called on the board and the post: "Audeamus, out of Amber Eyrie", or her label where she has no port.</summary>
    public static string Called(VehiclePawn boat) => PortOf(boat) is { } port
        ? "PhobosHarbour_Called".Translate(boat.LabelShort.Named("BOAT"), port.Named("PORT")).Resolve()
        : boat.LabelShort;

    /// <summary>The colony's boats on this map, for the board's Register button.</summary>
    public static IEnumerable<VehiclePawn> Ours(Map map) => HarbourBoats.On(map);

    /// <summary>Whether a boat can be registered at this board's map: only at a colony, and only with a boat of the colony there.</summary>
    public static AcceptanceReport CanRegisterAt(Map map)
    {
        // A port of registry is a lasting colony: a camp packs up and moves on (agent's default, 10 Dec 2026).
        if (!map.IsPlayerHome) return "PhobosHarbour_RegisterNotHome".Translate();
        if (!Ours(map).Any()) return "PhobosHarbour_RegisterNoBoats".Translate();
        return true;
    }

    /// <summary>Whether this boat can be registered here now.</summary>
    public static AcceptanceReport CanRegister(VehiclePawn boat, Map map)
    {
        if (Of(boat) is not { } registry) return false;
        if (registry.RegisteredAt(map.Parent)) return "PhobosHarbour_RegisterAlready".Translate(map.Parent.Label.Named("PORT"));
        return true;
    }

    /// <summary>Makes this place her port of registry. Her stern is lettered again with the new port.</summary>
    public static void Register(VehiclePawn boat, MapParent place, bool first = false)
    {
        if (Of(boat) is not { } registry) return;
        registry.SetPort(place);
        string variant = first ? "first" : "again";
        if (Seen.Wants("vehicles.boat-port.registered", boat, variant)) Seen.Note("vehicles.boat-port.registered", boat, place.Label, variant);
        if (!first)
            Messages.Message("PhobosHarbour_Registered".Translate(boat.LabelShort.Named("BOAT"), place.Label.Named("PORT")), boat, MessageTypeDefOf.NeutralEvent, false);
    }
}
