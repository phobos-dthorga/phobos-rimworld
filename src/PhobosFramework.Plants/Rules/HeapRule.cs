using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>One good at a stockyard, in stacks: on the heap, at the loading end, how many the player wants lying ready, and whether its storage is ticked.</summary>
public readonly record struct GoodHere(int InHeap, int Outside, int Ready, bool Ticked);

/// <summary>What one look does with a good, in stacks: how many should lie ready, how many go onto the heap, how many come off it.</summary>
public readonly record struct HeapMoves(int Ready, int TakeIn, int LayOut);

/// <summary>
/// A stockyard's heap and its loading end, game-free (HM252 to HM254 and HM256 of docs/development/machines-and-chemistry/heavy-lifts.md). One rule: a few stacks of each
/// good lie ready at the end, and anything more goes onto the heap. Every figure is authored.
/// </summary>
public static class HeapRule
{
    public const int Bays = 4;
    /// <summary>The most stacks lying ready in all, so the other places are free for haulers and trucks after every look.</summary>
    public const int MostReady = 8;
    public const int UsualReady = 2;
    public static readonly IReadOnlyList<int> ReadyChoices = new[] { 0, 1, 2, 4 };
    /// <summary>Goods lying elsewhere are called for only while the heap has this much room, kg: enough for what several haulers bring at once.</summary>
    public const double CallsWhile = 500;
    /// <summary>How far over its limit the heap may go when a surplus stack is pushed onto it to make a place for a good that is short, kg: more than the whole loading end holds.</summary>
    public const double OverForSwaps = 4000;

    /// <summary>How many more of a good weighing so much each fit.</summary>
    public static int RoomFor(double capacityKg, double heldKg, double eachKg) =>
        eachKg <= 0 ? 0 : (int)Math.Floor(Math.Max(0, capacityKg - heldKg) / eachKg + 1e-6);

    public static bool CallsForMore(double capacityKg, double heldKg) => capacityKg - heldKg >= CallsWhile;

    public static int Stacks(int count, int stackLimit) => count <= 0 ? 0 : (int)(((long)count + Math.Max(1, stackLimit) - 1) / Math.Max(1, stackLimit));

    /// <summary>Shares places out one stack at a time, so no good shuts another out.</summary>
    public static int[] Share(int places, IReadOnlyList<int> wants)
    {
        var given = new int[wants.Count];
        bool gave = true;
        while (places > 0 && gave)
        {
            gave = false;
            for (int i = 0; i < wants.Count && places > 0; i++)
            {
                if (given[i] >= wants[i]) continue;
                given[i]++;
                places--;
                gave = true;
            }
        }
        return given;
    }

    /// <summary>What one look does. A good that is not ticked is only put out; while the yard is emptied every good is, over all the places. Room by weight is the caller's.</summary>
    public static HeapMoves[] Plan(IReadOnlyList<GoodHere> goods, bool emptying, int places)
    {
        var wants = new int[goods.Count];
        for (int i = 0; i < wants.Length; i++)
        {
            int all = goods[i].InHeap + goods[i].Outside;
            wants[i] = emptying ? all : Math.Min(goods[i].Ticked ? Math.Max(0, goods[i].Ready) : MostReady, all);
        }
        int[] ready = Share(emptying ? places : Math.Min(MostReady, places), wants);
        var moves = new HeapMoves[wants.Length];
        for (int i = 0; i < moves.Length; i++)
            moves[i] = new HeapMoves(ready[i], emptying || !goods[i].Ticked ? 0 : Math.Max(0, goods[i].Outside - ready[i]), Math.Min(goods[i].InHeap, Math.Max(0, ready[i] - goods[i].Outside)));
        return moves;
    }

    /// <summary>How many surplus stacks must go onto the heap to make places for the goods that are short.</summary>
    public static int PlacesToFree(int free, int shortOf) => Math.Max(0, shortOf - Math.Max(0, free));

    /// <summary>The lowest place nobody has, or -1.</summary>
    public static int LowestFree(IReadOnlyCollection<int> taken)
    {
        for (int place = 0; place < Bays; place++)
        {
            bool has = false;
            foreach (int each in taken) has |= each == place;
            if (!has) return place;
        }
        return -1;
    }

    /// <summary>The loading cells from the footprint's lowest corner: the middle of the edge behind the yard. Facing 0 north, 1 east, 2 south, 3 west; width and height as it lies.</summary>
    public static IEnumerable<(int x, int z)> LoadingEnd(int width, int height, int facing, int cells)
    {
        bool sideways = facing is 1 or 3;
        int from = ((sideways ? height : width) - cells) / 2;
        for (int i = 0; i < cells; i++)
            yield return facing switch { 0 => (from + i, 0), 1 => (0, from + i), 2 => (from + i, height - 1), _ => (width - 1, from + i) };
    }

    // ---- Coal that warms (HM256) ----

    /// <summary>Builders turn it from here, an alert names it from there, and at 1 it smoulders.</summary>
    public const double TurnsAt = 0.6, AlertAt = 0.8;
    public const double BurnsADay = 0.05;
    /// <summary>One builder turns this many tonnes in an hour's work.</summary>
    public const double TonnesAnHour = 10;
    /// <summary>What is left warm of a smouldering heap that has gone out by itself.</summary>
    public const double AfterGoingOut = 0.99;

    /// <summary>1 at 20 C; a quarter at freezing and below; at most 1.75.</summary>
    public static double TemperatureFactor(double celsius) => Math.Clamp(0.25 + 0.0375 * celsius, 0.25, 1.75);

    /// <summary>A heap of the least tonnes or more warms; a smaller one cools as fast.</summary>
    public static double Warm(double warmed, double tonnes, double leastTonnes, double daysToCatch, double celsius, double days)
    {
        double step = days * TemperatureFactor(celsius) / Math.Max(1, daysToCatch);
        return Math.Clamp(tonnes >= leastTonnes ? warmed + step : warmed - step, 0, 1);
    }

    /// <summary>Fresh coal cools the heap by its share.</summary>
    public static double WithFresh(double warmed, int held, int added) => (long)held + added <= 0 ? 0 : warmed * held / ((double)held + added);

    /// <summary>Digging some out lets air in: it cools by the share taken.</summary>
    public static double WithTaken(double warmed, int held, int taken) => held <= 0 ? 0 : warmed * Math.Max(0, held - taken) / held;

    public static double DaysToCatch(double warmed, double daysToCatch, double celsius) => Math.Max(0, 1 - warmed) * daysToCatch / TemperatureFactor(celsius);

    /// <summary>A builder's days to turn it: an hour for each ten tonnes, half of a day being worked (StagedBuildRule's share).</summary>
    public static double TurningDays(double tonnes) => Math.Max(0, tonnes) / TonnesAnHour / 12.0;
}
