using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Phobos.Framework.Computing;
using Phobos.Framework.Machines;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A computer on the data network as a radio desk (Radio 0.467.0; docs/development/remote-mail-and-data.md, slice 1, RMD2 to RMD8; the owner's
/// cards of 14 Dec 2026, "A full desk, voice too" and "Every desktop carries voice"). A desktop with a seat, running, on a network that has a
/// working radio station as its way out (the station's gateway port), is a desk: mail, faction calls, the radio watch and the desk errands
/// work from it. The call still goes out through the station: its radio, its antennas and its margin decide it, and it takes one of that
/// station's channels (channels are capacity, never physics). A desk whose station loses power, whose cable is cut or whose switch is off
/// falls silent, and says which.
/// <para>Cost: nothing per tick. A desktop's answer is one walk of its own network's ports in the data net's kept graph, kept a game second,
/// asked when a menu opens, a desk is chosen, or the net's pass counts a call at it.</para>
/// </summary>
public static class NetworkDesks
{
    /// <summary>How long a desktop's answer is kept (authored: a game second, as the radio net's own pass).</summary>
    const int KeptTicks = 60;

    sealed class Answer
    {
        public int At = -1;
        public string? Refused;
        public readonly List<Thing> WaysOut = new();
    }

    static readonly ConditionalWeakTable<Thing, Answer> kept = new();

    /// <summary>Whether a thing is a computer on the data network with a seat (not a station or a switch).</summary>
    public static bool IsDesktop(Thing thing) => thing.def.hasInteractionCell && StoreComputers.Is(thing);

    /// <summary>Whether a desk works now: a station by its power, a desktop by its network and the station it goes out through.</summary>
    public static bool Works(Thing desk) => IsDesktop(desk) ? Refusal(desk) == null : RadioFlare.Works(desk);

    /// <summary>Why a desktop is not a radio desk now, or null: off, on no network, no station on its network, or that station off the air.</summary>
    public static string? Refusal(Thing desktop) => Look(desktop).Refused;

    /// <summary>The working radio stations a desktop's network goes out through, in the network's order; empty when it is not a desk now.</summary>
    public static IReadOnlyList<Thing> WaysOut(Thing desktop) => Look(desktop).WaysOut;

    /// <summary>
    /// The station whose channel a call at this desk takes: the desk itself for a station; for a desktop, the first of its ways out with a local
    /// voice channel free, else the first (which then says it is busy); the desktop itself when it has none.
    /// </summary>
    public static Thing StationFor(Thing desk)
    {
        if (!IsDesktop(desk) || desk.Map is not { } map) return desk;
        IReadOnlyList<Thing> ways = WaysOut(desk);
        if (ways.Count == 0) return desk;
        RadioNet net = RadioNet.For(map);
        for (int i = 0; i < ways.Count; i++)
            if (net.DeskHasRoom(ways[i])) return ways[i];
        return ways[0];
    }

    /// <summary>The stations a desktop's call may go out from: each way out and the stations it passes calls to, without repeats.</summary>
    public static List<Thing> Carriers(Thing desktop)
    {
        var found = new List<Thing>();
        IReadOnlyList<Thing> ways = WaysOut(desktop);
        for (int i = 0; i < ways.Count; i++)
            foreach (Thing station in RadioRoutes.Carriers(ways[i]))
                if (!found.Contains(station)) found.Add(station);
        return found;
    }

    /// <summary>Every desktop on this map that is a radio desk now.</summary>
    public static IEnumerable<Thing> On(Map map)
    {
        if (map.GetComponent<MapComponent_PhobosDataNet>() is not { } dataNet) yield break;
        IReadOnlyList<CompPhobosDataPort> ports = dataNet.Ports;
        for (int i = 0; i < ports.Count; i++)
        {
            Thing thing = ports[i].parent;
            if (thing.Spawned && thing.Map == map && IsDesktop(thing) && Refusal(thing) == null) yield return thing;
        }
    }

    /// <summary>Notes a desktop used as a desk (a call, an errand, the watch), with the station it went out through.</summary>
    public static void NoteUse(Thing desktop, Thing station, string variant)
    {
        if (Seen.Wants("radio.network-desk-use", desktop, variant)) Seen.Note("radio.network-desk-use", desktop, station.LabelShort, variant);
    }

    /// <summary>The desktop's pane line: the station it goes out through, or the one thing it waits for.</summary>
    public static string Line(Thing desktop)
    {
        if (Refusal(desktop) is { } why) return "PhobosNetworkDesk_Waits".Translate(why.Named("WHY")).Resolve();
        return "PhobosNetworkDesk_Through".Translate(StationFor(desktop).LabelShort.Named("STATION")).Resolve();
    }

    static Answer Look(Thing desktop)
    {
        Answer answer = kept.GetOrCreateValue(desktop);
        int now = Phobos.Framework.GameNow.Ticks();
        if (answer.At >= 0 && now - answer.At < KeptTicks) return answer;
        answer.At = now;
        answer.WaysOut.Clear();
        answer.Refused = Settle(desktop, answer.WaysOut);
        if (answer.Refused == null && Seen.Wants("radio.network-desk", desktop))
            Seen.Note("radio.network-desk", desktop, answer.WaysOut[0].LabelShort);
        return answer;
    }

    static string? Settle(Thing desktop, List<Thing> waysOut)
    {
        if (!desktop.Spawned || desktop.Map is not { } map) return "PhobosNetworkDesk_Off".Translate().Resolve();
        if (desktop.TryGetComp<CompPhobosMachine>() is { } machine && (!machine.Running || machine.Shed))
            return "PhobosNetworkDesk_Off".Translate().Resolve();
        if (desktop.TryGetComp<CompPhobosDataPort>() is not { } port || map.GetComponent<MapComponent_PhobosDataNet>() is not { } dataNet)
            return "PhobosNetworkDesk_NoNetwork".Translate().Resolve();
        if (port.Network(out _) is not { } network) return "PhobosNetworkDesk_NoNetwork".Translate().Resolve();
        Thing? down = null;
        foreach (CompPhobosDataPort other in dataNet.On(network))
        {
            if (other.Props.kind != DataDeviceKind.Gateway || other.parent.TryGetComp<CompRadio>() is not { Props.isStation: true }) continue;
            if (RadioFlare.Works(other.parent)) waysOut.Add(other.parent);
            else down ??= other.parent;
        }
        if (waysOut.Count > 0) return null;
        return down != null
            ? "PhobosNetworkDesk_StationDown".Translate(down.LabelShort.Named("STATION")).Resolve()
            : "PhobosNetworkDesk_NoStation".Translate().Resolve();
    }
}
