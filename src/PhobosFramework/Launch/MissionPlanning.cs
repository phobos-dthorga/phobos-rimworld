using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>
/// A mission of one kind while the player is planning it, step by step (Framework 0.873.0; LC84 in docs/development/launch-control.md): what a launch
/// screen shows for it. A kind of mission offers one through <see cref="MissionWorker.NewPlanning"/>, and the Radio's launch control then lists it beside
/// Satellite and Strike, with the same four steps: What for, What, Where to and When. The screen draws the list of loads, the home, the time, the wait and
/// Plan it; this says each step's answer, the whole plan in one sentence, and what the marks in its own picture mean.
/// <para>Only <see cref="Loads"/>, <see cref="WhereAnswer"/> and <see cref="DrawWhere"/> must be given; the rest has a default. Never saved: it lives until
/// the game is closed, and becomes a mission with <see cref="Plan"/>. Change it only through <see cref="Change"/>, so the screen builds its words again.</para>
/// </summary>
public abstract class MissionPlanning
{
    protected MissionPlanning(PhobosMissionKindDef kind)
    {
        Kind = kind;
        LaunchTick = Find.TickManager.TicksAbs;
    }

    public PhobosMissionKindDef Kind { get; }
    /// <summary>The item to launch; null until one is chosen.</summary>
    public ThingDef? Load { get; private set; }
    /// <summary>The home it goes from; null until there is one.</summary>
    public MapParent? Home { get; private set; }
    /// <summary>When it is to launch, in absolute ticks.</summary>
    public long LaunchTick { get; private set; }
    /// <summary>Raised with each change.</summary>
    public int Version { get; private set; }

    public float HoursAway => Math.Max(0f, (LaunchTick - Find.TickManager.TicksAbs) / (float)GenDate.TicksPerHour);

    protected void Change(Action change)
    {
        change();
        Version++;
    }

    public void SetLoad(ThingDef load) => Change(() =>
    {
        Load = load;
        if (Home == null || !Homes().Contains(Home)) Home = Homes().FirstOrDefault();
    });

    public void SetHome(MapParent home) => Change(() => Home = home);
    public void Shift(int hours) => Change(() => LaunchTick = Math.Max(Find.TickManager.TicksAbs, LaunchTick + (long)hours * GenDate.TicksPerHour));

    /// <summary>The items that can go on such a mission.</summary>
    public abstract IEnumerable<ThingDef> Loads();

    /// <summary>The homes it could go from: each of the player's with a launch point that takes its load.</summary>
    public virtual IEnumerable<MapParent> Homes() => Find.Maps
        .Where(map => map.IsPlayerHome && map.Parent != null && LaunchPoints.On(map).Any(point => Load == null || point.CanTake(Load))).Select(static map => map.Parent);

    /// <summary>Whether where it goes from is gone; the screen then lets the whole of it go.</summary>
    public virtual bool Gone => Home is { HasMap: false };

    /// <summary>Called while its steps are shown, before they are drawn: work out here what changes with time.</summary>
    public virtual void Follow() { }

    // ===== What each step answers =====

    /// <summary>The words of its first step, which has no choice of its own.</summary>
    public virtual string Note => Kind.description;

    public virtual string? WhatForAnswer => Kind.LabelCap.Resolve();

    public virtual string? WhatAnswer => Load == null ? null
        : Home == null ? Load.LabelCap.Resolve() : "PhobosMission_PlanWhat".Translate(Load.LabelCap.Named("KIND"), Home.LabelCap.Named("PLACE")).Resolve();

    /// <summary>Where it is to go, in a few words; null until that is chosen.</summary>
    public abstract string? WhereAnswer { get; }

    /// <summary>The whole plan in one sentence.</summary>
    public virtual string Sentence => "PhobosMission_Line".Translate((Load?.LabelCap.Resolve() ?? "?").Named("KIND"), (Home?.LabelCap ?? "?").Named("PLACE"),
        HoursAway.ToString("0.#").Named("HOURS")).Resolve();

    /// <summary>Why it cannot be planned as it stands, as a sentence; null when it can.</summary>
    public virtual string? WhyNot => Load == null ? "PhobosMission_PlanWhatFirst".Translate().Resolve()
        : Home == null ? "PhobosMission_PlanNoHome".Translate(Load.label.Named("KIND")).Resolve()
        : WhereAnswer == null ? "PhobosMission_PlanWhereFirst".Translate().Resolve() : null;

    // ===== Where to =====

    /// <summary>Draws its third step: where it is to go, and a button or a picture to choose it with.</summary>
    public abstract void DrawWhere(Rect rect);

    /// <summary>What each colour and mark in <see cref="DrawWhere"/>'s picture means; the screen draws it under the picture. None: no key.</summary>
    public virtual IReadOnlyList<KitKeyEntry> KeyEntries => Array.Empty<KitKeyEntry>();

    /// <summary>The left and right arrows in its third step; false where they do nothing.</summary>
    public virtual bool Turn(int by) => false;

    /// <summary>Draws it on the game's globe while its steps are shown there.</summary>
    public virtual void DrawOnGlobe() { }

    // ===== Planning it =====

    /// <summary>Gives a new mission what only its kind has, such as its target.</summary>
    protected virtual void Fill(PhobosMission mission) { }

    /// <summary>Plans it as it stands; null when it cannot be.</summary>
    public virtual PhobosMission? Plan(int holdHours, bool order)
    {
        if (WhyNot != null || WorldComponent_PhobosMissions.Current is not { } missions) return null;
        var mission = (PhobosMission)Activator.CreateInstance(Kind.missionClass)!;
        (mission.kind, mission.item, mission.home, mission.tick, mission.holdLimitHours, mission.order) =
            (Kind, Load, Home, Math.Max(LaunchTick, Find.TickManager.TicksAbs), holdHours, order);
        Fill(mission);
        return missions.Add(mission);
    }
}
