using System;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Trade that really sailed (the living economy's ST2 and ST3, Framework 0.609.0; docs/development/living-economy-next.md, "Coastal trade by sea").
/// Ships live in the Vehicles assembly and the economy in Radio, which cannot see each other; both see the Framework, so ships raise these and the
/// economy hears them, as road parties do through <see cref="RoadTravellers.Arrived"/>. Nothing here keeps or saves anything.
/// </summary>
public static class SeaTrade
{
    /// <summary>The one reason <see cref="TurnedBack"/> is raised for: waves above what her design was made for. A missing berth or way in is the
    /// colony's harbour, never the port's trade, so it is not raised.</summary>
    public const string TooRough = "TooRough";

    /// <summary>
    /// A ship of <c>from</c> (her home port) traded and sailed on: to another town (<c>to</c>), or from the colony (<c>to</c> null), at the tile she
    /// was at, with the silver she says she carried (0 where she cannot say). A caller's trade with the colony is already counted where the trade
    /// window is (see <see cref="HomePortOf"/>), so for one with <c>to</c> null the economy adds no silver again.
    /// </summary>
    public static Action<Settlement, Settlement?, PlanetTile, double>? Arrived { get; set; }

    /// <summary>A ship of a port set out and turned back, at the tile she was making for, for this reason (a key, never translated text).</summary>
    public static Action<Settlement, PlanetTile, string>? TurnedBack { get; set; }

    /// <summary>LR52: a ship was out in a sea above what she was made for, the first time on this voyage. Her port loses a share of what she
    /// carries (the economy's <c>seaCaughtOutShare</c>).</summary>
    public static Action<WorldObject_PhobosShip>? CaughtOut { get; set; }

    /// <summary>LR52: a sea forecast heard in port held a ship that her own look would have sailed into a sea above her limit. What it spared her
    /// port is the same share of what she carries.</summary>
    public static Action<WorldObject_PhobosShip>? ForecastHeld { get; set; }

    /// <summary>A ship of a port that waited in it for the weather has sailed, or her wait ended otherwise, after this many hours (the owner's card
    /// of 14 Dec 2026, "A wait costs by the hours held"). Her port loses by the hours (the economy's <c>seaHeldDayShare</c>).</summary>
    public static Action<WorldObject_PhobosShip, double>? HeldInPort { get; set; }

    /// <summary>LR66: a ship a coast station's weather radar turned back is home, after this many hours on her way back (the owner's card A of 14 Dec
    /// 2026, "Cost by hours lost"). Her port loses by those hours (the economy's <c>seaHeldDayShare</c>), never more than a trip turned back; such a
    /// turn back raises no <see cref="TurnedBack"/>.</summary>
    public static Action<WorldObject_PhobosShip, double>? WarnedHome { get; set; }

    /// <summary>The home port of a ship's skipper who is trading ashore, or null for anyone else. Set by the Vehicles assembly, so the trade window
    /// credits a caller's trade to the town she sailed from, not the nearest town of her side.</summary>
    public static Func<Pawn, Settlement?>? HomePortOf { get; set; }
}
