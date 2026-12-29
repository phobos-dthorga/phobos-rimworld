using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Defs;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Launch;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>The figures of a port call by a boat with missiles, and the beliefs that mind her (Framework 0.980.0). One Def; the first loaded wins.</summary>
public class PhobosPortCallRulesDef : PhobosRulesDef
{
    public PortCallFigures figures = new();

    /// <summary>The memes of a faith whose towns receive no ship with nuclear arms (WM30). Another mod may add its own.</summary>
    public List<MemeDef> memes = new();
}

/// <summary>A boat with missiles called at a town that is not her side's (Framework 0.980.0). <paramref name="Warmed"/>: it was worth goodwill, the first in a year.</summary>
public sealed record PortCall(Settlement Town, Pawn Boat, bool Warmed);

/// <summary>A town refused a boat with missiles (Framework 0.980.0): which way she answered, and why it minds, as a sentence that names it.</summary>
public sealed record PortRefusal(Settlement Town, Pawn Boat, PortDoor Door, string Why);

/// <summary>
/// Boats with missiles at other sides' ports (Framework 0.980.0; WM26 to WM31 in docs/development/strategic-submarine-world.md): she calls where any convoy may visit. She is
/// seen there, which tells that side she exists and where she is until a day after she sails; she warms the town once a year; and a side whose ground is still hot from a nuclear
/// strike on it or near it, or whose faith puts nature first, asks what she carries, and refuses her for what she says or will not say. Every reason is read from the world.
/// <para>A boat counts by what her tubes can take (<see cref="KnownArms.Launchers"/>), whoever built her. Another side's boats call nowhere: none sail yet.</para>
/// <para>Saved in the part store's record, so a save never names this class. Cost: a look at each of the colony's convoys once an hour; a visit's button asks about the boats in
/// one convoy, and why a side minds is worked out once an hour at most.</para>
/// </summary>
public static class PortCalls
{
    const string Key = "PhobosFramework.PortCalls";

    public static event Action<PortCall>? Called;
    public static event Action<PortRefusal>? Refused;

    /// <summary>Whether a convoy lies at a port against its will: that is no call. Set by the vehicle part, which holds boats.</summary>
    public static Predicate<Caravan>? HeldThere { get; set; }

    static PortCallFigures F => Rules.figures;

    static PhobosPortCallRulesDef Rules => PhobosRulesDef.Current<PhobosPortCallRulesDef>();

    static PartRecord? Record => GameComponent_PhobosPartStore.Record(Key);

    static int Now => Find.TickManager.TicksGame;

    /// <summary>Called once, as the world part starts.</summary>
    internal static void Register() => GameComponent_PhobosPartStore.Every(GenDate.TicksPerHour, "Calls at other sides' ports", Hour);

    // ---- Why a side minds (WM30) ----

    readonly record struct Minds(PortGrudge Grudge, string Place, string Town);

    static readonly TickCache<int, Minds> minds = new(GenDate.TicksPerHour, 128);

    static Minds MindsOf(Faction host) => minds.Get(host.loadID, _ => WorkOut(host));

    static Minds WorkOut(Faction host)
    {
        string? struck = WorldFallout.StruckAt(host);
        (string Burst, Settlement Town)? under = struck == null ? WorldFallout.LayOver(host) : null;
        bool faith = host.ideos?.PrimaryIdeo is { } ideo && Rules.memes.Any(meme => meme != null && ideo.HasMeme(meme));
        return new Minds(PortCallRule.Grudge(struck != null, under != null, faith), struck ?? under?.Burst ?? "", under?.Town.Label ?? "");
    }

    /// <summary>Forgets why sides mind, so it is read again at once: a strike has just been kept.</summary>
    internal static void Changed() => minds.Empty();

    /// <summary>Why this side's towns receive no ship with nuclear arms, as a sentence with no full stop; null where they do not mind.</summary>
    public static string? WhyMinds(Settlement town)
    {
        if (town.Faction is not { } host) return null;
        Minds why = MindsOf(host);
        return why.Grudge switch
        {
            PortGrudge.Struck => "PhobosPort_MindsStruck".Translate(town.Label.Named("TOWN"), why.Place.Named("PLACE")).Resolve(),
            PortGrudge.UnderFallout => "PhobosPort_MindsFallout".Translate(town.Label.Named("TOWN"), why.Place.Named("PLACE"), why.Town.Named("OVER")).Resolve(),
            PortGrudge.Faith => "PhobosPort_MindsFaith".Translate(town.Label.Named("TOWN"), host.ideos.PrimaryIdeo.name.Named("FAITH")).Resolve(),
            _ => null,
        };
    }

    // ---- Whether she is received ----

    /// <summary>The boats with missiles in a convoy.</summary>
    static IEnumerable<Pawn> BoatsIn(Caravan caravan) => caravan.PawnsListForReading.Where(static pawn => LaunchPoints.HullOf(pawn) != null && KnownArms.Launchers(pawn) > 0);

    /// <summary>How a side's ports stand to her now. Never <see cref="PortDoor.Under"/>: that is a matter of where she lies.</summary>
    public static PortDoor DoorOf(Pawn boat, Faction host) =>
        PortCallRule.Door(MindsOf(host).Grudge != PortGrudge.None, KnownArms.WordOf(host, boat).Loads, SaidNothing(boat, host));

    /// <summary>The boat of a convoy that keeps it from visiting a town, and how; null where nothing of ours stands in the way.</summary>
    public static (Pawn Boat, PortDoor Door)? Barred(Caravan? caravan, Settlement? town)
    {
        if (caravan?.Faction is not { } side || town?.Faction is not { } host || host == side || HeldThere?.Invoke(caravan) == true) return null;
        bool there = caravan.Tile == town.Tile;
        foreach (Pawn boat in BoatsIn(caravan))
        {
            PortDoor door = DoorOf(boat, host);
            if (door == PortDoor.Open && there && LaunchPoints.HullOf(boat) is { HiddenFromAbove: true }) door = PortDoor.Under;
            if (door != PortDoor.Open) return (boat, door);
        }
        return null;
    }

    /// <summary>Why a convoy cannot visit a town, for a greyed order; null where nothing of ours stands in the way.</summary>
    public static string? WhyNot(Caravan? caravan, Settlement? town) => Barred(caravan, town) is { } bar ? Words(town!, bar.Boat, bar.Door) : null;

    static string Words(Settlement town, Pawn boat, PortDoor door)
    {
        NamedArgument vehicle = boat.LabelShort.Named("VEHICLE");
        return door == PortDoor.Under ? "PhobosPort_Under".Translate(vehicle, town.Label.Named("TOWN")).Resolve()
            : (door switch { PortDoor.Nuclear => "PhobosPort_Nuclear", PortDoor.Silent => "PhobosPort_Silent", _ => "PhobosPort_Asks" })
                .Translate((WhyMinds(town) ?? town.Label).Named("MINDS"), vehicle).Resolve();
    }

    // ---- What she carries (WM29) ----

    static bool SaidNothing(Pawn boat, Faction host)
    {
        if (Record is not { } record) return false;
        List<int> boats = record.Ints("silentBoat"), sides = record.Ints("silentSide"), ticks = record.Ints("silentTick");
        int lastAtHome = LaunchPoints.HullOf(boat)?.LastAtHome ?? ArmsWord.NotKnown;
        for (int i = 0; i < boats.Count && i < sides.Count && i < ticks.Count; i++)
            if (boats[i] == boat.thingIDNumber && sides[i] == host.loadID) return PortCallRule.StillHolds(ticks[i], lastAtHome);
        return false;
    }

    static void NoteSilence(Pawn boat, Faction host, bool silent)
    {
        if (Record is not { } record) return;
        List<int> boats = record.Ints("silentBoat"), sides = record.Ints("silentSide"), ticks = record.Ints("silentTick");
        for (int i = Math.Min(boats.Count, Math.Min(sides.Count, ticks.Count)) - 1; i >= 0; i--)
        {
            if (boats[i] != boat.thingIDNumber || sides[i] != host.loadID) continue;
            boats.RemoveAt(i);
            sides.RemoveAt(i);
            ticks.RemoveAt(i);
        }
        if (!silent) return;
        boats.Add(boat.thingIDNumber);
        sides.Add(host.loadID);
        ticks.Add(Now);
    }

    /// <summary>Her people declare what she carries, truthfully, and that side knows it until she has been home again.</summary>
    public static void Declare(Settlement town, Pawn boat)
    {
        if (town.Faction is not { } host) return;
        NoteSilence(boat, host, silent: false);
        LoadsKnown loads = KnownArms.LoadsOf(boat);
        KnownArms.Learn(host, boat, KnowledgeDefOf.PhobosFramework_WayDeclared, told: true, loads: loads);
        Answered(town, boat, loads.ToString());
    }

    /// <summary>Her people neither confirm nor deny it, as navies have answered: a side that minds refuses her for that alone.</summary>
    public static void SayNothing(Settlement town, Pawn boat)
    {
        if (town.Faction is not { } host) return;
        NoteSilence(boat, host, silent: true);
        KnownArms.Learn(host, boat, KnowledgeDefOf.PhobosFramework_WayDeclared, told: true);
        Answered(town, boat, "silent");
    }

    static void Answered(Settlement town, Pawn boat, string how)
    {
        if (Seen.Wants("framework.port-asked", boat, how)) Seen.Note("framework.port-asked", boat, town.Label, how);
        PortDoor door = DoorOf(boat, town.Faction);
        var look = new LookTargets(new GlobalTargetInfo(town));
        if (door is not (PortDoor.Nuclear or PortDoor.Silent))
        {
            Messages.Message("PhobosPort_Welcome".Translate(town.Label.Named("TOWN"), boat.LabelShort.Named("VEHICLE")).Resolve(), look, MessageTypeDefOf.PositiveEvent, historical: false);
            return;
        }
        string why = WhyMinds(town) ?? "";
        Messages.Message("PhobosPort_Refused".Translate(town.Label.Named("TOWN"), boat.LabelShort.Named("VEHICLE")).Resolve(), look, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("framework.port-refused", boat, door.ToString())) Seen.Note("framework.port-refused", boat, town.Label + ": " + MindsOf(town.Faction).Grudge, door.ToString());
        Tell(() => Refused?.Invoke(new PortRefusal(town, boat, door, why)), town);
    }

    static void Tell(Action listeners, Settlement town)
    {
        try
        {
            listeners();
        }
        catch (Exception error)
        {
            FrameworkMod.Logger.Error("What follows a call at " + town.Label + " failed in a listener; the game carries on. " + error);
        }
    }

    // ---- The call (WM26 to WM28) ----

    static void Hour()
    {
        foreach (Caravan caravan in Find.WorldObjects.Caravans.Where(static caravan => caravan.IsPlayerControlled).ToList()) Look(caravan);
        Sailed();
    }

    /// <summary>The town at whose quay a convoy lies, received or not: another side's, and no enemy's. A held boat makes no call.</summary>
    static Settlement? QuayOf(Caravan caravan) => !caravan.pather.Moving && HeldThere?.Invoke(caravan) != true
        && Find.WorldObjects.SettlementAt(caravan.Tile) is { Faction: { } host, Visitable: true } town && host != caravan.Faction ? town : null;

    /// <summary>Looks at a convoy that may lie at a port: each boat with missiles in it is seen there, and the first look at one that is received is her call.</summary>
    public static void Look(Caravan caravan)
    {
        if (Record is not { } record || QuayOf(caravan) is not { Faction: { } host } town) return;
        bool received = Barred(caravan, town) == null;
        foreach (Pawn boat in BoatsIn(caravan).ToList())
        {
            if (LaunchPoints.HullOf(boat) is { HiddenFromAbove: true }) continue;
            // Seen from the quay: that she exists, her hatches, and where she is, until a day after the last hour she lay there.
            KnownArms.Locate(host, boat, KnowledgeDefOf.PhobosFramework_WaySeenInPort, told: true, KnownArms.Counted(boat), Now + Mathf.RoundToInt(F.knownHours * GenDate.TicksPerHour));
            if (received && Came(record, boat, town)) Call(town, boat, record);
        }
    }

    /// <summary>Notes that a boat lies at a town's quay. False where it was noted already.</summary>
    static bool Came(PartRecord record, Pawn boat, Settlement town)
    {
        List<int> boats = record.Ints("inPortBoat"), towns = record.Ints("inPortTown");
        int at = boats.IndexOf(boat.thingIDNumber);
        if (at >= 0 && at < towns.Count && towns[at] == town.ID) return false;
        if (at >= 0) Forget(record, at);
        boats.Add(boat.thingIDNumber);
        towns.Add(town.ID);
        return true;
    }

    /// <summary>A boat given back where she was held did not come to call: she makes one there only once she has sailed and come again.</summary>
    public static void NoCallHere(Caravan caravan)
    {
        if (Record is not { } record || QuayOf(caravan) is not { } town) return;
        foreach (Pawn boat in BoatsIn(caravan).ToList()) Came(record, boat, town);
    }

    static void Forget(PartRecord record, int at)
    {
        record.Ints("inPortBoat").RemoveAt(at);
        if (at < record.Ints("inPortTown").Count) record.Ints("inPortTown").RemoveAt(at);
    }

    /// <summary>Boats that have sailed since: their next call is a new one.</summary>
    static void Sailed()
    {
        if (Record is not { } record || record.Ints("inPortBoat") is not { Count: > 0 } boats) return;
        List<int> towns = record.Ints("inPortTown");
        var there = new HashSet<(int, int)>();
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
            if (QuayOf(caravan) is { } town)
                foreach (Pawn boat in BoatsIn(caravan)) there.Add((boat.thingIDNumber, town.ID));
        for (int i = boats.Count - 1; i >= 0; i--)
            if (i >= towns.Count || !there.Contains((boats[i], towns[i]))) Forget(record, i);
    }

    static void Call(Settlement town, Pawn boat, PartRecord record)
    {
        List<int> warmTowns = record.Ints("warmTown"), warmTicks = record.Ints("warmTick");
        int at = warmTowns.IndexOf(town.ID);
        bool warms = PortCallRule.Warms(at >= 0 && at < warmTicks.Count ? warmTicks[at] : null, Now, Mathf.RoundToInt(F.daysBetween * GenDate.TicksPerDay));
        if (warms)
        {
            if (at < 0)
            {
                warmTowns.Add(town.ID);
                warmTicks.Add(Now);
            }
            else warmTicks[at] = Now;
        }
        Messages.Message("PhobosPort_Called".Translate(boat.LabelShort.Named("VEHICLE"), town.Label.Named("TOWN"), town.Faction.Name.Named("FACTION")).Resolve(),
            new LookTargets(new GlobalTargetInfo(town)), warms ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NeutralEvent, historical: false);
        if (warms) town.Faction.TryAffectGoodwillWith(boat.Faction, F.goodwill, canSendMessage: true, canSendHostilityLetter: false, PortCallDefOf.PhobosPort_Call);
        if (Seen.Wants("framework.port-call", boat, warms ? "warmed" : "again")) Seen.Note("framework.port-call", boat, town.Label + ", " + town.Faction.Name, warms ? "warmed" : "again");
        Tell(() => Called?.Invoke(new PortCall(town, boat, warms)), town);
    }

    /// <summary>The line a convoy shows while a boat with missiles in it is at a port, or why she is not received there; null elsewhere.</summary>
    public static string? InspectLine(Caravan caravan)
    {
        if (!caravan.IsPlayerControlled || QuayOf(caravan) is not { } town || BoatsIn(caravan).FirstOrDefault() is not { } boat) return null;
        return WhyNot(caravan, town) ?? "PhobosPort_Lies".Translate(boat.LabelShort.Named("VEHICLE"), town.Label.Named("TOWN"), town.Faction.Name.Named("FACTION")).Resolve();
    }
}

[DefOf]
public static class PortCallDefOf
{
    public static HistoryEventDef PhobosPort_Call = null!;

    static PortCallDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(PortCallDefOf));
}
