using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Rooms;

/// <summary>
/// A host of rooms that close (RL1 in docs/development/rooms-that-close.md): anything with a list of rooms, a vehicle or a building. Its comp
/// lists its rooms' ledgers among its child holders (<see cref="RoomHosts.AppendRooms"/>), so the game counts the people held in them as the
/// colony's. Nothing in it names a vehicle.
/// </summary>
public interface IPhobosRoomHost : IThingHolder
{
    /// <summary>The thing the rooms belong to.</summary>
    Thing RoomHost { get; }

    /// <summary>The keys of the host's rooms ("main", "plant"), fixed from its first save: a room is never taken away by a changed Def.</summary>
    IReadOnlyList<string> RoomKeys { get; }
}

/// <summary>Where one held thing or person stood, and how (RL1).</summary>
public sealed class PhobosHeldPlace : IExposable
{
    public Thing? thing;
    public int x, z, rotation;
    public bool drafted;
    /// <summary>One of the plan's own fixtures: not set down when the room opens under a changed plan (RL6).</summary>
    public bool fixedPiece;

    public void ExposeData()
    {
        Scribe_References.Look(ref thing, "PhobosRoom_Thing");
        Scribe_Values.Look(ref x, "PhobosRoom_X");
        Scribe_Values.Look(ref z, "PhobosRoom_Z");
        Scribe_Values.Look(ref rotation, "PhobosRoom_Rot");
        Scribe_Values.Look(ref drafted, "PhobosRoom_Drafted");
        Scribe_Values.Look(ref fixedPiece, "PhobosRoom_Fixed");
    }
}

/// <summary>A zone, an area or a storage group the room held (RL3): its kind, its name and colour, its cells, and its settings.</summary>
public sealed class PhobosHeldZone : IExposable
{
    /// <summary>"stockpile", "growing", "home", "buildRoof", "noRoof", "snowClear", "pollutionClear", "allowed" or "storageGroup". Saved: never rename one.</summary>
    public string kind = "";
    public string label = "";
    public UnityEngine.Color color = UnityEngine.Color.white;
    public bool hidden;
    public List<int> cells = new();
    public StorageSettings? settings;
    public ThingDef? plantDef;
    public bool allowSow = true, allowCut = true;
    /// <summary>A storage group's members, held things.</summary>
    public List<Thing> members = new();

    public void ExposeData()
    {
        Scribe_Values.Look(ref kind, "PhobosRoom_Kind", "");
        Scribe_Values.Look(ref label, "PhobosRoom_Label", "");
        Scribe_Values.Look(ref color, "PhobosRoom_Colour", UnityEngine.Color.white);
        Scribe_Values.Look(ref hidden, "PhobosRoom_Hidden");
        Scribe_Collections.Look(ref cells, "PhobosRoom_Cells", LookMode.Value);
        Scribe_Deep.Look(ref settings, "PhobosRoom_Settings");
        Scribe_Defs.Look(ref plantDef, "PhobosRoom_Plant");
        Scribe_Values.Look(ref allowSow, "PhobosRoom_AllowSow", true);
        Scribe_Values.Look(ref allowCut, "PhobosRoom_AllowCut", true);
        Scribe_Collections.Look(ref members, "PhobosRoom_Members", LookMode.Reference);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        cells ??= new List<int>();
        members ??= new List<Thing>();
        members.RemoveAll(static member => member == null);
    }
}

/// <summary>Something set on a held thing or the room that points at it: a bill's stockpile, a power switch, a designation (RL3).</summary>
public sealed class PhobosHeldMark : IExposable
{
    /// <summary>"bill" (a bill storing to a stockpile, by its name), "power" (a switch), "designation" (on a thing, or a cell when thing is null). Saved.</summary>
    public string kind = "";
    public Thing? thing;
    public int index;
    public int cell = -1;
    public string text = "";
    public DesignationDef? designation;
    public bool on;

    public void ExposeData()
    {
        Scribe_Values.Look(ref kind, "PhobosRoom_Kind", "");
        Scribe_References.Look(ref thing, "PhobosRoom_Thing");
        Scribe_Values.Look(ref index, "PhobosRoom_Index");
        Scribe_Values.Look(ref cell, "PhobosRoom_Cell", -1);
        Scribe_Values.Look(ref text, "PhobosRoom_Text", "");
        Scribe_Defs.Look(ref designation, "PhobosRoom_Designation");
        Scribe_Values.Look(ref on, "PhobosRoom_On");
    }
}

/// <summary>
/// One room's ledger (RL1): while closed, everything the room held, off any map; while open, only the map it is open as. Saved in the core's
/// <see cref="GameComponent_PhobosRooms"/>, never on its host, so a host whose mod is gone leaves its people to be set ashore (RL10).
/// </summary>
public sealed class PhobosRoomLedger : IExposable, IThingHolder
{
    /// <summary>The host's load ID and the room's key: who it belongs to.</summary>
    public string hostId = "", roomKey = "";
    public int version = RoomLedgerRule.Version;
    /// <summary>The map the room is open as, or null while closed (or never opened).</summary>
    public Map? openMap;
    public bool closed;
    public int closedAt = -1;
    /// <summary>The plan the room closed under (RL6).</summary>
    public string planKey = "";
    /// <summary>How many things and people the ledger wrote when it closed: a save check holds the held list to it (RL9).</summary>
    public int heldCount;

    ThingOwner<Thing> held;
    public List<PhobosHeldPlace> places = new();
    public List<PhobosHeldZone> zones = new();
    public List<PhobosHeldMark> marks = new();

    // The cell layers (RL3), row by row over the map's width and length; a layer's palette holds the Defs, a cell holds its index (-1: none).
    public int width, length;
    public List<string> palette = new();
    public List<int> terrain = new(), foundation = new(), roof = new(), colour = new();
    /// <summary>Gases: a packed cell and its packed densities, in pairs. Room temperatures: a packed cell and the temperature in hundredths.</summary>
    public List<int> gases = new(), temperatures = new();

    // The census as kept at closing (RL4).
    public int berths, benches, cookingBenches, storeCells, people, noFigure;
    public float wattsMade, wattsUsed, noise, massKg;

    /// <summary>The host while it is in the game: worked out from the host registry, never saved.</summary>
    [Unsaved] internal IPhobosRoomHost? host;

    public PhobosRoomLedger() => held = new ThingOwner<Thing>(this, oneStackOnly: false, LookMode.Deep);

    public PhobosRoomLedger(string hostId, string roomKey) : this()
    {
        this.hostId = hostId;
        this.roomKey = roomKey;
    }

    /// <summary>Everything held while closed.</summary>
    public ThingOwner<Thing> Held => held;

    /// <summary>Whether the room is open as a map now.</summary>
    public bool IsOpen => openMap is { Disposed: false };

    public RoomCensus Census => new(berths, benches, cookingBenches, storeCells, wattsMade, wattsUsed, noise, massKg, people, noFigure);

    internal void KeepCensus(RoomCensus census)
    {
        berths = census.Berths;
        benches = census.Benches;
        cookingBenches = census.CookingBenches;
        storeCells = census.StoreCells;
        wattsMade = census.WattsMade;
        wattsUsed = census.WattsUsed;
        noise = census.Noise;
        massKg = census.MassKg;
        people = census.People;
        noFigure = census.NoFigure;
    }

    /// <summary>Forgets everything but who it belongs to, its version and its census: after setting it all down.</summary>
    internal void ClearLayers()
    {
        places.Clear();
        zones.Clear();
        marks.Clear();
        palette.Clear();
        terrain.Clear();
        foundation.Clear();
        roof.Clear();
        colour.Clear();
        gases.Clear();
        temperatures.Clear();
        width = length = 0;
    }

    internal int PaletteIndex(Def? def)
    {
        if (def == null) return -1;
        int at = palette.IndexOf(def.defName);
        if (at >= 0) return at;
        palette.Add(def.defName);
        return palette.Count - 1;
    }

    internal T? PaletteDef<T>(List<int> layer, int index) where T : Def
    {
        if (index >= layer.Count) return null;
        int at = layer[index];
        return at < 0 || at >= palette.Count ? null : DefDatabase<T>.GetNamedSilentFail(palette[at]);
    }

    public IThingHolder? ParentHolder => host;

    public ThingOwner GetDirectlyHeldThings() => held;

    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());

    public void ExposeData()
    {
        Scribe_Values.Look(ref hostId, "PhobosRoom_Host", "");
        Scribe_Values.Look(ref roomKey, "PhobosRoom_Key", "");
        Scribe_Values.Look(ref version, "PhobosRoom_Version", 0);
        Scribe_References.Look(ref openMap, "PhobosRoom_OpenMap");
        Scribe_Values.Look(ref closed, "PhobosRoom_Closed");
        Scribe_Values.Look(ref closedAt, "PhobosRoom_ClosedAt", -1);
        Scribe_Values.Look(ref planKey, "PhobosRoom_Plan", "");
        Scribe_Values.Look(ref heldCount, "PhobosRoom_HeldCount");
        Scribe_Deep.Look(ref held, "PhobosRoom_Held", this);
        Scribe_Collections.Look(ref places, "PhobosRoom_Places", LookMode.Deep);
        Scribe_Collections.Look(ref zones, "PhobosRoom_Zones", LookMode.Deep);
        Scribe_Collections.Look(ref marks, "PhobosRoom_Marks", LookMode.Deep);
        Scribe_Values.Look(ref width, "PhobosRoom_Width");
        Scribe_Values.Look(ref length, "PhobosRoom_Length");
        Scribe_Collections.Look(ref palette, "PhobosRoom_Palette", LookMode.Value);
        Scribe_Collections.Look(ref terrain, "PhobosRoom_Terrain", LookMode.Value);
        Scribe_Collections.Look(ref foundation, "PhobosRoom_Foundation", LookMode.Value);
        Scribe_Collections.Look(ref roof, "PhobosRoom_Roof", LookMode.Value);
        Scribe_Collections.Look(ref colour, "PhobosRoom_Colours", LookMode.Value);
        Scribe_Collections.Look(ref gases, "PhobosRoom_Gases", LookMode.Value);
        Scribe_Collections.Look(ref temperatures, "PhobosRoom_Temperatures", LookMode.Value);
        Scribe_Values.Look(ref berths, "PhobosRoom_Berths");
        Scribe_Values.Look(ref benches, "PhobosRoom_Benches");
        Scribe_Values.Look(ref cookingBenches, "PhobosRoom_CookingBenches");
        Scribe_Values.Look(ref storeCells, "PhobosRoom_StoreCells");
        Scribe_Values.Look(ref people, "PhobosRoom_People");
        Scribe_Values.Look(ref noFigure, "PhobosRoom_NoFigure");
        Scribe_Values.Look(ref wattsMade, "PhobosRoom_WattsMade");
        Scribe_Values.Look(ref wattsUsed, "PhobosRoom_WattsUsed");
        Scribe_Values.Look(ref noise, "PhobosRoom_Noise");
        Scribe_Values.Look(ref massKg, "PhobosRoom_Mass");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        held ??= new ThingOwner<Thing>(this, oneStackOnly: false, LookMode.Deep);
        places ??= new List<PhobosHeldPlace>();
        places.RemoveAll(static place => place?.thing == null);
        zones ??= new List<PhobosHeldZone>();
        marks ??= new List<PhobosHeldMark>();
        palette ??= new List<string>();
        terrain ??= new List<int>();
        foundation ??= new List<int>();
        roof ??= new List<int>();
        colour ??= new List<int>();
        gases ??= new List<int>();
        temperatures ??= new List<int>();
        // Version 1 is the first shape saved: a ledger from before the field takes it, and later steps go in RoomLedgerRule.Convert.
        RoomLedgerRule.Convert(version, out bool newer);
        if (!newer) version = RoomLedgerRule.Version;
    }
}
