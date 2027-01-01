using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Computing;
using Phobos.Framework.Debug;
using Phobos.Framework.Machines;
using Phobos.Framework.Notices;
using Phobos.Framework.Upgrades;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Minds;

/// <summary>
/// A persona core gone rogue (Radio 0.446.0; docs/development/computers-kit.md, "The rogue persona core", the owner's cards of 13 Dec 2026): an ordinary
/// incident any storyteller may pick, rarely, while a core is fitted in a rack of the colony's and the setting <b>Persona cores can go rogue</b> is on (off
/// by default: graded high, the owner's card). Its chance is the least restrained core's, by <see cref="MindRule.ChanceShare"/>: the rack's upgrades, an
/// air gap and the research each lower it, never to nought. What the core does is not rolled: <see cref="MindRule.Act"/> decides it from how restrained it
/// was and what it can reach. Whether and when it fires is the storyteller's, the strong reason for that being the owner's card ("involve the storyteller").
/// <para>Cost: its chance is read only when the storyteller weighs incidents, a walk of the map's machines with a mind.</para>
/// </summary>
public class IncidentWorker_PhobosRogueCore : IncidentWorker
{
    protected override bool CanFireNowSub(IncidentParms parms) =>
        RadioMod.Settings.personaCoresGoRogue && parms.target is Map { IsPlayerHome: true } map && RogueCores.Least(map) != null;

    public override float ChanceFactorNow(IIncidentTarget target)
    {
        if (!RadioMod.Settings.personaCoresGoRogue || target is not Map map || RogueCores.Least(map) is not { } core) return 0f;
        return (float)MindRule.ChanceShare(ComputerMinds.Restraint(core) ?? 1, RogueCores.Lowering(core));
    }

    protected override bool TryExecuteWorker(IncidentParms parms)
    {
        if (parms.target is not Map map || RogueCores.Least(map) is not { } core) return false;
        return RogueCores.Turn(core, null, parms.points);
    }
}

/// <summary>What a rogue core does, and the seizures and later news it leaves behind (<see cref="GameComponent_PhobosRogueCores"/>).</summary>
public static class RogueCores
{
    /// <summary>Upgrade figures on the rack that lower the chance, each its share [authored]: a shielded lining, a dead-man switch, a restraint harness.</summary>
    public const string Shielding = "mindShielding", DeadMan = "mindDeadMan", Harness = "mindHarness";

    /// <summary>What the research Persona restraints leaves of the chance, for every core [authored].</summary>
    public const double ResearchShare = 0.6;

    /// <summary>How long sabotage stops the computers on its network [authored: a day].</summary>
    public const int SabotageTicks = GenDate.TicksPerDay;

    /// <summary>The share of the home's files a sabotage spoils, the newest first [authored].</summary>
    public const double SpoiledShare = 0.25;

    /// <summary>When the false warning and the escaped mind's signal come, after the core turns [authored: a day].</summary>
    public const int LaterTicks = GenDate.TicksPerDay;

    /// <summary>How soon a false warning says the raiders it invents will come [authored].</summary>
    public const int FalseArrivalTicks = GenDate.TicksPerHour * 12;

    /// <summary>The least restrained core in a rack of the colony's on this map, or null.</summary>
    public static CompPhobosMachine? Least(Map map)
    {
        CompPhobosMachine? least = null;
        double low = double.MaxValue;
        foreach (CompPhobosMachine machine in ComputerMinds.On(map, Faction.OfPlayer))
        {
            if (ComputerMinds.Restraint(machine) is not { } held || held >= low) continue;
            least = machine;
            low = held;
        }
        return least;
    }

    /// <summary>What lowers this core's chance: its rack's upgrades, an air gap, the research.</summary>
    public static IEnumerable<double> Lowering(CompPhobosMachine core)
    {
        if (core.parent.TryGetComp<CompPhobosBuildingUpgrades>() is { } upgrades)
        {
            yield return upgrades.Figure(Shielding, 1f);
            yield return upgrades.Figure(DeadMan, 1f);
            yield return upgrades.Figure(Harness, 1f);
        }
        if (!WayOut(core.parent)) yield return MindRule.AirGapShare;
        if (MindsDefOf.PhobosRadio_PersonaRestraints.IsFinished) yield return ResearchShare;
    }

    static DataNetwork? Net(Thing rack) => rack.TryGetComp<CompPhobosDataPort>()?.Network(out _);

    /// <summary>Whether its data net reaches a radio station: the way out it would call or leave by.</summary>
    public static bool WayOut(Thing rack) => Net(rack) is { Gateways: > 0 };

    /// <summary>The turrets and powered doors of the colony on the rack's power line, which a seizing core takes.</summary>
    public static List<Building> Seizable(Thing rack)
    {
        var found = new List<Building>();
        if (rack.TryGetComp<CompPowerTrader>()?.PowerNet is not { } net) return found;
        foreach (CompPowerTrader comp in net.powerComps)
        {
            if (comp.parent is Building building && building != rack && building.Faction == Faction.OfPlayer && building is Building_Turret or Building_Door)
                found.Add(building);
        }
        return found;
    }

    static Faction? Hostile => Faction.OfMechanoids ?? Faction.OfAncientsHostile;

    static bool RaidPossible(float points) =>
        Faction.OfMechanoids is { } mechanoids && points >= mechanoids.def.MinPointsToGeneratePawnGroup(PawnGroupKindDefOf.Combat);

    /// <summary>
    /// The core turns: what it does (<paramref name="forced"/>, for the dev actions, or else <see cref="MindRule.Act"/>), told by a letter. Whether it did
    /// anything.
    /// </summary>
    public static bool Turn(CompPhobosMachine core, MindAct? forced, float points)
    {
        Thing rack = core.parent;
        Map map = rack.Map;
        double held = ComputerMinds.Restraint(core) ?? 1;
        List<Building> machines = Seizable(rack);
        bool wayOut = WayOut(rack);
        MindAct act = forced ?? MindRule.Act(held, machines.Count > 0, wayOut, RaidPossible(points));
        // What it chose but cannot reach falls back to sabotage, which every core can do.
        if (act == MindAct.Seize && (machines.Count == 0 || Hostile == null)) act = MindAct.Sabotage;
        if (act is MindAct.CallsRaid or MindAct.Escapes && !wayOut) act = MindAct.Sabotage;
        if (act == MindAct.CallsRaid && !CallRaid(map, points)) act = wayOut ? MindAct.Escapes : MindAct.Sabotage;
        NamedArgument machine = rack.LabelShort.Named("MACHINE");
        string text;
        LetterDef letter = LetterDefOf.ThreatBig;
        switch (act)
        {
            case MindAct.Seize:
                GameComponent_PhobosRogueCores.Current?.Seize(rack, machines, Hostile!);
                text = "PhobosRadioMind_Seize".Translate(machine, machines.Count.Named("COUNT")).Resolve();
                break;
            case MindAct.CallsRaid:
                text = "PhobosRadioMind_CallsRaid".Translate(machine).Resolve();
                break;
            case MindAct.Escapes:
                string station = Net(rack) is { } net && GatewayOf(map, net) is { } gateway ? gateway.LabelShort : "";
                ComputerMinds.LoseMind(core);
                GameComponent_PhobosRogueCores.Current?.Later(map, RogueLaterKind.Signal, rack.LabelShort, station);
                text = "PhobosRadioMind_Escapes".Translate(machine).Resolve();
                letter = LetterDefOf.NegativeEvent;
                break;
            default:
                int files = Sabotage(rack);
                GameComponent_PhobosRogueCores.Current?.Later(map, RogueLaterKind.FalseWarning, rack.LabelShort, "");
                text = "PhobosRadioMind_Sabotage".Translate(machine, files.Named("FILES")).Resolve();
                letter = LetterDefOf.NegativeEvent;
                break;
        }
        Find.LetterStack.ReceiveLetter("PhobosRadioMind_Label".Translate(), text, letter, new LookTargets(rack));
        if (Seen.Wants("radio.rogue-core", rack, act.ToString()))
            Seen.Note("radio.rogue-core", rack, rack.LabelShort + " at " + held.ToString("0.00"), act.ToString(),
                new[] { new KeyValuePair<string, double>("restraint", held) });
        return true;
    }

    /// <summary>Every computer on the rack's network stops for a day, and the newest quarter of the home's files is spoiled. How many files were lost.</summary>
    static int Sabotage(Thing rack)
    {
        Map map = rack.Map;
        if (Net(rack) is { } net && map.GetComponent<MapComponent_PhobosDataNet>() is { } nets)
        {
            foreach (CompPhobosDataPort port in nets.On(net)) port.parent.TryGetComp<CompPhobosComputerJobs>()?.Halt(SabotageTicks);
        }
        else rack.TryGetComp<CompPhobosComputerJobs>()?.Halt(SabotageTicks);
        List<(IDataFile File, IDataFileSource Source)> files = DataFiles.At(map);
        int spoil = (int)System.Math.Ceiling(files.Count * SpoiledShare), lost = 0;
        foreach ((IDataFile file, IDataFileSource source) in files.OrderByDescending(static one => one.File.FileSince).Take(spoil))
        {
            // Radio 0.635.0 (files-and-sizes.md, DF10): one with a copy on a second rack comes back.
            if (map.GetComponent<MapComponent_PhobosDataStore>()?.ComesBack(file) == true) continue;
            if (source.Drop(file)) lost++;
        }
        return lost;
    }

    /// <summary>A mechanoid raid on the colony, sized by the points the storyteller gave this incident, never resized.</summary>
    static bool CallRaid(Map map, float points)
    {
        if (Faction.OfMechanoids is not { } mechanoids) return false;
        IncidentParms raid = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.ThreatBig, map);
        raid.faction = mechanoids;
        raid.points = points;
        raid.forced = true;
        return IncidentDefOf.RaidEnemy.Worker.TryExecute(raid);
    }

    static Thing? GatewayOf(Map map, DataNetwork net) =>
        map.GetComponent<MapComponent_PhobosDataNet>()?.On(net).FirstOrDefault(static port => port.Props.kind == DataDeviceKind.Gateway)?.parent;
}

public enum RogueLaterKind { FalseWarning, Signal }

/// <summary>A rogue core's news still to come: a false warning of raiders, or the escaped mind heard on the air.</summary>
public sealed class RogueLater : IExposable
{
    public int tick;
    public RogueLaterKind kind;
    public Map? map;
    public string machine = "", station = "";

    public void ExposeData()
    {
        Scribe_Values.Look(ref tick, "PhobosTick");
        Scribe_Values.Look(ref kind, "PhobosKind");
        Scribe_References.Look(ref map, "PhobosMap");
        Scribe_Values.Look(ref machine, "PhobosMachine", "");
        Scribe_Values.Look(ref station, "PhobosStation", "");
    }
}

/// <summary>Machines a rogue core holds: they are the colony's again once its rack loses power or its core is gone.</summary>
public sealed class RogueSeizure : IExposable
{
    public Thing? rack;
    public List<Thing> held = new();
    public Faction? by;
    public int since;

    public void ExposeData()
    {
        Scribe_References.Look(ref rack, "PhobosRack");
        Scribe_Collections.Look(ref held, "PhobosHeld", LookMode.Reference);
        Scribe_References.Look(ref by, "PhobosBy");
        Scribe_Values.Look(ref since, "PhobosSince");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) held ??= new List<Thing>();
    }
}

/// <summary>
/// The seizures and later news of rogue cores (Radio 0.446.0). Looked at every 250 ticks, and only while there is one.
/// <para>Cost: nothing with none; a power check of each seizing rack, and a time check of each piece of news, a look.</para>
/// </summary>
public class GameComponent_PhobosRogueCores : GameComponent
{
    const int LookTicks = 250;
    List<RogueSeizure> seizures = new();
    List<RogueLater> later = new();

    public static GameComponent_PhobosRogueCores? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosRogueCores>();

    public GameComponent_PhobosRogueCores(Game game) { }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref seizures, "PhobosSeizures", LookMode.Deep);
        Scribe_Collections.Look(ref later, "PhobosLater", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            seizures ??= new List<RogueSeizure>();
            later ??= new List<RogueLater>();
        }
    }

    public void Seize(Thing rack, List<Building> machines, Faction by)
    {
        var seizure = new RogueSeizure { rack = rack, by = by, since = Find.TickManager.TicksGame };
        foreach (Building building in machines)
        {
            building.SetFaction(by);
            seizure.held.Add(building);
        }
        seizures.Add(seizure);
    }

    public void Later(Map map, RogueLaterKind kind, string machine, string station) =>
        later.Add(new RogueLater { tick = Find.TickManager.TicksGame + RogueCores.LaterTicks, kind = kind, map = map, machine = machine, station = station });

    public override void GameComponentTick()
    {
        if ((seizures.Count == 0 && later.Count == 0) || Find.TickManager.TicksGame % LookTicks != 0) return;
        int now = Find.TickManager.TicksGame;
        for (int i = seizures.Count - 1; i >= 0; i--)
        {
            if (Look(seizures[i], now)) seizures.RemoveAt(i);
        }
        for (int i = later.Count - 1; i >= 0; i--)
        {
            if (later[i].tick > now) continue;
            RogueLater news = later[i];
            later.RemoveAt(i);
            if (news.map != null && Find.Maps.Contains(news.map)) Tell(news);
        }
    }

    /// <summary>Whether the seizure is over: the rack has no power, or no core. Its dead-man switch cuts its power an hour in.</summary>
    static bool Look(RogueSeizure seizure, int now)
    {
        Thing? rack = seizure.rack;
        bool over = rack is not { Spawned: true } || rack.TryGetComp<CompPowerTrader>() is not { PowerOn: true }
            || rack.TryGetComp<CompPhobosMachine>() is not { } machine || !ComputerMinds.HasMind(machine);
        if (!over && rack!.TryGetComp<CompPhobosBuildingUpgrades>() is { } upgrades && upgrades.Figure(RogueCores.DeadMan, 1f) < 1f
            && now - seizure.since >= GenDate.TicksPerHour && rack.TryGetComp<CompFlickable>() is { SwitchIsOn: true } flick)
        {
            flick.SwitchIsOn = false;
            over = true;
        }
        if (!over) return false;
        foreach (Thing thing in seizure.held)
        {
            if (thing is { Destroyed: false } && thing.Faction == seizure.by) thing.SetFaction(Faction.OfPlayer);
        }
        if (rack is { Spawned: true }) Messages.Message("PhobosRadioMind_Released".Translate(rack.LabelShort.Named("MACHINE")), rack, MessageTypeDefOf.PositiveEvent);
        if (rack != null && Seen.Wants("radio.rogue-core-released", rack)) Seen.Note("radio.rogue-core-released", rack, seizure.held.Count + " machines");
        return true;
    }

    static void Tell(RogueLater news)
    {
        Map map = news.map!;
        if (news.kind == RogueLaterKind.Signal)
        {
            string text = (news.station.Length > 0
                ? "PhobosRadioMind_Signal".Translate(news.machine.Named("MACHINE"), news.station.Named("STATION"))
                : "PhobosRadioMind_SignalNoStation".Translate(news.machine.Named("MACHINE"))).Resolve();
            RadioLog.Add(RadioLogKind.Urgent, text);
            PhobosNotices.Send(MindsDefOf.PhobosRadio_RogueSignal, text, place: map.Parent, home: map.Parent);
            if (Seen.Wants("radio.rogue-core-signal", null)) Seen.Note("radio.rogue-core-signal", null, news.machine);
            return;
        }
        // The false warning: the nearest town of a faction not hostile to the colony "calls" of raiders who never come.
        Settlement? caller = Find.WorldObjects.Settlements
            .Where(town => town.Faction is { IsPlayer: false } faction && !faction.HostileTo(Faction.OfPlayer))
            .OrderBy(town => WorldPlaces.TilesApart(town.Tile, map.Tile)).FirstOrDefault();
        if (caller == null) return;
        Find.LetterStack.ReceiveLetter("PhobosRadioNews_RaidWarningLabel".Translate(),
            "PhobosRadioNews_RaidWarning".Translate(caller.Faction.Name.Named("FACTION"), caller.LabelCap.Named("SETTLEMENT"),
                map.Parent.LabelCap.Named("COLONY"), RogueCores.FalseArrivalTicks.ToStringTicksToPeriod().Named("TIME")),
            LetterDefOf.ThreatBig, new LookTargets(map.Parent));
        if (Seen.Wants("radio.rogue-false-warning", null)) Seen.Note("radio.rogue-false-warning", null, caller.LabelCap);
    }
}

[DefOf]
public static class MindsDefOf
{
    public static ResearchProjectDef PhobosRadio_PersonaRestraints = null!;
    public static PhobosNoticeKindDef PhobosRadio_RogueSignal = null!;

    static MindsDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(MindsDefOf));
}
