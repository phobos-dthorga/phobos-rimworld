using System.Collections.Generic;
using System.Linq;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>A load the player gave a name to: what each station of one design should hold. Kept with the game, for every aircraft of that design.</summary>
public sealed class SavedStoreLoad : IExposable
{
    public string name = "";
    public VehicleDef? design;
    public List<SavedStation> stations = new();

    public sealed class SavedStation : IExposable
    {
        public string key = "";
        public ThingDef? store;
        public int count;
        public bool carrier;

        public void ExposeData()
        {
            Scribe_Values.Look(ref key, "key", "");
            Scribe_Defs.Look(ref store, "store");
            Scribe_Values.Look(ref count, "count");
            Scribe_Values.Look(ref carrier, "carrier");
        }
    }

    public Dictionary<string, StationPlan> Plan() => stations.Where(static s => !s.key.NullOrEmpty()).GroupBy(static s => s.key)
        .ToDictionary(static g => g.Key, static g => new StationPlan(g.First().store, g.First().store == null ? 0 : g.First().count, g.First().carrier));

    public void ExposeData()
    {
        Scribe_Values.Look(ref name, "name", "");
        Scribe_Defs.Look(ref design, "design");
        Scribe_Collections.Look(ref stations, "stations", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        name ??= "";
        stations ??= new List<SavedStation>();
        stations.RemoveAll(static s => s == null);
    }
}

/// <summary>The player's saved loads (Framework 0.929.0; docs/development/vehicle-f35b-stores.md, JW7). Changed only from the load screen's desk.</summary>
public sealed class GameComponent_PhobosStoreLoads : GameComponent
{
    /// <summary>The most loads one design keeps [authored]: more than a list on the screen is read for.</summary>
    public const int Most = 20;

    List<SavedStoreLoad> loads = new();

    public static GameComponent_PhobosStoreLoads? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosStoreLoads>();

    public GameComponent_PhobosStoreLoads(Game game)
    {
    }

    public List<SavedStoreLoad> For(VehicleDef design) => loads.Where(l => l.design == design).OrderBy(static l => l.name).ToList();

    /// <summary>Keeps a load under a name; one of that name and design is replaced.</summary>
    public void Save(VehicleDef design, string name, IReadOnlyDictionary<string, StationPlan> plan)
    {
        loads.RemoveAll(l => l.design == design && l.name == name);
        loads.Add(new SavedStoreLoad
        {
            name = name, design = design,
            stations = plan.Select(static p => new SavedStoreLoad.SavedStation { key = p.Key, store = p.Value.Store, count = p.Value.Count, carrier = p.Value.Carrier }).ToList(),
        });
    }

    public void Forget(SavedStoreLoad load) => loads.Remove(load);

    public override void ExposeData()
    {
        // Nothing is written until a load is saved.
        if (Scribe.mode != LoadSaveMode.Saving || loads.Count > 0) Scribe_Collections.Look(ref loads, "PhobosStoreLoads", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        loads ??= new List<SavedStoreLoad>();
        // A design whose mod is gone, or a load that did not read.
        loads.RemoveAll(static l => l?.design == null);
    }
}
