using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Ways over water between two places (Framework 0.599.0; working boats WB18), on <see cref="TileRouteRule"/>: from the water beside one to the water
/// beside the other, through water only. Worked out when asked and kept for the world; nothing runs while nobody asks.
/// </summary>
public static class SeaRoutes
{
    /// <summary>The most tiles looked at before a way is given up as none [A]: a voyage within reach is found long before.</summary>
    public const int MostLooked = 8000;

    static readonly Dictionary<(int, int), List<PlanetTile>?> kept = new();
    static World? keptFor;
    static readonly List<PlanetTile> beside = new();

    /// <summary>The way from the water beside one place to the water beside another, first tile to last, or null where no water joins them.</summary>
    public static List<PlanetTile>? Between(PlanetTile from, PlanetTile to)
    {
        PlanetTile start = TileSea.WaterFor(from), end = TileSea.WaterFor(to);
        if (!start.Valid || !end.Valid || !WorldPlaces.SameLayer(start, end)) return null;
        if (keptFor != Find.World)
        {
            kept.Clear();
            keptFor = Find.World;
        }
        var key = (start.tileId, end.tileId);
        if (kept.TryGetValue(key, out List<PlanetTile>? way)) return way;
        if (start == end) return kept[key] = new List<PlanetTile> { start };
        PlanetLayer layer = start.Layer;
        WorldGrid grid = Find.WorldGrid;
        IEnumerable<int> Beside(int id)
        {
            layer.GetTileNeighbors(new PlanetTile(id, layer), beside);
            return beside.Select(static tile => tile.tileId).ToArray();
        }
        double Enter(int id) => grid[new PlanetTile(id, layer)] is { WaterCovered: true } ? 1.0 : double.PositiveInfinity;
        // Every step costs 1, so the straight distance, a little shortened, never overestimates.
        List<int>? found = TileRouteRule.Find(start.tileId, end.tileId, Beside, Enter, id => 0.9 * WorldPlaces.TilesApart(new PlanetTile(id, layer), end), MostLooked);
        return kept[key] = found?.Select(id => new PlanetTile(id, layer)).ToList();
    }
}

/// <summary>
/// Passage by sea (Framework 0.599.0; working boats WB18): at a friendly coastal town, a caravan with no boat pays a skipper and is landed at another
/// coastal town, or a coastal colony of the player's. The voyage is a place on the world map (<see cref="WorldObject_PhobosPassage"/>) that meets the
/// same sea as any boat: the skipper waits out a sea above his limit. Figures and their simplifications: <see cref="PassageRule"/>.
/// </summary>
public static class Passages
{
    /// <summary>Why a caravan cannot take passage, from a part that knows more of it (D'thorga Vehicles: land vehicles wait for a ferry that holds one), or null.</summary>
    public static Func<Caravan, string?>? Refusal { get; set; }

    /// <summary>
    /// The picture of the boat a side would sail, from a part that has boats (D'thorga Vehicles: the Vehicle Framework boat she would be), or null
    /// for the game's caravan picture. Used until passage has a world picture of its own (the owner's choice, 10 Dec 2026).
    /// </summary>
    public static Func<Faction?, Texture2D?>? Picture { get; set; }

    static readonly List<WorldObject_PhobosPassage> underWay = new();
    static World? underWayFor;

    /// <summary>Every voyage under way in this world: kept as they are made and end, and read once from the world after a load.</summary>
    public static List<WorldObject_PhobosPassage> UnderWay
    {
        get
        {
            if (underWayFor == Find.World) return underWay;
            underWay.Clear();
            underWayFor = Find.World;
            if (Find.World != null) underWay.AddRange(Find.WorldObjects.AllWorldObjects.OfType<WorldObject_PhobosPassage>().Where(static p => !p.Destroyed));
            return underWay;
        }
    }

    internal static void Started(WorldObject_PhobosPassage passage)
    {
        if (!UnderWay.Contains(passage)) underWay.Add(passage);
    }

    internal static void Ended(WorldObject_PhobosPassage passage)
    {
        if (underWayFor == Find.World) underWay.Remove(passage);
    }

    /// <summary>Whether a place lies on the open sea, not only a lake.</summary>
    public static bool OnSea(PlanetTile tile) => TileSea.WaterFor(tile) is { Valid: true } water && Find.WorldGrid[water]?.PrimaryBiome?.defName != "Lake";

    /// <summary>Whether a town has skippers who would take the player's people: a coastal town of a side neither the player's nor hostile.</summary>
    public static bool Offers(Settlement town) => town.Faction is { } faction && !faction.IsPlayer && !faction.defeated && faction.def.humanlikeFaction
        && !faction.HostileTo(Faction.OfPlayer) && OnSea(town.Tile);

    /// <summary>Where a skipper from this town would sail to: other friendly coastal towns and the player's coastal colonies, within a voyage's reach.</summary>
    public static IEnumerable<(Settlement to, List<PlanetTile> way)> Destinations(Settlement from)
    {
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town == from || !(town.Faction is { IsPlayer: true } ? OnSea(town.Tile) : Offers(town))) continue;
            if (WorldPlaces.TilesApart(from.Tile, town.Tile) > PassageRule.LongestTiles) continue;
            if (SeaRoutes.Between(from.Tile, town.Tile) is { } way && PassageRule.Takes(way.Count - 1)) yield return (town, way);
        }
    }

    /// <summary>What the skipper asks of this caravan for a voyage of this many tiles.</summary>
    public static int Fare(Caravan caravan, int tiles)
    {
        int people = 0, animals = 0;
        foreach (Pawn pawn in caravan.PawnsListForReading)
        {
            if (pawn.RaceProps.Humanlike) people++;
            else animals++;
        }
        float kg = CaravanInventoryUtility.AllInventoryItems(caravan).Where(static t => t.def != ThingDefOf.Silver).Sum(static t => t.GetStatValue(StatDefOf.Mass) * t.stackCount);
        return PassageRule.Fare(people, animals, kg, tiles);
    }

    /// <summary>The silver the caravan carries.</summary>
    public static int Silver(Caravan caravan) => Phobos.Framework.Items.Stacks.Count(CaravanInventoryUtility.AllInventoryItems(caravan).Where(static t => t.def == ThingDefOf.Silver));

    /// <summary>The voyage begins: the fare is paid to the town, the caravan goes aboard, and the passage sets out. False when it could not.</summary>
    public static bool Book(Caravan caravan, Settlement from, Settlement to, List<PlanetTile> way)
    {
        int fare = Fare(caravan, way.Count - 1);
        if (Silver(caravan) < fare || from.Faction is not { } faction) return false;
        if (WorldObjectMaker.MakeWorldObject(DefDatabase<WorldObjectDef>.GetNamed("PhobosPassage")) is not WorldObject_PhobosPassage passage) return false;
        Pay(caravan, fare);
        passage.SetFaction(faction);
        passage.Tile = way[0];
        passage.Set(from, to, way, Skipper());
        caravan.pawns.TryTransferAllToContainer(passage.Passengers, canMergeWithExistingStacks: false);
        if (!caravan.Destroyed) caravan.Destroy();
        Find.WorldObjects.Add(passage);
        Messages.Message("PhobosPassage_Booked".Translate(passage.skipper.Named("SKIPPER"), from.LabelCap.Named("FROM"), to.LabelCap.Named("TO"),
            fare.Named("FARE"), passage.TicksLeft.ToStringTicksToPeriod().Named("TIME")).Resolve(), passage, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("framework.passage", null, "booked")) Seen.Note("framework.passage", null, from.LabelCap + " to " + to.LabelCap + ", " + fare + " silver", "booked");
        return true;
    }

    static void Pay(Caravan caravan, int fare) =>
        Phobos.Framework.Items.Stacks.Spend(CaravanInventoryUtility.AllInventoryItems(caravan).Where(static t => t.def == ThingDefOf.Silver), fare);

    /// <summary>The skipper's name: a real one, said in every line about the voyage.</summary>
    static string Skipper() =>
        PawnBioAndNameGenerator.GenerateFullPawnName(ThingDefOf.Human, gender: Rand.Bool ? Gender.Female : Gender.Male, forceNoNick: true).ToStringShort;
}

/// <summary>A coastal town's skippers (WB18): on every settlement, offering passage to a caravan of the player's there when the town has them.</summary>
public class WorldObjectCompProperties_PhobosPassage : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosPassage() => compClass = typeof(WorldObjectComp_PhobosPassage);
}

[StaticConstructorOnStartup]
public class WorldObjectComp_PhobosPassage : WorldObjectComp
{
    static readonly Texture2D Icon = Phobos.Framework.Kit.KitIcons.Get("UI/Commands/FormCaravan");

    public override IEnumerable<Gizmo> GetCaravanGizmos(Caravan caravan)
    {
        if (parent is not Settlement town || !Passages.Offers(town)) yield break;
        var command = new Command_Action
        {
            defaultLabel = "PhobosPassage_Command".Translate(),
            defaultDesc = "PhobosPassage_CommandDesc".Translate(PassageRule.WaitAboveWaves.ToString("0.#").Named("WAVES")),
            icon = Icon,
            action = () => Find.WindowStack.Add(new FloatMenu(Options(caravan, town))),
        };
        if (Passages.Refusal?.Invoke(caravan) is { Length: > 0 } why)
        {
            command.Disable(why);
            // Test row 2235: the order as the caravan's bar gets it, greyed, at a town whose skippers sail.
            if (command.Disabled && Seen.Wants("framework.passage", null, "refused")) Seen.Note("framework.passage", null, town.LabelCap + ": " + command.disabledReason, "refused");
        }
        yield return command;
    }

    static List<FloatMenuOption> Options(Caravan caravan, Settlement from)
    {
        var options = new List<FloatMenuOption>();
        int silver = Passages.Silver(caravan);
        foreach ((Settlement to, List<PlanetTile> way) in Passages.Destinations(from).OrderBy(static d => d.way.Count))
        {
            int tiles = way.Count - 1, fare = Passages.Fare(caravan, tiles);
            string label = "PhobosPassage_Option".Translate(to.LabelCap.Named("TO"), (to.Faction?.Name ?? "").Named("FACTION"),
                PassageRule.Days(tiles).ToString("0.#").Named("DAYS"), fare.Named("FARE")).Resolve();
            if (silver < fare) options.Add(new FloatMenuOption(label + " " + "PhobosPassage_TooDear".Translate(silver.Named("HAVE")).Resolve(), null));
            else options.Add(new FloatMenuOption(label, () => Passages.Book(caravan, from, to, way)));
        }
        if (options.Count == 0) options.Add(new FloatMenuOption("PhobosPassage_Nowhere".Translate(PassageRule.LongestTiles.Named("TILES")).Resolve(), null));
        return options;
    }
}

/// <summary>
/// A voyage under way (WB18): the player's people aboard a town's boat, from one coast to another, as a place on the world map. The skipper keeps
/// them fed, so nothing aboard is eaten or tired while they sail (a simplification, as the game's own transport pods hold people). The skipper puts
/// out only in a sea he will sail, and waits it out where he is when it rises above that. Landed, they are a caravan again at the town.
/// <para>Cost: a few sums every 250 ticks per voyage; drawn as every world object is.</para>
/// </summary>
public class WorldObject_PhobosPassage : WorldObject, IThingHolder
{
    const int StepTicks = 250;

    ThingOwner<Pawn> passengers;
    /// <summary>The passengers the world keeps, only for the moment of saving and loading (<see cref="Phobos.Framework.Persistence.WorldPawnHolds"/>).</summary>
    List<Pawn>? aboard;
    public Settlement? from, to;
    public string fromName = "", toName = "", skipper = "";
    List<int> way = new();
    int step;
    float along;
    int nextStep;
    bool waiting;

    public WorldObject_PhobosPassage() => passengers = new ThingOwner<Pawn>(this, oneStackOnly: false, LookMode.Deep) { dontTickContents = true };

    public ThingOwner<Pawn> Passengers => passengers;

    internal void Set(Settlement from, Settlement to, List<PlanetTile> route, string skipperName)
    {
        (this.from, this.to, fromName, toName, skipper) = (from, to, from.LabelCap, to.LabelCap, skipperName);
        way = route.Select(static tile => tile.tileId).ToList();
        step = 0;
        along = 0f;
    }

    PlanetTile TileOf(int index) => new(way[Mathf.Clamp(index, 0, way.Count - 1)], Tile.Layer);

    public float ShareDone => way.Count < 2 ? 1f : Mathf.Clamp01((step + along) / (way.Count - 1));

    /// <summary>Ticks until landing, in calm water.</summary>
    public int TicksLeft => Mathf.CeilToInt((float)((way.Count - 1 - step - along) / PassageRule.TilesPerDay * GenDate.TicksPerDay));

    public override void SpawnSetup()
    {
        base.SpawnSetup();
        Passages.Started(this);
    }

    public override void PostRemove()
    {
        base.PostRemove();
        Passages.Ended(this);
    }

    protected override void TickInterval(int delta)
    {
        base.TickInterval(delta);
        if (Find.TickManager.TicksGame is var now && now < nextStep) return;
        nextStep = now + StepTicks;
        if (TileSea.Now(Tile) is { } sea && !PassageRule.Sails(sea.Waves))
        {
            if (!waiting)
            {
                waiting = true;
                Messages.Message("PhobosPassage_Waiting".Translate(skipper.Named("SKIPPER"), sea.Waves.ToString("0.0").Named("WAVES")).Resolve(), this,
                    MessageTypeDefOf.NeutralEvent, historical: false);
                if (Seen.Wants("framework.passage", null, "waited")) Seen.Note("framework.passage", null, fromName + " to " + toName + ", " + sea.Waves.ToString("0.0") + " m", "waited");
            }
            return;
        }
        waiting = false;
        along += (float)(PassageRule.TilesPerDay * StepTicks / GenDate.TicksPerDay);
        while (along >= 1f && step < way.Count - 1)
        {
            along -= 1f;
            step++;
            Tile = TileOf(step);
        }
        if (step >= way.Count - 1) Land();
    }

    /// <summary>They go ashore at the town, or where the town stood, as a caravan of the player's again.</summary>
    void Land()
    {
        PlanetTile ashore = to is { Destroyed: false } town ? town.Tile : Shore(Tile);
        List<Pawn> people = passengers.InnerListForReading.ToList();
        passengers.Clear();
        if (people.Count > 0)
        {
            Caravan caravan = CaravanMaker.MakeCaravan(people, Faction.OfPlayer, ashore, addToWorldPawnsIfNotAlready: true);
            Find.LetterStack.ReceiveLetter("PhobosPassage_LandedLabel".Translate(toName.Named("TO")), "PhobosPassage_Landed".Translate(skipper.Named("SKIPPER"),
                toName.Named("TO"), fromName.Named("FROM")), LetterDefOf.PositiveEvent, caravan);
        }
        if (Seen.Wants("framework.passage", null, "landed")) Seen.Note("framework.passage", null, fromName + " to " + toName, "landed");
        Destroy();
    }

    /// <summary>The dry land beside a tile of water, for a town that is no longer there; the water itself where none is.</summary>
    static PlanetTile Shore(PlanetTile water)
    {
        var next = new List<PlanetTile>();
        Find.WorldGrid.GetTileNeighbors(water, next);
        foreach (PlanetTile tile in next)
            if (Find.WorldGrid[tile] is { WaterCovered: false }) return tile;
        return water;
    }

    public ThingOwner GetDirectlyHeldThings() => passengers;

    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, passengers);

    public override Vector3 DrawPos
    {
        get
        {
            if (way.Count < 2 || step >= way.Count - 1) return base.DrawPos;
            Vector3 a = Find.WorldGrid.GetTileCenter(TileOf(step)), b = Find.WorldGrid.GetTileCenter(TileOf(step + 1));
            return Vector3.Lerp(a, b, along);
        }
    }

    Texture2D? boat;
    Material? boatMaterial;
    bool boatLooked;

    /// <summary>Her boat's picture, looked up once a load (<see cref="Passages.Picture"/>); null for the game's caravan picture.</summary>
    Texture2D? Boat
    {
        get
        {
            if (boatLooked) return boat;
            boatLooked = true;
            boat = Passages.Picture?.Invoke(Faction);
            if (boat != null)
                boatMaterial = MaterialPool.MatFrom(new MaterialRequest(boat, ShaderDatabase.WorldOverlayTransparentLit, Color.white) { renderQueue = WorldMaterials.DynamicObjectRenderQueue });
            return boat;
        }
    }

    public override Material Material => Boat != null && boatMaterial != null ? boatMaterial
        : MaterialPool.MatFrom(def.texture, ShaderDatabase.WorldOverlayTransparentLit, Faction?.Color ?? Color.white, WorldMaterials.DynamicObjectRenderQueue);

    public override Texture2D ExpandingIcon => Boat ?? base.ExpandingIcon;

    public override Color ExpandingIconColor => Boat != null ? Color.white : base.ExpandingIconColor;

    public override string Label => "PhobosPassage_Label".Translate(toName.Named("TO")).Resolve();

    public override string GetInspectString()
    {
        string text = "PhobosPassage_Panel".Translate(fromName.Named("FROM"), toName.Named("TO"), skipper.Named("SKIPPER"), ShareDone.ToStringPercent().Named("DONE"),
            TicksLeft.ToStringTicksToPeriod().Named("LEFT")).Resolve();
        text += "\n" + "PhobosPassage_Aboard".Translate(string.Join(", ", passengers.InnerListForReading.Select(static p => p.LabelShort)).Named("WHO")).Resolve();
        if (waiting && TileSea.Now(Tile) is { } sea)
            text += "\n" + "PhobosPassage_WaitingLine".Translate(sea.Waves.ToString("0.0").Named("WAVES"), PassageRule.WaitAboveWaves.ToString("0.#").Named("LIMIT")).Resolve();
        return text;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        // Passengers come from a caravan, so the world keeps them: they are saved here by who they are, never a second time in full
        // (Framework 0.802.1; a save and a load at sea made two of each).
        Phobos.Framework.Persistence.WorldPawnHolds.Look(passengers, ref aboard, "PhobosPassengersKept", after: false);
        Scribe_Deep.Look(ref passengers, "PhobosPassengers", this);
        Scribe_References.Look(ref from, "PhobosFrom");
        Scribe_References.Look(ref to, "PhobosTo");
        Scribe_Values.Look(ref fromName, "PhobosFromName", "");
        Scribe_Values.Look(ref toName, "PhobosToName", "");
        Scribe_Values.Look(ref skipper, "PhobosSkipper", "");
        Scribe_Collections.Look(ref way, "PhobosWay", LookMode.Value);
        Scribe_Values.Look(ref step, "PhobosStep");
        Scribe_Values.Look(ref along, "PhobosAlong");
        Scribe_Values.Look(ref waiting, "PhobosWaiting");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            way ??= new List<int>();
            passengers ??= new ThingOwner<Pawn>(this, oneStackOnly: false, LookMode.Deep) { dontTickContents = true };
            passengers.dontTickContents = true;
        }
        // After the store is surely there: the passengers go back aboard.
        Phobos.Framework.Persistence.WorldPawnHolds.Look(passengers, ref aboard, "PhobosPassengersKept", after: true);
    }
}

/// <summary>
/// The player's people aboard a passage are counted with those in caravans and transport pods (WB18), so the colony still knows them: the game's
/// count of its colonists, and its check that anyone is left, read this list. Postfix that adds them; nothing is added while no voyage is under way.
/// </summary>
[HarmonyPatch(typeof(PawnsFinder), nameof(PawnsFinder.AllCaravansAndTravellingTransporters_AliveOrDead), MethodType.Getter)]
public static class PassagePawnsFound
{
    public static void Postfix(List<Pawn> __result)
    {
        if (Find.World == null) return;
        List<WorldObject_PhobosPassage> underWay = Passages.UnderWay;
        for (int i = 0; i < underWay.Count; i++) __result.AddRange(underWay[i].Passengers.InnerListForReading);
    }
}
