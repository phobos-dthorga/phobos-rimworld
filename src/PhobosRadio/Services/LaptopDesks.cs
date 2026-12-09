using System.Collections.Generic;
using Phobos.Framework.Items;
using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using Phobos.Radio.UI;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Marks a thing as a laptop (Radio 0.364.0; docs/development/radio-pocket-computers.md, PT1): a screen and keys that make a mail desk of the radios
/// its carrier has. Its battery is D'thorga Framework's <see cref="CompPhobosCarriedBattery"/>, on the same Def.</summary>
public class CompProperties_PhobosLaptop : CompProperties
{
    public CompProperties_PhobosLaptop() => compClass = typeof(CompPhobosLaptop);
}

public class CompPhobosLaptop : ThingComp
{
    public CompPhobosCarriedBattery? Battery => parent.TryGetComp<CompPhobosCarriedBattery>();
}

/// <summary>A laptop that is a place's mail desk now: who carries it, and the radios they call from.</summary>
public sealed record LaptopDesk(Pawn Carrier, CompPhobosLaptop Laptop, List<RelayNode> Ends);

/// <summary>
/// A laptop as a mail desk (Radio 0.364.0; docs/development/radio-pocket-computers.md, slice 1, PT1 to PT3; the owner's card of 10 Dec 2026: "at camp").
/// At a place of the player's with no working radio station (a camp above all: <see cref="WorldPlaces.PlayersPlace"/>), a colonist who carries a laptop
/// with charge, and wears or carries a radio, is a desk: the mail window opens there, and the mail goes by that person's radios, as it would by a
/// station's. The laptop is the screen; the radio's own modem sends, so mail under way goes on while the laptop is shut [A].
/// A caravan on the move is no place: its laptop waits until it makes camp (the owner's card, 10 Dec 2026).
/// <para>Text needs neither hearing nor speech, so a colonist who cannot talk works the mail here (half of PT8).</para>
/// <para>Cost: a look over the free colonists of a place with no station, once a rare tick when asked (kept in <see cref="desks"/>); and once
/// every <see cref="LookTicks"/>, while the mail window is open on such a place, its laptop's battery.</para>
/// </summary>
public static class LaptopDesks
{
    /// <summary>How often the open window's laptop is drawn on, in ticks: with the mail's own look, which calls it.</summary>
    public const int LookTicks = SatelliteMail.LookTicks;

    static readonly TickCache<Map, LaptopDesk?> desks = new(GenTicks.TickRareInterval, 16);
    static readonly Dictionary<Map, int> signatures = new();
    static int warnedId = -1;

    /// <summary>Goes up whenever a place gains or loses its laptop desk, or the desk's radios change: what caches of a home's ends key on.</summary>
    public static int Version { get; private set; }

    /// <summary>The laptop desk at a place now, or null: none where a powered station stands, as that is the desk.</summary>
    public static LaptopDesk? At(Map? map) => map == null || !WorldPlaces.PlayersPlace(map) || SatelliteMail.StationWorks(map) ? null : desks.Get(map, static m => Search(m));

    /// <summary>The ends mail goes by at a place's laptop desk: none without one.</summary>
    public static List<RelayNode> Ends(Map map) => At(map)?.Ends ?? None;

    static readonly List<RelayNode> None = new();

    static LaptopDesk? Search(Map map)
    {
        LaptopDesk? found = null;
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            if (!Able(pawn) || Carried(pawn) is not { } laptop || laptop.Battery is { MayRun: false }) continue;
            List<RelayNode> ends = CaravanRadios.EndsFrom(Gear(pawn), map.Tile, map.Parent.LabelCap, map, atRest: true);
            if (ends.Count == 0) continue;
            if (found == null || ends.Count > found.Ends.Count) found = new LaptopDesk(pawn, laptop, ends);
        }
        int signature = found == null ? 0 : Gen.HashCombineInt(found.Carrier.thingIDNumber, found.Ends.Count);
        if (!signatures.TryGetValue(map, out int before) || before != signature)
        {
            signatures[map] = signature;
            Version++;
        }
        return found;
    }

    /// <summary>Whether somebody can work a laptop: awake, not downed, with hands. Hearing and speech are not needed.</summary>
    public static bool Able(Pawn pawn) =>
        pawn.Faction == Faction.OfPlayer && pawn.RaceProps.Humanlike && !pawn.Dead && !pawn.Downed && pawn.Awake()
        && pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation);

    /// <summary>The laptop somebody carries in their inventory, the fullest first, or null.</summary>
    public static CompPhobosLaptop? Carried(Pawn pawn)
    {
        if (pawn.inventory == null) return null;
        CompPhobosLaptop? best = null;
        foreach (Thing thing in pawn.inventory.innerContainer)
            if (thing.TryGetComp<CompPhobosLaptop>() is { } laptop && (best == null || (laptop.Battery?.Share ?? 1f) > (best.Battery?.Share ?? 1f))) best = laptop;
        return best;
    }

    /// <summary>The radios a person has: worn, then carried.</summary>
    static IEnumerable<Thing> Gear(Pawn pawn)
    {
        if (pawn.apparel != null)
            foreach (Apparel worn in pawn.apparel.WornApparel) yield return worn;
        if (pawn.inventory != null)
            foreach (Thing thing in pawn.inventory.innerContainer) yield return thing;
    }

    /// <summary>
    /// Why this person's laptop cannot open the mail now, or null. In the order a player would put it right: where they are, whether there is
    /// a station (then the station is the desk), the battery, their hands, a radio.
    /// </summary>
    public static string? Refusal(Pawn pawn)
    {
        if (Carried(pawn) is not { } laptop) return "PhobosRadioLaptop_NoLaptop".Translate().Resolve();
        if (pawn.Map is not { } map || !WorldPlaces.PlayersPlace(map)) return "PhobosRadioLaptop_NotAtPlace".Translate().Resolve();
        if (laptop.Battery is { MayRun: false }) return "PhobosFramework_BatteryFlat".Translate().Resolve();
        if (!Able(pawn)) return "PhobosRadioLaptop_NotAble".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        if (SatelliteMail.StationWorks(map)) return null;
        if (CaravanRadios.EndsFrom(Gear(pawn), map.Tile, map.Parent.LabelCap, map, atRest: true).Count == 0)
            return "PhobosRadioLaptop_NoRadio".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        return null;
    }

    /// <summary>Opens the mail at the person's place: at its station where one works, or at the laptop.</summary>
    public static void Open(Pawn pawn)
    {
        if (Refusal(pawn) is { } why)
        {
            Messages.Message(why, pawn, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Map map = pawn.Map;
        desks.Empty();
        Window_RadioMail.Open(map);
        if (Seen.Wants("radio.laptop.opened", pawn)) Seen.Note("radio.laptop.opened", pawn, map.Parent.Label, SatelliteMail.StationWorks(map) ? "station" : "laptop");
    }

    /// <summary>
    /// The open mail window's laptop, drawn on for the ticks since the last look (from the mail's game component). At its floor it is shut, the window closes and
    /// a message says why; low, it warns once (the shared rule, "stored charge is never flattened by surprise").
    /// </summary>
    public static void Look()
    {
        if (Find.WindowStack?.WindowOfType<Window_RadioMail>() is not { } window || At(window.Home) is not { Laptop.Battery: { } battery } desk) return;
        bool runs = battery.Use(LookTicks / (float)GenDate.TicksPerHour);
        if (Seen.Wants("radio.laptop.drawn", desk.Laptop.parent))
            Seen.Note("radio.laptop.drawn", desk.Laptop.parent, values: new[] { new KeyValuePair<string, double>("share", battery.Share) });
        if (!runs)
        {
            window.Close();
            desks.Empty();
            Messages.Message("PhobosRadioLaptop_Shut".Translate(desk.Carrier.LabelShort.Named("PAWN")), desk.Carrier, MessageTypeDefOf.NegativeEvent);
            if (Seen.Wants("radio.laptop.shut", desk.Laptop.parent)) Seen.Note("radio.laptop.shut", desk.Laptop.parent);
            return;
        }
        if (battery.Low && warnedId != desk.Laptop.parent.thingIDNumber)
        {
            warnedId = desk.Laptop.parent.thingIDNumber;
            Messages.Message("PhobosRadioLaptop_Low".Translate(desk.Carrier.LabelShort.Named("PAWN"), battery.HoursLeft.ToString("0").Named("HOURS")), desk.Carrier, MessageTypeDefOf.CautionInput);
        }
        else if (!battery.Low && warnedId == desk.Laptop.parent.thingIDNumber) warnedId = -1;
    }
}
