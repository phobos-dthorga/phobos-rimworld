using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Ways between towns for travellers on the ground (Framework 0.556.0; docs/development/living-region.md, LR35, the owner's card of 9 Dec 2026:
/// "roads, measured first, by default", and the game's own pathfinder as a setting). By road, a way keeps to the roads wherever they go and
/// leaves them only where it must; worked out once for each pair of places and kept for the session (never saved: it can be worked out again).
/// <para>Cost: one search when a pair is first asked for, of at most 20,000 tiles looked at; nothing after.</para>
/// </summary>
public static class RoadRoutes
{
    /// <summary>What a tile off the road costs against one on it (authored): high enough that a way keeps to the roads where they go anywhere near.</summary>
    public const double OffRoadCost = 5.0;

    static readonly Dictionary<(int, int, bool), List<PlanetTile>?> kept = new();
    static World? keptFor;

    /// <summary>Whether a traveller on foot or by cart can cross this tile at all.</summary>
    public static bool CanCross(PlanetTile tile) => WorldPlaces.OnSurface(tile) && Find.WorldGrid[tile] is { WaterCovered: false } ground && ground.hilliness != Hilliness.Impassable;

    /// <summary>Whether a road runs through this tile.</summary>
    public static bool OnRoad(PlanetTile tile) => Find.WorldGrid[tile] is SurfaceTile { Roads: { Count: > 0 } };

    /// <summary>The way from one place to another, first tile to last, or null where there is none: by road, or by the game's own pathfinder.</summary>
    public static List<PlanetTile>? Between(PlanetTile from, PlanetTile to, bool pathfinder)
    {
        if (!WorldPlaces.SameLayer(from, to) || from == to) return null;
        if (keptFor != Find.World)
        {
            kept.Clear();
            keptFor = Find.World;
        }
        var key = (from.tileId, to.tileId, pathfinder);
        if (kept.TryGetValue(key, out List<PlanetTile>? way)) return way;
        return kept[key] = pathfinder ? ByPathfinder(from, to) : ByRoad(from, to);
    }

    static List<PlanetTile>? ByPathfinder(PlanetTile from, PlanetTile to)
    {
        if (!Find.WorldReachability.CanReach(from, to)) return null;
        using WorldPath path = from.Layer.Pather.FindPath(from, to, null);
        if (!path.Found) return null;
        var nodes = new List<PlanetTile>(path.NodesReversed);
        nodes.Reverse();
        return nodes;
    }

    static List<PlanetTile>? ByRoad(PlanetTile from, PlanetTile to)
    {
        PlanetLayer layer = from.Layer;
        WorldGrid grid = Find.WorldGrid;
        var beside = new List<PlanetTile>();
        IEnumerable<int> Beside(int id)
        {
            layer.GetTileNeighbors(new PlanetTile(id, layer), beside);
            return beside.Select(static tile => tile.tileId).ToArray();
        }
        double Enter(int id)
        {
            var tile = new PlanetTile(id, layer);
            if (id == to.tileId) return 1.0;
            return !CanCross(tile) ? double.PositiveInfinity : OnRoad(tile) ? 1.0 : OffRoadCost;
        }
        // Every step costs at least 1, so the straight distance never overestimates.
        List<int>? way = TileRouteRule.Find(from.tileId, to.tileId, Beside, Enter, id => 0.9 * WorldPlaces.TilesApart(new PlanetTile(id, layer), to));
        return way?.Select(id => new PlanetTile(id, layer)).ToList();
    }
}

/// <summary>
/// Travellers on the ground (Framework 0.556.0; LR32 to LR34): what a mod that sends them says of them. Whoever sends travellers decides who has
/// found them out; the core only asks.
/// </summary>
public static class RoadTravellers
{
    /// <summary>Whether every traveller is shown, found out or not (a sender's setting). Null shows only those found out.</summary>
    public static Func<bool>? ShowAll { get; set; }

    /// <summary>Told when a traveller sets out, on the map and named (Framework 0.1002.0): a party on the ground, or a ship, who may be waiting in port for the sea. A raid's column is not one.</summary>
    public static Action<WorldObject_PhobosRoadTraveller>? SetOut { get; set; }

    /// <summary>Told when a traveller reaches the end of its way, before it leaves the map.</summary>
    public static Action<WorldObject_PhobosRoadTraveller>? Arrived { get; set; }

    /// <summary>How a load weighs a party's trading stock (world industry slice 2, piece 4): the sender's figures, the rule's own until it gives them.</summary>
    public static Func<GoodsManifestFigures>? LoadFigures { get; set; }

    /// <summary>Puts a traveller on the world map at the start of its way, or null where the way is too short or the Def is missing.</summary>
    public static WorldObject_PhobosRoadTraveller? Send(WorldObjectDef def, Faction faction, Settlement from, Settlement to, List<PlanetTile> way, float tilesPerDay, string reason)
    {
        if (Put(def, faction, from, to, way, tilesPerDay, reason) is not { } traveller) return null;
        SetOut?.Invoke(traveller);
        return traveller;
    }

    /// <summary>The same, telling nobody yet: a ship is named and looks at the sea first.</summary>
    internal static WorldObject_PhobosRoadTraveller? Put(WorldObjectDef def, Faction faction, Settlement from, Settlement to, List<PlanetTile> way, float tilesPerDay, string reason)
    {
        if (way.Count < 2 || WorldObjectMaker.MakeWorldObject(def) is not WorldObject_PhobosRoadTraveller traveller) return null;
        traveller.SetFaction(faction);
        traveller.Tile = way[0];
        traveller.Set(from, to, way, tilesPerDay, reason);
        Find.WorldObjects.Add(traveller);
        return traveller;
    }
}

/// <summary>
/// One party on the ground, from one town to another along a way (LR32, the owner's card: a real world object). It moves by itself and is drawn
/// between tiles as it goes, but only once found out (LR34); its inspect text is its panel (LR33): who, from where to where, why, how far along.
/// <para>Cost: a few sums every 250 ticks; drawn only while shown and on screen, as every world object is.</para>
/// </summary>
public class WorldObject_PhobosRoadTraveller : WorldObject, IThingHolder
{
    const int StepTicks = 250;

    public Settlement? from, to;
    public string fromName = "", toName = "";
    /// <summary>Why it travels: a sender's own key, which the sender words.</summary>
    public string reason = "";
    /// <summary>Who found it out, by the sender's own key; empty while nobody has.</summary>
    public string foundBy = "";
    List<int> way = new();
    /// <summary>Its way, first tile to last, as tile IDs on its layer (Framework 0.612.0, for a ship's way over water).</summary>
    protected IReadOnlyList<int> Way => way;
    /// <summary>The index in its way of the tile it is on.</summary>
    protected int Step => step;
    /// <summary>
    /// One of its town's vehicles riding with it (Framework 0.561.0, LR38: VehicleRaid Framework's town vehicles, through <see cref="RoadParties.Vehicles"/>),
    /// or null. Chosen when it sets out; named on its panel, a bigger echo to a radar, and parked by its goods in a fight.
    /// </summary>
    public ThingDef? vehicle;
    /// <summary>Its goods for trading (Framework 0.558.0, LR37).</summary>
    RoadPartyTrader trader;
    /// <summary>
    /// What it carries (world industry slice 2, piece 4, IN19), as its one saved line (<see cref="GoodsManifest.ToLine"/>); empty for a party with no load
    /// given (an older save's, or world industry off), which carries the game's ordinary stock and counts the old 150 silver when it arrives.
    /// </summary>
    string goods = "";
    /// <summary>The line read, kept (a cache, worked out again from <see cref="goods"/>).</summary>
    GoodsManifest? goodsRead;
    bool goodsKnown;

    /// <summary>How long it has waited on its way for a caravan of the player's stopped with it.</summary>
    int waited;
    int step;
    float along;
    float tilesPerDay;
    int nextStep;

    /// <summary>The sender's words for its reason and its finding, for the panel.</summary>
    public static Func<WorldObject_PhobosRoadTraveller, string>? Panel { get; set; }

    public WorldObject_PhobosRoadTraveller() => trader = new RoadPartyTrader(this);

    public RoadPartyTrader Trader => trader;

    /// <summary>What it carries, or null where it was given no load (world industry slice 2, piece 4).</summary>
    public GoodsManifest? Goods
    {
        get
        {
            if (!goodsKnown) (goodsRead, goodsKnown) = (GoodsManifest.FromLine(goods), true);
            return goodsRead;
        }
    }

    /// <summary>Its town loads it as it sets out (world industry slice 2, piece 4); goods already made for a meeting are made again from it.</summary>
    public void Load(GoodsManifest? manifest)
    {
        goods = manifest is { Empty: false } ? manifest.ToLine() : "";
        (goodsRead, goodsKnown) = (null, false);
        trader.Unmake();
    }

    internal void Set(Settlement from, Settlement? to, List<PlanetTile> route, float tilesPerDay, string reason, string? toName = null)
    {
        (this.from, this.to, fromName, this.toName, this.tilesPerDay, this.reason) = (from, to, from.LabelCap, to?.LabelCap ?? toName ?? "", tilesPerDay, reason);
        way = route.Select(static tile => tile.tileId).ToList();
        if (Trades) trader.Choose(Faction);
        vehicle = TakesVehicle ? RoadParties.Vehicles?.RideAlong(from) : null;
        step = 0;
        along = 0f;
    }

    /// <summary>Whether it stays where it is for now (Framework 0.614.0: a ship weatherbound in port, or calling at a jetty).</summary>
    protected virtual bool Holding => false;

    /// <summary>Gives it a new way from where it is (Framework 0.614.0: a ship turning back), first tile its own; nothing for a way under two tiles.</summary>
    protected void Reroute(List<int> tiles)
    {
        if (tiles.Count < 2) return;
        way = new List<int>(tiles);
        step = 0;
        along = 0f;
    }

    /// <summary>Whether one of its town's vehicles may ride with it (Framework 0.612.0: a ship takes none).</summary>
    protected virtual bool TakesVehicle => true;

    /// <summary>Whether it carries goods to trade (Framework 0.861.0: a raid's column carries none).</summary>
    protected virtual bool Trades => true;

    /// <summary>Whether it waits a while for a caravan of the player's stopped with it (LR37; Framework 0.861.0: a raid's column never does).</summary>
    protected virtual bool WaitsForCaravans => true;

    /// <summary>Whether it stays at the end of its way, for its sender to take off the map (Framework 0.861.0: a raid's column, until the raid comes).</summary>
    protected virtual bool StaysAtEnd => false;

    /// <summary>It reached the end of its way, before it leaves the map: a party on the ground tells <see cref="RoadTravellers.Arrived"/>; a ship
    /// tells her own (Framework 0.612.0).</summary>
    protected virtual void ReachedEnd() => RoadTravellers.Arrived?.Invoke(this);

    /// <summary>Its goods, made the first time somebody trades with it or takes them: a trader's stock of its kind, as the game makes one; a ship
    /// makes hers from what her port loaded (Framework 0.652.0, living region LR47).</summary>
    protected internal virtual List<Thing> MakeGoods(TraderKindDef kind) =>
        Weigh(ThingSetMakerDefOf.TraderStock.root.Generate(new ThingSetMakerParams { traderDef = kind, tile = Tile, makingFaction = Faction }));

    /// <summary>
    /// Its stock weighed by its load (world industry slice 2, piece 4, IN19: a party carrying metals sells metals): each family's counts by
    /// <see cref="GoodsManifestRule.StockWeights"/>, never below one of a good it had, so no mod's added goods vanish. Silver, living things and goods of
    /// no family stay as made. A party with no load keeps the game's stock.
    /// </summary>
    List<Thing> Weigh(List<Thing> stock)
    {
        if (Goods is not { Empty: false } load) return stock;
        var byFamily = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (Thing thing in stock)
            if (Weighable(thing) is { } family) byFamily[family] = (byFamily.TryGetValue(family, out double had) ? had : 0.0) + thing.MarketValue * thing.stackCount;
        Dictionary<string, double> weights = GoodsManifestRule.StockWeights(load, byFamily, RoadTravellers.LoadFigures?.Invoke() ?? new GoodsManifestFigures());
        foreach (Thing thing in stock)
            if (Weighable(thing) is { } family && weights.TryGetValue(family, out double weight))
                thing.stackCount = Math.Min(Math.Max(thing.stackCount, thing.def.stackLimit), GoodsManifestRule.Weighed(thing.stackCount, weight));
        if (Seen.Wants("road.party-load", null, "stock"))
            Seen.Note("road.party-load", null, fromName + " to " + toName, "stock", new[] { new KeyValuePair<string, double>("silver", load.Silver) });
        return stock;
    }

    static string? Weighable(Thing thing) => thing is Pawn || thing.def == ThingDefOf.Silver ? null : GoodsFamilies.FamilyOf(thing.def)?.defName;

    /// <summary>Whether it is drawn and can be picked: found out, or every one is shown.</summary>
    public virtual bool Shown => foundBy.Length > 0 || RoadTravellers.ShowAll?.Invoke() == true;

    public bool Found => foundBy.Length > 0;

    /// <summary>The share of the way behind it.</summary>
    public float ShareDone => way.Count < 2 ? 1f : Mathf.Clamp01((step + along) / (way.Count - 1));

    /// <summary>Ticks until it gets there.</summary>
    public int TicksLeft => tilesPerDay <= 0f ? 0 : Mathf.CeilToInt((way.Count - 1 - step - along) / tilesPerDay * GenDate.TicksPerDay);

    PlanetTile TileOf(int index) => new(way[Mathf.Clamp(index, 0, way.Count - 1)], Tile.Layer);

    protected override void TickInterval(int delta)
    {
        base.TickInterval(delta);
        if (Find.TickManager.TicksGame is var now && now < nextStep) return;
        nextStep = now + StepTicks;
        if (Holding) return;
        // LR37: it waits a while for a caravan of the player's that stopped with it, so the two can meet.
        if (WaitsForCaravans && waited < RoadParties.MostWaitTicks && Shown && RoadParties.Met(Tile))
        {
            waited += StepTicks;
            return;
        }
        along += tilesPerDay * StepTicks / GenDate.TicksPerDay;
        while (along >= 1f && step < way.Count - 1)
        {
            along -= 1f;
            step++;
            Tile = TileOf(step);
        }
        if (step < way.Count - 1 || StaysAtEnd) return;
        ReachedEnd();
        if (!Destroyed) Destroy();
    }

    public override IEnumerable<Gizmo> GetCaravanGizmos(Caravan caravan)
    {
        foreach (Gizmo gizmo in base.GetCaravanGizmos(caravan)) yield return gizmo;
        foreach (Gizmo gizmo in MeetingGizmos(caravan)) yield return gizmo;
    }

    /// <summary>What a caravan of the player's on its tile may do with it: trade or attack, for a party on the ground (LR37).</summary>
    protected virtual IEnumerable<Gizmo> MeetingGizmos(Caravan caravan) => RoadParties.Gizmos(this, caravan);

    public override void Destroy()
    {
        trader.Clear();
        base.Destroy();
    }

    public ThingOwner? GetDirectlyHeldThings() => null;

    public void GetChildHolders(List<IThingHolder> outChildren)
    {
        outChildren.Add(trader);
    }

    public override Vector3 DrawPos
    {
        get
        {
            if (way.Count < 2 || step >= way.Count - 1) return base.DrawPos;
            Vector3 a = Find.WorldGrid.GetTileCenter(TileOf(step)), b = Find.WorldGrid.GetTileCenter(TileOf(step + 1));
            return Vector3.Lerp(a, b, along);
        }
    }

    public override Material Material => MaterialPool.MatFrom(def.texture, ShaderDatabase.WorldOverlayTransparentLit, Faction?.Color ?? Color.white, WorldMaterials.DynamicObjectRenderQueue);

    public override bool SelectableNow => Shown && base.SelectableNow;

    public override Texture2D ExpandingIcon => Shown ? base.ExpandingIcon : BaseContent.ClearTex;

    public override void Draw()
    {
        if (Shown) base.Draw();
    }

    public override string Label => Faction == null ? base.Label : "PhobosRoad_TravellerLabel".Translate(Faction.Name.Named("FACTION")).Resolve();

    public override string GetInspectString()
    {
        string text = "PhobosRoad_TravellerPanel".Translate(fromName.Named("FROM"), toName.Named("TO"), ShareDone.ToStringPercent().Named("DONE"),
            TicksLeft.ToStringTicksToPeriod().Named("LEFT")).Resolve();
        if (vehicle != null) text += "\n" +"PhobosRoad_TravellerVehicle".Translate(vehicle.LabelCap.Named("VEHICLE")).Resolve();
        if (GoodsText() is { Length: > 0 } carrying) text += "\n" + carrying;
        return Panel?.Invoke(this) is { Length: > 0 } more ? text + "\n" + more : text;
    }

    /// <summary>The panel's line for its load (world industry slice 2, piece 4): "Carrying metals and food, about 240 silver"; none with no load.</summary>
    string GoodsText()
    {
        if (Goods is not { Empty: false } load) return "";
        string families = GoodsManifestRule.Leading(load).Select(static key => DefDatabase<PhobosGoodsFamilyDef>.GetNamedSilentFail(key)?.label ?? key)
            .ToCommaList(useAnd: true);
        return "PhobosRoad_TravellerGoods".Translate(families.Named("GOODS"), Mathf.RoundToInt((float)load.Silver).Named("SILVER")).Resolve();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref from, "PhobosRoad_From");
        Scribe_References.Look(ref to, "PhobosRoad_To");
        Scribe_Values.Look(ref fromName, "PhobosRoad_FromName", "");
        Scribe_Values.Look(ref toName, "PhobosRoad_ToName", "");
        Scribe_Values.Look(ref reason, "PhobosRoad_Reason", "");
        Scribe_Values.Look(ref foundBy, "PhobosRoad_FoundBy", "");
        Scribe_Collections.Look(ref way, "PhobosRoad_Way", LookMode.Value);
        Scribe_Values.Look(ref step, "PhobosRoad_Step");
        Scribe_Values.Look(ref along, "PhobosRoad_Along");
        Scribe_Values.Look(ref tilesPerDay, "PhobosRoad_TilesPerDay");
        Scribe_Values.Look(ref waited, "PhobosRoad_Waited");
        Scribe_Defs.Look(ref vehicle, "PhobosRoad_Vehicle");
        Scribe_Deep.Look(ref trader, "PhobosRoad_Trader", this);
        // World industry slice 2, piece 4: what it carries, one line. An older save's party has none, and counts the old 150 silver when it arrives.
        Scribe_Values.Look(ref goods, "PhobosRoad_Goods", "");
        if (Scribe.mode == LoadSaveMode.PostLoadInit && trader == null)
        {
            // A party from before Framework 0.558.0: it chooses its goods now.
            trader = new RoadPartyTrader(this);
            if (Faction != null) trader.Choose(Faction);
        }
        if (Scribe.mode == LoadSaveMode.PostLoadInit) (way, goods, goodsKnown) = (way ?? new List<int>(), goods ?? "", false);
    }
}
