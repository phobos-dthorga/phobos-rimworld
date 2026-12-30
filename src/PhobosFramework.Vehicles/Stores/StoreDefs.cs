using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A class of store: guided bombs, gun pods, air-to-air missiles (D'thorga Framework; docs/development/vehicle-f35b-stores.md, JW2). A station
/// lists the classes it takes. Its mark, a shape with a letter inside, tells it apart without its colour. In XML; another mod adds its own.
/// </summary>
public class PhobosStoreClassDef : Def
{
    public Color color = Color.white;
    /// <summary>Its mark, any part left out: the shape, a bar beneath it, and the letter (KindMarkRule settles what is not given).</summary>
    public KindShape? markShape;
    public bool markBar;
    [MustTranslate] public string? markLetter;
    /// <summary>Whether one of these aboard means the aircraft can still fight (JW15: Come home dry).</summary>
    public bool weapon = true;
    /// <summary>Whether it leaves the aircraft on its flight, so it is not counted on in what she weighs coming home: a bomb, not a pod.</summary>
    public bool leaves = true;

    // Settled once for all classes; not saved.
    static Dictionary<PhobosStoreClassDef, KindMarkFace>? marks;

    public KindMarkFace Mark
    {
        get
        {
            if (marks != null && marks.TryGetValue(this, out KindMarkFace known)) return known;
            List<PhobosStoreClassDef> all = DefDatabase<PhobosStoreClassDef>.AllDefsListForReading.ToList();
            if (!all.Contains(this)) all.Add(this);
            List<KindMarkFace> settled = KindMarkRule.Settle(all.Select(static c => new KindMarkWish(c.label ?? c.defName, c.markShape, c.markBar, c.markLetter)).ToList());
            marks = new Dictionary<PhobosStoreClassDef, KindMarkFace>();
            for (int i = 0; i < all.Count; i++) marks[all[i]] = settled[i];
            return marks[this];
        }
    }
}

/// <summary>
/// On the ThingDef of something that hangs on an aircraft's station (JW2): its class, how many one station's rack takes, and what each does while
/// it hangs in the open. Its weight is the item's own Mass, so the bench, the trader and the aircraft all read one figure; a bomb filled aboard
/// weighs what is in it (<see cref="StoreWeight"/>). How it is flown and
/// what it does where it lands is <see cref="PhobosStoreExtension"/>, beside this one; a pod that never leaves has only this.
/// </summary>
public class PhobosCarriedStoreExtension : DefModExtension
{
    public PhobosStoreClassDef? storeClass;
    /// <summary>What it is, in a few plain words, under its real name (JW6): "450 kg bomb, satellite-guided".</summary>
    [MustTranslate] public string plainly = "";
    /// <summary>How many hang on one station's rack.</summary>
    public int perStation = 1;
    /// <summary>What each adds to how plainly a radar sees the aircraft, square metres, and the share of its reach it costs, while it hangs outside.</summary>
    public float outsideSquareMetres = 0.1f;
    public float outsideLoss = 0.03f;
    /// <summary>Too long or too wide for any bay.</summary>
    public bool outsideOnly;
    /// <summary>Whether it bursts where a hit or a fire sets it off (JW16). A pod does not, and neither does a nuclear bomb.</summary>
    public bool bursts = true;
    /// <summary>The share of its weight that counts as explosive when it does: 1 for a bomb, far less for a load that only burns (Framework 0.964.0).</summary>
    public float burstShare = 1f;
    /// <summary>How it is drawn while it hangs in the open, where that is not as it falls or as it lies (Framework 0.1003.0): a pod, which never falls on
    /// purpose, says how long it is.</summary>
    public HungLook? hungLook;

    /// <summary>The kilograms of explosive one of these is to a hit or a fire; 0 for one that never bursts.</summary>
    public static float Explosive(Thing? thing) => thing != null && Of(thing.def) is { bursts: true } figures ? StoreWeight.Now(thing) * figures.burstShare : 0f;

    public static PhobosCarriedStoreExtension? Of(ThingDef? def) => def?.GetModExtension<PhobosCarriedStoreExtension>();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (storeClass == null) yield return "PhobosCarriedStoreExtension names no class (storeClass)";
        if (perStation < 1) yield return "PhobosCarriedStoreExtension: perStation is at least 1";
        if (outsideSquareMetres < 0f || outsideLoss is < 0f or > 0.5f) yield return "PhobosCarriedStoreExtension: outsideSquareMetres is not below 0, and outsideLoss from 0 to 0.5";
        if (burstShare is <= 0f or > 1f) yield return "PhobosCarriedStoreExtension: burstShare is above 0 and at most 1";
    }
}

/// <summary>On the ThingDef of a pylon or a rail (JW3): what it adds while it hangs outside, with or without anything on it.</summary>
public class PhobosStoreCarrierExtension : DefModExtension
{
    public float outsideSquareMetres = 0.1f;
    public float outsideLoss = 0.03f;
    /// <summary>How it is drawn on the aircraft (Framework 0.1003.0); none: as it lies on the ground.</summary>
    public HungLook? hungLook;

    public static PhobosStoreCarrierExtension? Of(ThingDef? def) => def?.GetModExtension<PhobosStoreCarrierExtension>();
}

/// <summary>How many of a class of store a station's own rack takes.</summary>
public class StoreClassRack
{
    public PhobosStoreClassDef? storeClass;
    public int most = 1;
}

/// <summary>One station of an aircraft (JW1): where it is, what it holds, and what it needs first. In XML, on <see cref="CompProperties_PhobosStores"/>.</summary>
public class StationSpec
{
    /// <summary>Its key, kept in saves: never change one that has shipped.</summary>
    public string key = "";
    [MustTranslate] public string label = "";
    public StationPlace place = StationPlace.Wing;
    /// <summary>The most that hangs there, kilograms, without its pylon.</summary>
    public float mostKilograms = 500f;
    /// <summary>The classes of store it takes.</summary>
    public List<PhobosStoreClassDef> classes = new();
    /// <summary>Racks of its own: how many of a class go there, in place of what each store says for itself (Framework 0.965.0; RB31). A wing pylon takes one fire
    /// bomb, a cargo hold twelve.</summary>
    public List<StoreClassRack> racks = new();
    /// <summary>What must hang there first: a pylon or a rail. None: things hang on it as it is.</summary>
    public ThingDef? carrier;
    /// <summary>The key of the vehicle's part it hangs from, or whose door covers it. A hit on that part reaches what hangs there.</summary>
    public string? part;
    /// <summary>Where it lies from her middle, cells: to her right (below 0 to her left), and ahead.</summary>
    public float aside, along;
    /// <summary>How far apart its rack holds them side by side, cells, for the picture (Framework 0.1013.0); 0: as close as they are wide.</summary>
    public float gapCells;
    /// <summary>The key of the station opposite, which a choice for both sides at once fills too.</summary>
    public string? twin;
    /// <summary>She has it only while this figure of hers is above 0: a station an upgrade brings (Framework 0.963.0). None: always.</summary>
    public VehicleStatDef? needs;
    /// <summary>What lies there goes with what she sheds in the air, though it is inside: a bomb on a ramp, not one behind a bay's door.</summary>
    public bool sheds;
    /// <summary>It takes up the hold a vehicle would be driven into, so it is one or the other.</summary>
    public bool fillsHold;
    /// <summary>Tubes that fire through what covers them (Framework 0.1014.0): inside as a bay is, but with no door, so nothing waits for one, jams or shows.</summary>
    public bool throughDoor;
    /// <summary>The seat whose person reloads it in flight (Framework 0.1014.0), from spares in her cargo and up to what was ordered there; none: on the ground alone.
    /// And how long each takes, seconds of flight.</summary>
    public string? reloadRole;
    public float reloadSeconds = 20f;

    public bool Outside => place != StationPlace.Bay;

    /// <summary>Whether a bay's door must open before anything leaves it.</summary>
    public bool HasDoor => !Outside && !throughDoor;

    /// <summary>Whether what lies there goes when she sheds her load (JW14).</summary>
    public bool Sheds => Outside || sheds;

    public bool Takes(PhobosStoreClassDef? storeClass) => storeClass != null && classes.Contains(storeClass);

    /// <summary>How many of a store its rack has room for, whatever they weigh.</summary>
    public int RackFor(PhobosCarriedStoreExtension figures)
    {
        for (int i = 0; i < racks.Count; i++)
        {
            if (racks[i].storeClass == figures.storeClass) return racks[i].most;
        }
        return figures.perStation;
    }
}

/// <summary>
/// An aircraft with stations for bombs, missiles and pods (D'thorga Framework 0.929.0; docs/development/vehicle-f35b-stores.md). In XML, among the
/// vehicle's comps. Every aircraft on our flight that lists none has an empty one, so a dev action can give it stations to try the kit with.
/// </summary>
public class CompProperties_PhobosStores : VehicleCompProperties
{
    public List<StationSpec> stations = new();
    /// <summary>How long a bay's doors take to open, ticks, and how long they stay open after the last thing has left [authored].</summary>
    public int doorTicks = 90;
    public int doorStaysTicks = 90;
    /// <summary>What a bay adds to her radar cross-section while its doors stand open, square metres [authored].</summary>
    public float doorsSquareMetres = 1f;
    /// <summary>The share of its health under which a bay's part is jammed: its door no longer moves.</summary>
    public float doorJamsBelow = 0.3f;
    /// <summary>The guide's page her load screen opens.</summary>
    public string? guidePage;

    public CompProperties_PhobosStores() => compClass = typeof(CompPhobosStores);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        foreach (string error in Errors(stations)) yield return parentDef.defName + " stores: " + error;
        if (doorTicks < 0 || doorStaysTicks < 0 || doorsSquareMetres < 0f) yield return parentDef.defName + " stores: doorTicks, doorStaysTicks and doorsSquareMetres are not below 0";
        foreach (StationSpec station in stations)
        {
            if (station.part is { } part && parentDef is VehicleDef vehicle && vehicle.components.All(c => c.key != part))
                yield return parentDef.defName + " stores: station " + station.key + " names no part of hers (" + part + ")";
            if (station.reloadRole is { } role && parentDef is VehicleDef crewed && crewed.properties?.roles?.Any(r => r.key == role) != true)
                yield return parentDef.defName + " stores: station " + station.key + " names no seat of hers (" + role + ")";
        }
    }

    internal static IEnumerable<string> Errors(List<StationSpec> stations)
    {
        var keys = new HashSet<string>();
        foreach (StationSpec station in stations)
        {
            if (station.key.NullOrEmpty()) yield return "a station has no key";
            else if (!keys.Add(station.key)) yield return "two stations are called " + station.key;
            if (station.label.NullOrEmpty()) yield return "station " + station.key + " has no label";
            if (station.mostKilograms <= 0f) yield return "station " + station.key + " holds nothing (mostKilograms)";
            if (station.racks.Any(r => r.most < 1 || !station.Takes(r.storeClass))) yield return "station " + station.key + ": a rack is for a class the station takes, and holds at least 1 (racks)";
            if (station.throughDoor && station.Outside) yield return "station " + station.key + ": throughDoor is for one inside (place Bay)";
            if (station.reloadRole != null && (station.reloadSeconds <= 0f || station.carrier != null))
                yield return "station " + station.key + ": one reloaded in flight has reloadSeconds above 0, and no carrier";
            if (station.classes.Count == 0) yield return "station " + station.key + " takes no class of store (classes)";
            if (station.carrier != null && PhobosStoreCarrierExtension.Of(station.carrier) == null)
                yield return "station " + station.key + ": its carrier " + station.carrier.defName + " has no PhobosStoreCarrierExtension";
            if (station.twin is { } twin && stations.All(s => s.key != twin)) yield return "station " + station.key + ": its twin " + twin + " is no station of hers";
        }
    }
}

/// <summary>Stations for trying the kit with, on any aircraft (a dev action gives them): the Framework's own, in XML, and never fitted in play.</summary>
public class PhobosTestStationsDef : Def
{
    public List<StationSpec> stations = new();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        foreach (string error in CompProperties_PhobosStores.Errors(stations)) yield return error;
    }
}

/// <summary>Everything that can hang on a station, found once after Defs load; and the inert comp every aircraft on our flight has.</summary>
[StaticConstructorOnStartup]
public static class StoreCatalogue
{
    /// <summary>Every thing with a class of store, by its class and then its weight.</summary>
    public static readonly List<ThingDef> All = DefDatabase<ThingDef>.AllDefsListForReading.Where(d => PhobosCarriedStoreExtension.Of(d)?.storeClass != null)
        .OrderBy(d => PhobosCarriedStoreExtension.Of(d)!.storeClass!.index).ThenBy(StoreWeight.Full).ThenBy(d => d.label).ToList();

    public static PhobosTestStationsDef? TestStations => DefDatabase<PhobosTestStationsDef>.AllDefsListForReading.FirstOrDefault();

    static StoreCatalogue()
    {
        foreach (VehicleDef def in DefDatabase<VehicleDef>.AllDefsListForReading)
        {
            if (def.comps == null || !def.comps.Any(c => c is CompProperties_PhobosFlight) || def.comps.Any(c => c is CompProperties_PhobosStores)) continue;
            def.comps.Add(new CompProperties_PhobosStores());
        }
    }
}
