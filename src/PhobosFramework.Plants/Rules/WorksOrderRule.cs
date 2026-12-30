using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What sort of unit it is when a whole works is stopped: the later its sort, the later its turn.</summary>
public enum OrderTurn
{
    /// <summary>It works cool: a cell, a pump, a separator.</summary>
    Cool,
    /// <summary>Its heat took hours to raise.</summary>
    Hot,
    /// <summary>The others work by its heat.</summary>
    Heats,
}

/// <summary>
/// The order in which a whole works is stopped or started from a desk (Framework 0.1036.0; docs/development/machines-and-chemistry/running-a-works.md, HM342 and HM343):
/// feeds first, hot units last, and what gives the others their heat last of all; started the other way about. Game-free.
/// </summary>
public static class WorksOrderRule
{
    /// <summary>The hours between one step and the next [A], so what is in the pipes is used up.</summary>
    public const double StepHours = 1;
    /// <summary>A heater set this hot, or hotter, makes a hot unit [A].</summary>
    public const double HotCelsius = 200;

    /// <summary>The setting a unit is stopped by, or -1 for one that has none (a tank).</summary>
    public static int Switch(PlantSpec spec) => spec.controls.FindIndex(control => control.options.Exists(option => option.off));

    /// <summary>What it is stopped to: kept warm where it can be (HM211), so it starts again without hands; else off.</summary>
    public static int Stopped(ControlSpec control)
    {
        int rests = control.options.FindIndex(option => option.rests);
        return rests >= 0 ? rests : control.options.FindIndex(option => option.off);
    }

    public static bool Stands(ControlOption option) => option.off || option.rests;

    public static OrderTurn Turn(PlantSpec spec)
    {
        if (spec.devices.Exists(device => device.kind == ProcessDeviceKind.Main && device.from != "")) return OrderTurn.Heats;
        bool hot = spec.devices.Exists(device => device.kind == ProcessDeviceKind.Burner || (device.kind == ProcessDeviceKind.Heater && device.setCelsius >= HotCelsius))
            || spec.controls.Exists(control => control.options.Exists(option => option.rests));
        return hot ? OrderTurn.Hot : OrderTurn.Cool;
    }

    /// <summary>
    /// The steps of a stop, each the units whose turn it is: by sort, and within a sort by how far down the streams each stands from what the works begins with. A unit
    /// with no switch has no turn. A start is the same, last step first.
    /// </summary>
    /// <param name="turns">Each unit's sort, or null for one with no switch.</param>
    public static List<List<int>> Steps(IReadOnlyList<OrderTurn?> turns, IReadOnlyList<SheetStream> streams)
    {
        int[] down = Down(turns.Count, streams);
        var keyed = new SortedDictionary<(int turn, int down), List<int>>();
        for (int i = 0; i < turns.Count; i++)
        {
            if (turns[i] is not { } turn) continue;
            (int, int) key = ((int)turn, down[i]);
            if (!keyed.TryGetValue(key, out List<int>? step)) keyed[key] = step = new List<int>();
            step.Add(i);
        }
        return new List<List<int>>(keyed.Values);
    }

    /// <summary>How many streams lie between each unit and the first that feeds it, by the longest way; a round of streams is gone round once.</summary>
    static int[] Down(int units, IReadOnlyList<SheetStream> streams)
    {
        var down = new int[units];
        for (int pass = 1; pass < units; pass++)
        {
            bool moved = false;
            foreach (SheetStream stream in streams)
            {
                foreach ((int giver, PortRole gives) in stream.Ends)
                {
                    if (gives != PortRole.Gives) continue;
                    foreach ((int taker, PortRole takes) in stream.Ends)
                    {
                        if (takes != PortRole.Takes || taker == giver || down[taker] > down[giver] || down[giver] >= units - 1) continue;
                        down[taker] = down[giver] + 1;
                        moved = true;
                    }
                }
            }
            if (!moved) break;
        }
        return down;
    }
}
