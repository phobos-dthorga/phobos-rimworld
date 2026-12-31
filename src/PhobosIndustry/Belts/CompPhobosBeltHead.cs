using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Guide;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldLines;
using Phobos.Industry.Pits;
using Phobos.Industry.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Belts;

/// <summary>The end of a belt at home (D'thorga Industry 0.17.0; HM385). The building needs the game's power: its motor pulls the whole belt.</summary>
public class CompProperties_PhobosBeltHead : CompProperties
{
    /// <summary>The belt it is for.</summary>
    public PhobosWorldLineDef line = null!;
    /// <summary>What it draws standing by, while it brings something, and more for each tile of belt.</summary>
    public float idleWatts = 100f;
    public float runWatts = 1000f;
    public float tileWatts = 300f;

    public CompProperties_PhobosBeltHead() => compClass = typeof(CompPhobosBeltHead);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (line == null) yield return "a tipping house must name its belt";
        else if (!typeof(WorldBeltWorker).IsAssignableFrom(line.workerClass)) yield return line.defName + " is no belt: its workerClass must be a WorldBeltWorker";
        if (parentDef.GetCompProperties<CompProperties_Power>() == null) yield return "a tipping house needs CompProperties_Power";
        if (parentDef.Minifiable) yield return "a tipping house stands where its belt ends, so it must not be minifiable";
    }
}

/// <summary>How the last hour went at a tipping house. Saved by name: never rename one.</summary>
public enum BeltState
{
    /// <summary>No hour has gone by yet.</summary>
    Waits,
    NoBelt,
    NoPit,
    TooLong,
    NoPower,
    Nothing,
    Full,
    Brings,
}

/// <summary>
/// Where a belt from a pit tips out at home (D'thorga Industry 0.17.0; HM385). What arrives is set out on the cells round it: first where a stockpile, a shelf or a stockyard's loading end takes it, then on open
/// ground. It holds nothing itself, so with no room round it the belt stands still and nothing is lost. <see cref="WorldBeltWorker"/> calls it once a game hour.
/// </summary>
public class CompPhobosBeltHead : ThingComp
{
    // What it is asked to bring; null for whatever comes, the best first.
    ThingDef? asked;
    BeltState state;
    // What came in the last hour, in kilograms, and from how far.
    float came;
    int tiles;

    [Unsaved] CompPowerTrader? power;

    public CompProperties_PhobosBeltHead Props => (CompProperties_PhobosBeltHead)props;
    public PlanetTile Tile => parent.MapHeld?.Tile ?? PlanetTile.Invalid;
    public BeltState State => state;
    bool Works => parent.Spawned && power is { PowerOn: true } && !parent.IsBrokenDown();
    WorldLineNet? Net => WorldComponent_PhobosWorldLines.Of(Props.line);

    // ---- The hour ----

    /// <summary>An hour of what the pits on its belt can spare, the nearest first.</summary>
    internal void Take(WorldBeltWorker belt, List<(WorldObject_PhobosPit Pit, List<BeltSpan> Way)> pits, PhobosWorldBelt f)
    {
        (came, tiles) = (0f, 0);
        List<(WorldObject_PhobosPit Pit, List<BeltSpan> Way)> near = pits.Where(one => one.Way.Count > 0 && one.Way.Count <= f.mostTiles).ToList();
        if (near.Count == 0)
        {
            Stand(belt.Net.TouchingAll(Tile).Any(static stretch => stretch.built) ? pits.Count > 0 ? BeltState.TooLong : BeltState.NoPit : BeltState.NoBelt);
            return;
        }
        if (!Works)
        {
            Stand(BeltState.NoPower);
            return;
        }
        bool full = false;
        foreach ((WorldObject_PhobosPit pit, List<BeltSpan> way) in near)
        {
            double free = BeltRule.Free(way, f.perDay, f.slopes, 1.0);
            foreach ((ThingDef good, double spare) in pit.ForBelt(asked).ToList())
            {
                int pieces = WorldObject_PhobosPit.Pieces(Math.Min(free, spare), good);
                if (pieces <= 0) continue;
                double lay = pit.Lies(good);
                int set = SetOut(good, pieces);
                full |= set < pieces;
                if (set <= 0) continue;
                pit.TakenByBelt(good, set);
                double kilograms = set * (double)good.BaseMass;
                foreach (BeltSpan span in way) span.Carried += kilograms;
                free -= kilograms;
                came += (float)kilograms;
                tiles = Math.Max(tiles, way.Count);
                bool kept = Math.Abs(lay - pit.Lies(good) - kilograms) < 0.01;
                if (Seen.WantsResult("industry.belt", kept, parent, good.defName))
                    Seen.Result("industry.belt", kept, parent, set + " " + good.label + " from " + pit.Label, good.defName, new[] { new KeyValuePair<string, double>("kilograms", kilograms), new KeyValuePair<string, double>("tiles", way.Count) });
            }
        }
        if (came > 0f)
        {
            state = BeltState.Brings;
            Draw(Props.runWatts + tiles * Props.tileWatts);
        }
        else Stand(full ? BeltState.Full : BeltState.Nothing);
    }

    void Stand(BeltState now)
    {
        if (now is BeltState.Full or BeltState.TooLong && Seen.Wants("industry.belt-stands", parent, now.ToString())) Seen.Note("industry.belt-stands", parent, null, now.ToString());
        state = now;
        Draw(Props.idleWatts);
    }

    void Draw(float watts)
    {
        if (power != null) power.PowerOutput = -watts;
    }

    /// <summary>Sets so many pieces out round it: where storage takes them first, then on open ground. Never into storage that does not take them. Returns how many found room.</summary>
    int SetOut(ThingDef good, int pieces)
    {
        Map map = parent.Map;
        int left = pieces;
        List<IntVec3> round = GenAdj.CellsAdjacent8Way(parent).Where(cell => cell.InBounds(map)).ToList();
        foreach (bool stored in new[] { true, false })
            foreach (IntVec3 cell in round)
            {
                SlotGroup? group = cell.GetSlotGroup(map);
                if (stored ? group == null || !group.Settings.AllowedToAccept(good) : group != null || !cell.Standable(map)) continue;
                left -= SetOut(good, left, cell, map);
                if (left <= 0) return pieces;
            }
        return pieces - left;
    }

    static int SetOut(ThingDef good, int pieces, IntVec3 cell, Map map)
    {
        int set = 0, stacks = 0;
        foreach (Thing there in cell.GetThingList(map).Where(static thing => thing.def.EverHaulable).ToList())
        {
            stacks++;
            if (there.def != good || there.stackCount >= good.stackLimit || set >= pieces) continue;
            int more = Math.Min(pieces - set, good.stackLimit - there.stackCount);
            Thing top = Make(good, more);
            there.TryAbsorbStack(top, respectStackLimit: true);
            set += more - (top.Destroyed ? 0 : top.stackCount);
            if (!top.Destroyed) top.Destroy();
        }
        for (int room = cell.GetMaxItemsAllowedInCell(map) - stacks; room > 0 && set < pieces; room--)
        {
            int more = Math.Min(pieces - set, good.stackLimit);
            Thing stack = Make(good, more);
            if (!GenPlace.TryPlaceThing(stack, cell, map, ThingPlaceMode.Direct))
            {
                if (!stack.Destroyed) stack.Destroy();
                break;
            }
            set += more;
        }
        return set;
    }

    static Thing Make(ThingDef good, int count)
    {
        Thing stack = ThingMaker.MakeThing(good);
        stack.stackCount = count;
        return stack;
    }

    // ---- The game's calls ----

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        MapRegistry<CompPhobosBeltHead>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapRegistry<CompPhobosBeltHead>.Remove(map, this);
        (state, came, tiles) = (BeltState.Waits, 0f, 0);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Defs.Look(ref asked, "PhobosBeltAsked");
        Scribe_Values.Look(ref state, "PhobosBeltState");
        Scribe_Values.Look(ref came, "PhobosBeltCame");
        Scribe_Values.Look(ref tiles, "PhobosBeltTiles");
    }

    // ---- What the player sees ----

    string Of(string name, params NamedArgument[] args) => Props.line.Texts.Of(name, args);

    public override string CompInspectStringExtra() => state == BeltState.Brings
        ? Of("HeadBrings", PitWords.Tonnes(came * GenDate.HoursPerDay).Named("AMOUNT"), tiles.Named("TILES")) : ("PhobosBelt_Head" + state).Translate(Most.Named("MOST")).Resolve();

    int Most => (Net?.Worker as WorldBeltWorker)?.Figures.mostTiles ?? 0;

    string AskedLabel(ThingDef? good) => good == null ? Of("HeadAny") : Of("HeadOnly", PitWords.Many(good).Named("WHAT"));

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer || Net is not { } net) yield break;
        yield return new Command_PhobosGuided(parent.def)
        {
            defaultLabel = AskedLabel(asked),
            defaultDesc = Of("HeadAskDesc"),
            icon = asked != null ? KitIcons.Or(asked.uiIcon) : KitIcons.Get("Phobos/Industry/UI/BeltGoods", "UI/Designators/Haul"),
            action = () => Find.WindowStack.Add(new FloatMenu(Goods.Prepend(null).Select(good => new FloatMenuOption(AskedLabel(good), () => asked = good)).ToList())),
        };
        yield return WorldLineButtons.Plan(net, Tile, net.PlanRefusal(Tile));
        yield return new Command_Action
        {
            defaultLabel = net.Texts.Of("Open"),
            defaultDesc = net.Texts.Of("OpenDesc"),
            icon = net.Kind.pictures.Window,
            action = () => Window_PhobosWorldLines.Open(net),
        };
    }

    /// <summary>Whatever any kind of pit could send.</summary>
    static IEnumerable<ThingDef?> Goods => PitGround.Kinds.SelectMany(static kind => kind.GetModExtension<PhobosPitExtension>()!.Goods).Distinct();
}
