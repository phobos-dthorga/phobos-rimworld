using System.Collections.Generic;
using Phobos.Radio.Physics;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Services;

/// <summary>
/// Quiet hours for a telescope (Radio 0.193.0; docs/development/radio-huge-telescopes.md, HL11): between two hours of the day every powered workbench on the map is held switched off, so its
/// motors and ovens make no noise. Afterwards each goes on again, unless the player has said it should stay off meanwhile.
/// </summary>
public static class QuietHours
{
    /// <summary>The hours offered: none, and some stretches of the night and day.</summary>
    public static readonly (int From, int To)[] Choices = { (0, 0), (22, 6), (20, 8), (0, 12), (12, 0), (0, 24) };

    public static MapComponent_PhobosTelescopes? For(Map map) => map.GetComponent<MapComponent_PhobosTelescopes>();

    public static bool Running(Map map) => For(map) is { Quiet: true };

    public static bool Covers(int from, int to, int hour) => from != to && (from < to ? hour >= from && hour < to : hour >= from || hour < to);

    public static string Text(int from, int to) => from == to ? "PhobosRadioTelescope_QuietNone".Translate().Resolve()
        : to - from == 24 ? "PhobosRadioTelescope_QuietAlways".Translate().Resolve()
        : "PhobosRadioTelescope_QuietFromTo".Translate(from.Named("FROM"), to.Named("TO")).Resolve();

    /// <summary>Somebody who cooks at a powered stove now, while nobody has asked for quiet, or null.</summary>
    public static Pawn? Cook(Map map)
    {
        if (Running(map)) return null;
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
            if (pawn.CurJobDef == JobDefOf.DoBill && pawn.CurJob.GetTarget(TargetIndex.A).Thing is Building_WorkTable { def.building.isMealSource: true } stove
                && stove.GetComp<CompPowerTrader>() is { PowerOn: true } && !pawn.pather.Moving) return pawn;
        return null;
    }

    /// <summary>What lifts the noise at a telescope the most, the loudest first, each with its share of all of it, 0 to 1.</summary>
    public static void Loudest(Map map, IntVec3 cell, double mhz, int most, List<(Building Machine, double Share)> into) =>
        RadioNet.For(map).Noise.LoudestFew(cell, RadioMod.Settings.metresPerCell, mhz, most, into);
}

/// <summary>
/// A map's quiet hours, and the places where rocks will land (Radio 0.193.0).
/// <para>Saved: the hours and which benches are held off. Cost: two comparisons a tick; every 250 ticks of quiet hours, one walk over the map's workbenches; a ring a frame for each rock on its
/// way.</para>
/// </summary>
public class MapComponent_PhobosTelescopes : MapComponent
{
    int from, to;
    List<Thing> held = new();

    public MapComponent_PhobosTelescopes(Map map) : base(map) { }

    public int From => from;
    public int To => to;
    public int Held => held.Count;
    /// <summary>Only while a telescope stands here: with it gone, its benches go on again.</summary>
    public bool Quiet => QuietHours.Covers(from, to, GenLocalDate.HourOfDay(map)) && Telescopes.StandsOn(map);

    public void Set(int fromHour, int toHour)
    {
        (from, to) = (fromHour, toHour);
        Look();
    }

    public override void MapComponentTick()
    {
        if (from == to && held.Count == 0) return;
        if (Find.TickManager.TicksGame % 250 == 93) Look();
    }

    void Look()
    {
        if (!Quiet)
        {
            Release();
            return;
        }
        int before = held.Count;
        foreach (Thing thing in map.listerThings.ThingsInGroup(ThingRequestGroup.PotentialBillGiver))
        {
            if (thing is not Building_WorkTable { Faction.IsPlayer: true } bench || held.Contains(bench) || bench.GetComp<CompPowerTrader>() == null) continue;
            if (bench.GetComp<CompFlickable>() is not { SwitchIsOn: true } flick || flick.WantsFlick() || InUse(bench)) continue;
            flick.SwitchIsOn = false;
            held.Add(bench);
        }
        if (held.Count > before && Seen.Wants("radio.telescope-quiet")) Seen.Note("radio.telescope-quiet", held[^1], held.Count + " benches held off");
    }

    /// <summary>Somebody stands at it and works: they finish what they began, and the next look takes it.</summary>
    bool InUse(Building_WorkTable bench) =>
        bench.InteractionCell.InBounds(map) && bench.InteractionCell.GetFirstPawn(map) is { CurJob: { } job } && job.def == JobDefOf.DoBill && job.targetA.Thing == bench;

    /// <summary>The benches held off go on again, also one that was packed up or flown away meanwhile.</summary>
    void Release()
    {
        foreach (Thing thing in held)
            // Switched off by us and still wanted on: a player who has meanwhile switched it off keeps it so.
            if (thing is { Destroyed: false } && thing.TryGetComp<CompFlickable>() is { SwitchIsOn: false } flick && flick.WantsFlick()) flick.SwitchIsOn = true;
        held.Clear();
    }

    public override void MapRemoved()
    {
        base.MapRemoved();
        Release();
    }

    public override void MapComponentUpdate()
    {
        if (SkyRocks.Coming.Count > 0 && Find.CurrentMap == map && !RimWorld.Planet.WorldRendererUtility.WorldSelected) SkyRocks.DrawFor(map);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref from, "PhobosQuietFrom");
        Scribe_Values.Look(ref to, "PhobosQuietTo");
        Scribe_Collections.Look(ref held, "PhobosQuietHeld", LookMode.Reference);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        held ??= new List<Thing>();
        held.RemoveAll(thing => thing == null);
    }
}

/// <summary>
/// The huge telescopes' game: cleared for each game, saved and moved on (Radio 0.193.0).
/// <para>Cost: one modulo a tick; with no telescope, nothing else but a count read every 250 ticks.</para>
/// </summary>
public class GameComponent_PhobosTelescopes : GameComponent
{
    public GameComponent_PhobosTelescopes(Game game)
    {
        Telescopes.Clear();
        TelescopeFinds.Clear();
        OddSignal.Clear();
        SkyRocks.Clear();
        TelescopeGuests.Clear();
        TelescopeSenders.Clear();
        TelescopeMarket.Clear();
        TelescopeTales.Clear();
        // Radio 0.200.0: the over-the-horizon radar's sites, which name themselves as they are spawned.
        OverHorizon.Clear();
    }

    public override void GameComponentUpdate() => TelescopeSenders.DrawRings();

    public override void GameComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now % 250 != 61) return;
        SkyRocks.Look();
        TelescopeSenders.Look();
        TelescopeMarket.Look();
        if (now % GenDate.TicksPerHour != 61 + 250 * 3) return;
        Telescopes.Hourly();
        OddSignal.Hourly();
        TelescopeTales.Hourly();
    }

    public override void ExposeData()
    {
        Telescopes.ExposeData();
        TelescopeFinds.ExposeData();
        OddSignal.ExposeData();
        SkyRocks.ExposeData();
        TelescopeGuests.ExposeData();
        TelescopeSenders.ExposeData();
        TelescopeMarket.ExposeData();
    }
}
