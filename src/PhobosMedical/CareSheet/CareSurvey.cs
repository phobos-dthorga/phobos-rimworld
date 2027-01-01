using System;
using System.Collections.Generic;
using Phobos.Framework.Debug;
using Phobos.Framework.Kit;
using Phobos.Medical.Care.Rules;
using Phobos.Triage.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Medical.Care;

/// <summary>A row of the sheet: a group of the player's own, or a standing.</summary>
public readonly record struct CareRow(CareGroup? Group, CareStanding Standing)
{
    /// <summary>One number for either, for a list by row.</summary>
    public int Key => Group?.Number ?? -1 - (int)Standing;
}

/// <summary>The people who stand in one place with one order, and why.</summary>
public sealed class CareLine
{
    public PhobosCareOrderDef Order = null!;
    public CareState State;
    public string Why = "";
    public readonly List<Pawn> People = new();
    /// <summary>For somebody no person on the map stands for, such as one of the dead (Medical 0.66.0): what a click on the line does.</summary>
    public Action? Pressed;
    public int Count => People.Count + (Pressed != null ? 1 : 0);
}

/// <summary>What one reading of a map found. Derived, never saved.</summary>
public sealed class CareReading
{
    public Map Map = null!;
    public int Tick;
    /// <summary>The hour of the day there, when it was begun.</summary>
    public int Hour;
    /// <summary>How many of its item each order's doctors may still take, for the orders with just one.</summary>
    public readonly Dictionary<PhobosCareOrderDef, int> Free = new();
    /// <summary>The people here, by row.</summary>
    public readonly Dictionary<int, List<Pawn>> People = new();
    /// <summary>How many of a group are elsewhere, or not colonists or slaves just now.</summary>
    public readonly Dictionary<int, int> Away = new();
    readonly Dictionary<(int Row, PhobosCareOrderDef Order), List<CareLine>> byCell = new();
    readonly Dictionary<PhobosCareOrderDef, List<CareLine>> byOrder = new();
    static readonly List<CareLine> none = new();
    static readonly List<Pawn> nobody = new();

    public IReadOnlyList<CareLine> Lines(int row, PhobosCareOrderDef order) => byCell.TryGetValue((row, order), out List<CareLine>? lines) ? lines : none;

    public IReadOnlyList<CareLine> Lines(PhobosCareOrderDef order) => byOrder.TryGetValue(order, out List<CareLine>? lines) ? lines : none;

    public IReadOnlyList<Pawn> PeopleOf(int row) => People.TryGetValue(row, out List<Pawn>? people) ? people : nobody;

    public void Add(int row, PhobosCareOrderDef order, in CareLook look, Pawn pawn)
    {
        if (look.State == CareState.None) return;
        if (!byCell.TryGetValue((row, order), out List<CareLine>? cell)) byCell[(row, order)] = cell = new List<CareLine>();
        if (!byOrder.TryGetValue(order, out List<CareLine>? all)) byOrder[order] = all = new List<CareLine>();
        AddTo(cell, order, look, pawn);
        AddTo(all, order, look, pawn);
    }

    /// <summary>Somebody who is not among the people of the map: a line of their own, and what a click on it does.</summary>
    public void AddOther(int row, PhobosCareOrderDef order, in CareLook look, Action pressed)
    {
        if (look.State == CareState.None) return;
        if (!byCell.TryGetValue((row, order), out List<CareLine>? cell)) byCell[(row, order)] = cell = new List<CareLine>();
        if (!byOrder.TryGetValue(order, out List<CareLine>? all)) byOrder[order] = all = new List<CareLine>();
        var line = new CareLine { Order = order, State = look.State, Why = look.Why, Pressed = pressed };
        cell.Add(line);
        all.Add(line);
    }

    static void AddTo(List<CareLine> lines, PhobosCareOrderDef order, in CareLook look, Pawn pawn)
    {
        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i].State != look.State || lines[i].Why != look.Why || lines[i].Pressed != null) continue;
            lines[i].People.Add(pawn);
            return;
        }
        var line = new CareLine { Order = order, State = look.State, Why = look.Why };
        line.People.Add(pawn);
        lines.Add(line);
    }

    /// <summary>Everybody the order is still for: those nothing stands in the way of, and those who need the player first.</summary>
    public static int Waiting(IReadOnlyList<CareLine> lines) => Count(lines, CareState.Waits) + Count(lines, CareState.NeedsYou);

    public static int Count(IReadOnlyList<CareLine> lines, CareState state)
    {
        int count = 0;
        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i].State == state) count += lines[i].Count;
        }
        return count;
    }
}

/// <summary>
/// Who waits, and for what (SV163): the page's reading of one map, with the same look the doctors use. It is worked on only while the page is drawn, one person at a time
/// within the kit's share of a frame, and the last whole reading is shown meanwhile.
/// </summary>
public sealed class CareSurvey
{
    /// <summary>How old a reading may grow before the next (authored), in the game's time and, while it is paused, in the player's.</summary>
    const int FreshTicks = 250;
    const float FreshSeconds = 4f;

    readonly KitBudget budget = new();
    readonly List<Pawn> people = new();
    CareReading? next;
    int at;
    float finished = float.NegativeInfinity;

    /// <summary>The last whole reading, or null before the first.</summary>
    public CareReading? Last { get; private set; }

    /// <summary>Goes up with every reading.</summary>
    public int Revision { get; private set; }

    /// <summary>Starts afresh: an answer has changed. The last reading stays on the screen until the new one is whole.</summary>
    public void Afresh()
    {
        budget.Stop();
        next = null;
        finished = float.NegativeInfinity;
        TriagePlanner.ForgetReading();
    }

    /// <summary>Works for this frame's share; call it as the page is painted.</summary>
    public void Run(Map map)
    {
        if (next != null && next.Map != map) Afresh();
        if (Last != null && Last.Map != map) Last = null;
        if (next == null)
        {
            bool old = Last == null || GenTicks.TicksGame - Last.Tick >= FreshTicks || Time.realtimeSinceStartup - finished >= FreshSeconds;
            if (!old) return;
            Begin(map);
        }
        using (PhobosTiming.Measure("care sheet reading"))
        {
            TriagePlanner.BeginReading(map);
            if (!budget.Run()) return;
        }
        Last = next;
        next = null;
        finished = Time.realtimeSinceStartup;
        Revision++;
    }

    void Begin(Map map)
    {
        // Goods may have been moved or forbidden since, even while the game is paused.
        TriagePlanner.ForgetReading();
        next = new CareReading { Map = map, Tick = GenTicks.TicksGame, Hour = GenLocalDate.HourOfDay(map) };
        IReadOnlyList<PhobosCareOrderDef> orders = CareSheet.Orders;
        for (int i = 0; i < orders.Count; i++)
        {
            if (orders[i].Worker.OneItem != null) next.Free[orders[i]] = orders[i].Worker.Free(map);
            orders[i].Worker.Others(next);
        }
        people.Clear();
        people.AddRange(map.mapPawns.AllPawnsSpawned);
        at = 0;
        if (GameComponent_PhobosCareSheet.Current?.Table.Groups.Count > 0) CountAway(map, next);
        budget.Begin(Step, () => people.Count == 0 ? 1f : (float)at / people.Count);
    }

    /// <summary>Those of the player's groups who are on another map, on the road, or in no standing a group serves.</summary>
    static void CountAway(Map map, CareReading reading)
    {
        List<Pawn> all = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive;
        for (int i = 0; i < all.Count; i++)
        {
            Pawn pawn = all[i];
            if (CareSheet.PutIn(pawn) is not { } group || (pawn.Spawned && pawn.Map == map && CareSheet.MayHaveGroup(CareSheet.StandingOf(pawn)))) continue;
            reading.Away.TryGetValue(group.Number, out int away);
            reading.Away[group.Number] = away + 1;
        }
    }

    bool Step()
    {
        if (at >= people.Count) return false;
        Pawn pawn = people[at++];
        if (pawn.Spawned && !pawn.Dead && CareSheet.StandingOf(pawn) is { } standing)
        {
            int row = new CareRow(CareSheet.GroupOf(pawn, standing), standing).Key;
            if (!next!.People.TryGetValue(row, out List<Pawn>? here)) next.People[row] = here = new List<Pawn>();
            here.Add(pawn);
            IReadOnlyList<PhobosCareOrderDef> orders = CareSheet.Orders;
            for (int i = 0; i < orders.Count; i++) next.Add(row, orders[i], LookAt(pawn, orders[i]), pawn);
        }
        return at < people.Count;
    }

    /// <summary>One order's look at one person. A fault in one order leaves its column empty and is logged once, and the others go on.</summary>
    static CareLook LookAt(Pawn pawn, PhobosCareOrderDef order)
    {
        try
        {
            (int answer, CareSource from) = CareSheet.AnswerFor(pawn, order);
            return order.Worker.Look(pawn, answer, from);
        }
        catch (Exception e)
        {
            Log.ErrorOnce(MedicalMod.LogPrefix + " The Healthcare page could not read " + order.defName + ": " + e, order.shortHash ^ 0x43415245);
            return default;
        }
    }
}
