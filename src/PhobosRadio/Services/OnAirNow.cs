using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What kind of thing is on the air for a while.</summary>
public enum OnAirKind { Rare, Expedition, Contest, Ship }

/// <summary>
/// One thing on the air for a while (Radio 0.254.0, MC6): its callsign or name, what it is, how long it has left and of how long, where it is
/// (an invalid tile for a contest or a ship overhead), and the ship where it is one.
/// </summary>
public sealed record OnAirItem(OnAirKind Kind, string Call, string What, int TicksLeft, int TicksInAll, PlanetTile Tile, PassingShip? Ship = null)
{
    /// <summary>How much of its time is left, 0 to 1.</summary>
    public float ShareLeft => TicksInAll <= 0 ? 0f : UnityEngine.Mathf.Clamp01(TicksLeft / (float)TicksInAll);

    /// <summary>Whether it is worked on HF, as everything but a ship overhead is.</summary>
    public bool NeedsHf => Kind != OnAirKind.Ship;
}

/// <summary>
/// "On the air now" (Radio 0.254.0, MC6; docs/development/radio-menus-clear.md): everything that comes and goes, in one list, read from where each
/// already keeps it: the rare station (<see cref="RareStations"/>), the DX expedition (<see cref="RadioExpeditions"/>), the contest
/// (<see cref="RadioContests"/>) and the ships over a map (<see cref="OrbitShips"/>). It keeps nothing of its own and saves nothing.
/// <para>Cost: read when a menu opens, or while the calls window is open, once a second; a few fields of four sources.</para>
/// </summary>
public static class OnAirNow
{
    /// <summary>How long a ship overhead is shown as staying, for her bar, when she stays longer: the game does not keep how long she came for.</summary>
    const int ShipTicksShown = GenDate.TicksPerDay;

    /// <summary>What is on the air now for a map: what lasts the shortest first, the rare station, then the expedition, the contest and the ships.</summary>
    public static List<OnAirItem> For(Map map)
    {
        var items = new List<OnAirItem>();
        int now = Find.TickManager.TicksGame;
        if (RareStations.OnAir is { } rare && rare.TicksLeft > 0)
            items.Add(new OnAirItem(OnAirKind.Rare, rare.Call, rare.KindText, rare.TicksLeft,
                System.Math.Max(rare.TicksLeft, RareStations.MaxHours * GenDate.TicksPerHour), rare.Tile));
        if (RadioExpeditions.Current is { OnAir: true } dx)
            items.Add(new OnAirItem(OnAirKind.Expedition, dx.Call, "PhobosRadioCallsWin_KindExpedition".Translate(dx.Place.Named("PLACE")).Resolve(),
                dx.EndsTick - now, dx.EndsTick - dx.StartsTick, dx.Tile));
        if (RadioContests.Current is { OnAir: true } contest)
            items.Add(new OnAirItem(OnAirKind.Contest, contest.Label.CapitalizeFirst(), "PhobosRadioCallsWin_KindContest".Translate(contest.Contacts.Named("COUNT")).Resolve(),
                contest.EndsTick - now, contest.EndsTick - contest.StartsTick, PlanetTile.Invalid));
        foreach (PassingShip ship in OrbitShips.Over(map))
            if (!ship.Departed)
                items.Add(new OnAirItem(OnAirKind.Ship, OrbitShips.CallOf(ship), ship.GetCallLabel(), ship.ticksUntilDeparture,
                    System.Math.Max(ship.ticksUntilDeparture, ShipTicksShown), PlanetTile.Invalid, ship));
        return items;
    }

    /// <summary>Whether anything worked on HF is on the air now: a rare station, an expedition or a contest.</summary>
    public static bool AnyOnHf =>
        RareStations.OnAir is { TicksLeft: > 0 } || RadioExpeditions.Current is { OnAir: true } || RadioContests.Current is { OnAir: true };
}
