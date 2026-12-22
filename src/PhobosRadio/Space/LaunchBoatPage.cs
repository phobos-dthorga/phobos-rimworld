using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Launch;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What launch control's page about a boat shows (slice lc-s7, LC24 to LC30 in docs/development/launch-control.md, Radio 0.541.0): her lamps, where her
/// plans are worked from, her patrol box, whether her standing order is sealed, what leaves her tubes next and in which order, and what her last loud noise
/// gave away. Everything about her comes from <see cref="IPhobosLaunchBoat"/>; this puts it in words. A service: it reads, and the window draws.
/// <para>What her sealed order says is hers to open: the page never tells it, and nobody aboard can know whether a noise was heard, so it never says.</para>
/// <para>Cost: nothing until her page is shown. Shown, every <see cref="LaunchBoard.ReadEvery"/> ticks: her lamps (one walk over her crew, one over her
/// holed compartments) and her missions once; her box's outline is built once as it changes.</para>
/// </summary>
public sealed class LaunchBoatPage
{
    readonly List<KitLamp> lamps = new();
    readonly List<PhobosMission> next = new();
    readonly List<(ThingDef Load, int Count, double ReachKm)> strikes = new();
    int readTick = -99999;

    /// <summary>The boat shown, or null.</summary>
    public Thing? Boat { get; private set; }

    /// <summary>What she says of herself; null once she is gone.</summary>
    public IPhobosLaunchBoat? Her => PatrolBoxes.BoatOf(Boat);

    public IReadOnlyList<KitLamp> Lamps => lamps;
    /// <summary>What leaves her next, in the order it leaves: by its time, and at one time as <see cref="MissionWorker.OrderAtOnce"/> says.</summary>
    public IReadOnlyList<PhobosMission> Next => next;
    /// <summary>The kinds of missile aboard, with how many and how far each reaches.</summary>
    public IReadOnlyList<(ThingDef Load, int Count, double ReachKm)> Strikes => strikes;

    /// <summary>Her sealed order in words, never what it says.</summary>
    public string SealedText { get; private set; } = "";
    /// <summary>Where her plans are worked from, and how far she is from her box.</summary>
    public string PlaceText { get; private set; } = "";
    /// <summary>What her last loud noise gave away.</summary>
    public string ExposureText { get; private set; } = "";
    /// <summary>Whether somebody may still know of her from that noise.</summary>
    public bool Exposed { get; private set; }

    /// <summary>The player's boats that have a page, of those the board found.</summary>
    public static List<Thing> WithPage(IEnumerable<Thing> boats) => boats.Where(static boat => boat.Faction == Faction.OfPlayer && PatrolBoxes.BoatOf(boat) != null).ToList();

    public void Stale() => readTick = -99999;

    /// <summary>Shows a boat, and reads her again where due. False once she is gone.</summary>
    public bool Read(Thing? boat)
    {
        int now = Find.TickManager.TicksGame;
        if (boat != Boat) Stale();
        Boat = boat;
        if (boat == null || Her is not { } her) return false;
        if (now - readTick < LaunchBoard.ReadEvery && now >= readTick) return true;
        readTick = now;
        lamps.Clear();
        foreach (BoatLamp lamp in her.Lamps()) lamps.Add(new KitLamp(lamp.Label, (KitLampState)lamp.State, lamp.Why));
        ReadMissions(boat);
        strikes.Clear();
        foreach (IGrouping<ThingDef, IPhobosLaunchPoint> kind in LaunchPoints.Of(boat).Where(static point => point.Held != null).GroupBy(static point => point.Held!))
            if (PhobosLaunchLoadExtension.Of(kind.Key) is { kind: LaunchLoadKind.Strike } figures)
                strikes.Add((kind.Key, kind.Sum(point => her.CountIn(point.Slot)), figures.reachKm));
        SealedText = SealedWords(her, now);
        PlaceText = PlaceWords(her);
        (ExposureText, Exposed) = ExposureWords(her, now);
        if (Seen.Wants("radio.launch-control-boat", boat)) Seen.Note("radio.launch-control-boat", boat, string.Join(", ", lamps.Select(static lamp => lamp.Label + " " + lamp.State)));
        string sealing = her.Sealed.State.ToString();
        if (Seen.Wants("radio.launch-control-boat-order", boat, sealing)) Seen.Note("radio.launch-control-boat-order", boat, SealedText, sealing);
        if (Exposed && Seen.Wants("radio.launch-control-boat-loud", boat)) Seen.Note("radio.launch-control-boat-loud", boat, ExposureText);
        return true;
    }

    void ReadMissions(Thing boat)
    {
        next.Clear();
        if (WorldComponent_PhobosMissions.Current is not { } missions) return;
        next.AddRange(missions.Missions.Where(mission => mission.hull == boat && mission.kind != null).OrderBy(static mission => mission.tick).ThenBy(static mission => mission.kind!.Worker.OrderAtOnce(mission)));
    }

    /// <summary>Whether what leaves at place <paramref name="at"/> in <see cref="Next"/> leaves together with the one before it.</summary>
    public bool WithLast(int at) => at > 0 && next[at].tick == next[at - 1].tick;

    static string SealedWords(IPhobosLaunchBoat her, int now)
    {
        (SealedOrder state, int written) = her.Sealed;
        if (state == SealedOrder.None) return "PhobosLaunchCtl_SealedNone".Translate().Resolve();
        if (state == SealedOrder.Open) return "PhobosLaunchCtl_SealedOpen".Translate().Resolve();
        if (written < 0) return "PhobosLaunchCtl_SealedUnknownDay".Translate().Resolve();
        float east = her.LaunchTile.Valid ? Find.WorldGrid.LongLatOf(her.LaunchTile).x : 0f;
        return "PhobosLaunchCtl_Sealed".Translate(GenDate.DateFullStringAt(written + (long)Find.TickManager.TicksAbs - now, new Vector2(east, 0f)).Named("DATE")).Resolve();
    }

    static string PlaceWords(IPhobosLaunchBoat her)
    {
        if (her.Patrol is not { } box) return "PhobosLaunchCtl_BoxNone".Translate().Resolve();
        if (!her.LaunchTile.Valid) return "PhobosLaunchCtl_BoxNowhere".Translate().Resolve();
        return box.Holds(her.LaunchTile) ? "PhobosLaunchCtl_BoxInside".Translate().Resolve()
            : "PhobosLaunchCtl_BoxAway".Translate(MissileOrders.Km(her.LaunchTile, her.PatrolMiddle).ToString("#,0").Named("KM")).Resolve();
    }

    static (string, bool) ExposureWords(IPhobosLaunchBoat her, int now)
    {
        if (her.Exposure is not { } loud) return ("PhobosLaunchCtl_LoudNone".Translate().Resolve(), false);
        NamedArgument known = Math.Max(0, loud.KnownUntil - now).ToStringTicksToPeriod().Named("KNOWN"), km = loud.HeardWithinKm.ToString("#,0").Named("KM");
        return ((now < loud.LoudUntil ? "PhobosLaunchCtl_LoudNow".Translate(Math.Max(0, loud.LoudUntil - now).ToStringTicksToPeriod().Named("TIME"), km, known)
            : "PhobosLaunchCtl_LoudBefore".Translate(Math.Max(0, now - loud.LoudAt).ToStringTicksToPeriod().Named("TIME"), known)).Resolve(), true);
    }

    // ===== Her patrol box on either map =====

    static PatrolBox? outlined;
    static List<KitGlobeLine> outline = new();

    /// <summary>A box's outline, built once as the box changes.</summary>
    public static IReadOnlyList<KitGlobeLine> Outline(PatrolBox box)
    {
        if (outlined == box) return outline;
        outlined = box;
        return outline = PatrolBoxes.Outline(box, KitColours.Good);
    }
}
