using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.Stores;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The load screen's other side for one of our aircraft (Framework 0.929.0; docs/development/vehicle-f35b-stores.md, "The load screen"): holds the choice as
/// a draft, answers the screen's questions from the aircraft and the stores in stock, and gives the order. What the flight would do is worked out by
/// <see cref="CompPhobosFlight.FlightWith"/> each time the draft changes, and twice a second for what changes by itself.
/// </summary>
public sealed class StoresDesk : IStoresDesk
{
    const float LookEverySeconds = 0.5f, FirstTiles = 5f, FewestTiles = 5f, MostTilesEver = 1000f;

    static float lastTiles = FirstTiles;

    readonly CompPhobosFlight flight;
    readonly CompPhobosStores stores;
    readonly IReadOnlyList<StationSpec> specs;
    /// <summary>Every kind of store any station of hers takes.</summary>
    readonly List<ThingDef> kinds;
    Dictionary<string, StationPlan> draft;
    float fuel, tiles;

    // Read again when stale.
    float lookedAt = float.NegativeInfinity;
    List<StationView> stationViews = new();
    List<StoreView>? storeViews;
    int storesFor = -1;
    readonly Dictionary<ThingDef, int> inStock = new();
    StoresAnswer answer;
    ShownView shown;
    int toBring, toTakeOff;
    string? shortOf;
    bool differs;
    List<SavedStoreLoad>? loads;

    StoresDesk(CompPhobosFlight flight, CompPhobosStores stores)
    {
        this.flight = flight;
        this.stores = stores;
        specs = stores.Specs;
        kinds = StoreCatalogue.All.Where(kind => specs.Any(spec => spec.Takes(PhobosCarriedStoreExtension.Of(kind)!.storeClass))).ToList();
        draft = Ordered();
        fuel = OrderedFuel;
        MostTiles = Mathf.Clamp(Mathf.Ceil((float)(flight.FlightWith(Tank, 0, default, default).ReachKm / WorldScaleRule.KilometresPerTile) * 1.2f), FewestTiles, MostTilesEver);
        tiles = Mathf.Min(lastTiles, MostTiles);
    }

    VehiclePawn Vehicle => flight.Vehicle;

    /// <summary>Opens the load screen for an aircraft, or closes it when it is open for this one.</summary>
    public static void Toggle(CompPhobosFlight flight, CompPhobosStores stores)
    {
        if (Find.WindowStack.WindowOfType<Window_PhobosStores>() is { Desk: StoresDesk open } window && open.flight == flight) window.Close();
        else KitWindow.Open(new Window_PhobosStores(new StoresDesk(flight, stores)));
    }

    public string Craft => Vehicle.LabelShortCap;
    public string? GuidePage => stores.Props.guidePage;
    public bool StillThere => Vehicle is { Destroyed: false, Spawned: true } && !flight.Airborne && stores.PlanRefusal() == null && stores.Specs == specs;

    // ---- Looking ----

    void Stale() => lookedAt = float.NegativeInfinity;

    void Look()
    {
        if (Time.realtimeSinceStartup - lookedAt < LookEverySeconds) return;
        lookedAt = Time.realtimeSinceStartup;
        storeViews = null;
        inStock.Clear();
        differs = false;
        toBring = toTakeOff = 0;
        shortOf = null;
        stationViews = new List<StationView>();
        var wanted = new Dictionary<ThingDef, int>();
        for (int i = 0; i < specs.Count; i++)
        {
            StationSpec spec = specs[i];
            StoreStation station = stores.Stations[i];
            StationPlan plan = PlanOf(spec);
            if (plan != station.Plan) differs = true;
            int off = station.ToComeOff(plan), bring = 0;
            foreach ((ThingDef what, int count) in station.StillToCome(plan))
            {
                bring += count;
                wanted[what] = wanted.TryGetValue(what, out int known) ? known + count : count;
            }
            toBring += bring;
            toTakeOff += off;
            stationViews.Add(View(spec, plan, off > 0 ? StationState.ToTakeOff : bring > 0 ? StationState.ToBring : StationState.AsChosen));
        }
        foreach (KeyValuePair<ThingDef, int> want in wanted)
        {
            if (InStock(want.Key) >= want.Value) continue;
            shortOf = want.Key.label;
            break;
        }
        if (Mathf.Abs(fuel - OrderedFuel) > 0.5f) differs = true;
        StoresSum full = HungStoresRule.Sum(specs.SelectMany(spec => StoreStation.ForSum(spec, PlanOf(spec))));
        StoresSum after = HungStoresRule.Sum(specs.SelectMany(spec => StoreStation.ForSum(spec, Kept(PlanOf(spec)))));
        answer = flight.FlightWith(fuel, tiles * WorldScaleRule.KilometresPerTile, full, after);
        shown = ShownWith(full);
    }

    /// <summary>How plainly she would show with these stores on: her bays shut, and with one open where something is to leave it.</summary>
    ShownView ShownWith(StoresSum full)
    {
        bool answers = Transponder.AnswersEveryone(Vehicle), opens = false;
        for (int i = 0; i < specs.Count && !opens; i++)
            opens = !specs[i].Outside && PhobosCarriedStoreExtension.Of(PlanOf(specs[i]).Store)?.storeClass is { leaves: true };
        double metres = AirCombat.Track(Vehicle).cruiseMetres;
        double Km(RadarSize size) => AircraftSignature.SeenKilometres(SkyRule.AnsweredSquareMetres(size.SquareMetres, answers), metres);
        RadarSize shut = AircraftSignature.With(Vehicle, full, 0), open = AircraftSignature.With(Vehicle, full, stores.Props.doorsSquareMetres);
        return new ShownView(shut.SquareMetres, AircraftSignature.Parts(shut), Km(shut), opens ? open.SquareMetres : 0, opens ? Km(open) : 0, answers);
    }

    /// <summary>What is left on a station once what is meant to leave the aircraft has.</summary>
    static StationPlan Kept(StationPlan plan) => PhobosCarriedStoreExtension.Of(plan.Store)?.storeClass is { leaves: false } ? plan : plan with { Store = null, Count = 0 };

    StationPlan PlanOf(StationSpec spec) => draft.TryGetValue(spec.key, out StationPlan plan) ? plan : StationPlan.Bare;

    static StationView View(StationSpec spec, StationPlan plan, StationState state)
    {
        PhobosStoreClassDef? of = PhobosCarriedStoreExtension.Of(plan.Store)?.storeClass;
        return new StationView(spec.label.CapitalizeFirst(), spec.place, plan.Store?.LabelCap.Resolve(), plan.Count, of?.Mark, of?.color ?? Color.white, spec.carrier?.label, plan.Carrier,
            plan.Store == null ? 0f : StoreWeight.Full(plan.Store) * plan.Count, spec.mostKilograms, state);
    }

    /// <summary>How many lie in store on her map, none of them forbidden.</summary>
    int InStock(ThingDef what)
    {
        if (inStock.TryGetValue(what, out int known)) return known;
        int count = 0;
        if (Vehicle.Map is { } map)
        {
            foreach (Thing thing in map.listerThings.ThingsOfDef(what))
            {
                if (!thing.IsForbidden(Faction.OfPlayer) && !thing.PositionHeld.Fogged(map)) count += thing.stackCount;
            }
        }
        return inStock[what] = count;
    }

    // ---- Stations and stores ----

    public IReadOnlyList<StationView> Stations
    {
        get
        {
            Look();
            return stationViews;
        }
    }

    public IReadOnlyList<StoreView> StoresFor(int station)
    {
        Look();
        if (storeViews != null && storesFor == station) return storeViews;
        storesFor = station;
        return storeViews = station < 0 || station >= specs.Count ? new List<StoreView>() : kinds.Select(kind => View(specs[station], kind)).ToList();
    }

    StoreView View(StationSpec spec, ThingDef kind)
    {
        PhobosCarriedStoreExtension figures = PhobosCarriedStoreExtension.Of(kind)!;
        PhobosStoreClassDef of = figures.storeClass!;
        (StoreFit fit, int most) = CompPhobosStores.FitOf(spec, kind);
        string? refused = fit switch
        {
            StoreFit.WrongKind => "PhobosStoresScreen_WhyWrongKind".Translate(of.label.Named("CLASS")).Resolve(),
            StoreFit.OutsideOnly => "PhobosStoresScreen_WhyOutsideOnly".Translate().Resolve(),
            StoreFit.TooHeavy => "PhobosStoresScreen_WhyTooHeavy".Translate(Mathf.RoundToInt(spec.mostKilograms).ToString("N0").Named("MOST")).Resolve(),
            _ => null,
        };
        return new StoreView(kind.LabelCap, figures.plainly.CapitalizeFirst(), of.label, of.Mark, of.color, StoreWeight.Full(kind), InStock(kind), most, refused);
    }

    /// <summary>The station and, where both sides are asked for, its twin.</summary>
    IEnumerable<StationSpec> Both(int station, bool bothSides)
    {
        if (station < 0 || station >= specs.Count) yield break;
        StationSpec spec = specs[station];
        yield return spec;
        if (bothSides && spec.twin is { } twin && specs.FirstOrDefault(s => s.key == twin) is { } other) yield return other;
    }

    public void Put(int station, int store, bool bothSides)
    {
        if (store < 0 || store >= kinds.Count) return;
        foreach (StationSpec spec in Both(station, bothSides))
        {
            (StoreFit fit, int most) = CompPhobosStores.FitOf(spec, kinds[store]);
            if (fit == StoreFit.Fits && most > 0) draft[spec.key] = new StationPlan(kinds[store], most, spec.carrier != null);
        }
        Stale();
    }

    public void Clear(int station, bool bothSides)
    {
        bool storeFirst = station >= 0 && station < specs.Count && PlanOf(specs[station]).Store != null;
        // Its pylon stays the first time, as a pylon is hours of work; a second press takes it off too.
        foreach (StationSpec spec in Both(station, bothSides)) draft[spec.key] = storeFirst ? new StationPlan(null, 0, PlanOf(spec).Carrier) : StationPlan.Bare;
        Stale();
    }

    // ---- This flight ----

    public StoresAnswer Answer
    {
        get
        {
            Look();
            return answer;
        }
    }

    public ShownView Shown
    {
        get
        {
            Look();
            return shown;
        }
    }

    float OrderedFuel => Vehicle.CompFueledTravel is { } tank ? Mathf.Round(tank.TargetFuelLevel) : 0f;

    public float Fuel
    {
        get => fuel;
        set
        {
            if (Mathf.Approximately(fuel, value)) return;
            fuel = value;
            Stale();
        }
    }

    public float FuelAboard => Vehicle.CompFueledTravel?.Fuel ?? 0f;
    public float Tank => Vehicle.CompFueledTravel?.FuelCapacity ?? 0f;
    public double KilogramsAUnit => flight.FuelUnitKilograms;

    public float Tiles
    {
        get => tiles;
        set
        {
            if (Mathf.Approximately(tiles, value)) return;
            tiles = lastTiles = value;
            Stale();
        }
    }

    public float MostTiles { get; }
    public double HoursEachWay => flight.HoursFor(tiles);
    public float HomeCelsius => GenTemperature.GetTemperatureAtTile(Vehicle.Tile);
    public string HomeName => Vehicle.Map?.Parent?.LabelCap ?? Vehicle.LabelShortCap;

    // ---- Ordering ----

    public int ToBring => toBring;
    public int ToTakeOff => toTakeOff;
    public string? Short => shortOf;
    public bool Differs => differs;

    Dictionary<string, StationPlan> Ordered() => stores.PlanNow();

    public void Order()
    {
        stores.SetPlan(draft);
        if (Vehicle.CompFueledTravel is { } tank && tank.FuelCapacity > 0f) tank.TargetFuelPercent = Mathf.Clamp01(fuel / tank.FuelCapacity);
        draft = Ordered();
        fuel = OrderedFuel;
        Stale();
    }

    public void PutBack()
    {
        draft = Ordered();
        fuel = OrderedFuel;
        Stale();
    }

    // ---- Saved loads ----

    List<SavedStoreLoad> Loads => loads ??= GameComponent_PhobosStoreLoads.Current?.For(Vehicle.VehicleDef) ?? new List<SavedStoreLoad>();

    List<string>? names;
    public IReadOnlyList<string> SavedLoads => names ??= Loads.Select(static l => l.name).ToList();

    public string? SaveRefusal(string name)
    {
        if (name.NullOrEmpty()) return "PhobosStoresScreen_WhyNoName".Translate().Resolve();
        return Loads.Count >= GameComponent_PhobosStoreLoads.Most && Loads.All(l => l.name != name)
            ? "PhobosStoresScreen_WhyTooManyLoads".Translate(GameComponent_PhobosStoreLoads.Most.Named("COUNT")).Resolve() : null;
    }

    public void Save(string name)
    {
        if (SaveRefusal(name) != null) return;
        GameComponent_PhobosStoreLoads.Current?.Save(Vehicle.VehicleDef, name, draft);
        loads = null;
        names = null;
    }

    public void UseLoad(int index)
    {
        if (index < 0 || index >= Loads.Count) return;
        Dictionary<string, StationPlan> saved = Loads[index].Plan();
        foreach (StationSpec spec in specs)
        {
            StationPlan plan = saved.TryGetValue(spec.key, out StationPlan found) ? found : StationPlan.Bare;
            // A store whose figures changed since: as many as go there now, or none.
            if (plan.Store is { } store)
            {
                (StoreFit fit, int most) = CompPhobosStores.FitOf(spec, store);
                plan = fit == StoreFit.Fits && most > 0 ? plan with { Count = Mathf.Clamp(plan.Count, 1, most) } : new StationPlan(null, 0, plan.Carrier);
            }
            draft[spec.key] = plan;
        }
        Stale();
    }

    public void ForgetLoad(int index)
    {
        if (index < 0 || index >= Loads.Count) return;
        GameComponent_PhobosStoreLoads.Current?.Forget(Loads[index]);
        loads = null;
        names = null;
    }

    // ---- The picture ----

    public void DrawCraft(Rect square) => VehiclePicture.Draw(square, Vehicle.VehicleDef, facingNorth: true);

    public Vector2 SpotOf(Rect square, int station)
    {
        Rect picture = DamageSheet.PictureRect(square, Vehicle.VehicleDef);
        float cell = picture.width / Mathf.Max(0.01f, ((GraphicData?)Vehicle.VehicleDef.graphicData)?.drawSize.x ?? 1f);
        return new Vector2(picture.center.x + specs[station].aside * cell, picture.center.y - specs[station].along * cell);
    }
}
