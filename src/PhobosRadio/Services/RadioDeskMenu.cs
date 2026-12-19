using System;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Services;

/// <summary>
/// A radio desk's right-click option for a selected colonist (Signals and Society 0.526.2, the owner's card rv-merge-desk-menus of 20 Dec
/// 2026), beside <see cref="RadioDeskCall"/>: asks <see cref="RadioRoutes.AtDesk"/>, and shows its refusal greyed out with the label, or else
/// offers the label and orders the job at the desk. The rare station, the contest, the expedition, moonbounce, meteor scatter, SSTV and the
/// ship hails each built this by themselves. Presentation only: the click delegates to the colonist's own job queue. Held by the code
/// guard "radio-desk-menu".
/// </summary>
public static class RadioDeskMenu
{
    /// <summary>
    /// The option: greyed with why when <paramref name="refused"/> (the feature's own refusal, asked first) or the desk refuses; else it
    /// orders the job <paramref name="job"/> makes, made when clicked (null orders nothing: a Def another part may not load).
    /// </summary>
    public static FloatMenuOption Option(Pawn pawn, Thing desk, CallNeeds needs, string label, Func<Job?> job, string? refused = null) =>
        Shown(pawn, label, refused ?? Refusal(pawn, desk, needs), job);

    /// <summary>The option for a refusal already asked once for several options (<see cref="Refusal"/>).</summary>
    public static FloatMenuOption Shown(Pawn pawn, string label, string? refused, Func<Job?> job) => Shown(label, refused, () =>
    {
        if (job() is { } made) pawn.jobs.TryTakeOrderedJob(made, JobTag.Misc);
    });

    /// <summary>The option with an order of its own, for a job that needs something set around it as it is taken (SSTV's picture).</summary>
    public static FloatMenuOption Shown(string label, string? refused, Action order) =>
        refused != null ? new FloatMenuOption(label + ": " + refused, null) : new FloatMenuOption(label, order);

    /// <summary>Why this colonist cannot make the call from this desk now, or null: for a menu with several options that asks once.</summary>
    public static string? Refusal(Pawn pawn, Thing desk, CallNeeds needs) => RadioRoutes.AtDesk(pawn, desk, needs);
}
