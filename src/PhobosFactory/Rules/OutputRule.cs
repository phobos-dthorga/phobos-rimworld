using System;

namespace Phobos.Factory.Rules;

/// <summary>What should happen to a finished batch at its output cell.</summary>
public enum OutputStep
{
    /// <summary>Pipe System's own output step does it.</summary>
    PipeSystemPlaces,

    /// <summary>There is no room for any of it, so the machine waits and nothing is touched.</summary>
    Wait,

    /// <summary>It goes into every place the cell has, through our own step.</summary>
    FillHopper,
}

/// <summary>
/// What is ours in how a factory batch comes out: filling a deep hopper, leaving a full one alone, and the output limits of the bills
/// we make or raise. Pipe System itself keeps count of what it could not place since its build of 12 Dec 2026, so the rules that kept
/// it from losing or repeating a batch are gone (0.23.2). No game types: this file is compiled into the unit tests too.
/// </summary>
public static class OutputRule
{
    /// <summary>
    /// Who puts a batch down. <paramref name="room"/> is how many more of the thing the cell can take, on its stacks and in its free places;
    /// <paramref name="begunByUs"/> is whether part of this batch went through our step already, which then finishes it wherever it goes, as
    /// only we know which thing it is. A thing made of a material is Pipe System's to make.
    /// </summary>
    public static OutputStep NextStep(int room, bool begunByUs, bool madeFromMaterial, int maxItemsInCell)
    {
        if (room <= 0) return OutputStep.Wait;
        if (begunByUs) return OutputStep.FillHopper;
        return !madeFromMaterial && FillsWholeCell(maxItemsInCell) ? OutputStep.FillHopper : OutputStep.PipeSystemPlaces;
    }

    /// <summary>
    /// Whether an output cell holds several stacks (a deep factory hopper holds four), so a batch that doesn't fit on the stack
    /// already there starts a stack of its own instead of waiting. Pipe System only ever joins the first matching stack on the
    /// cell, so without this a deep hopper took 75 canned soups and then waited with three places empty (owner's report,
    /// 18 Nov 2026). The item's stack limit is unchanged everywhere; only the cell's room is used.
    /// </summary>
    public static bool FillsWholeCell(int maxItemsInCell) => maxItemsInCell > 1;

    /// <summary>
    /// What is still to come of a batch in a save from before 0.23.2, when we kept that count ourselves: ours where we held one, else Pipe
    /// System's. Never the sum: both count the same batch, and Pipe System's is the older, as its step did not run while we held one.
    /// </summary>
    public static int CarriedOver(int pipeSystems, int ours) => ours > 0 ? ours : pipeSystems;

    /// <summary>
    /// The output limit for a generated bill: the wanted one, but never above the item's stack limit, so
    /// Pipe System's "too full (max N units)" names a number the item can reach. At least 1, because 0 tells
    /// Pipe System to drop a blocked batch around the machine instead of waiting.
    /// </summary>
    public static float WaitLimit(float wanted, int stackLimit) => Math.Max(1f, Math.Min(wanted, stackLimit));

    /// <summary>
    /// The output limit for one of VFE Factory's machining bay bills (Factory Additions 0.16.0; the owner's report of 28 Nov 2026, hand-held
    /// radios backing the factory up). VFE gives every one the limit 1, for guns that never stack, so an item that does stack waited with two in
    /// the hopper. Pipe System joins a batch to a stack holding no more than the limit, so the stack limit less one batch fills the stack
    /// exactly. An item that doesn't stack keeps VFE's own limit, and a limit already higher is never lowered.
    /// </summary>
    public static float MachiningLimit(float vfeLimit, int stackLimit, int batch) =>
        stackLimit > batch ? Math.Max(vfeLimit, stackLimit - batch) : vfeLimit;
}
