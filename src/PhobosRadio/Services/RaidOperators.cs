using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Incidents;
using Phobos.Framework.Operations;
using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Traffic;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace Phobos.Radio.Services;

/// <summary>A raid's radio operator while the raid is on a map: who carries the set, for which faction and town, how many came, and whether they have called home.</summary>
public sealed class RaidOperator : IExposable
{
    public Pawn? pawn;
    public Faction? faction;
    public Map? map;
    /// <summary>The town they would call, by its world object's number.</summary>
    public int town = -1;
    /// <summary>The group's own number, among its map's.</summary>
    public int lord = -1;
    public bool called;
    /// <summary>Whether they have fallen, once and for all of this raid, and how much sooner the group gives up for it: 0 for no sooner (Radio 0.612.0).</summary>
    public bool fallen;
    public float sooner;

    public void ExposeData()
    {
        Scribe_References.Look(ref pawn, "PhobosRaidOperator_Pawn");
        Scribe_References.Look(ref faction, "PhobosRaidOperator_Faction");
        Scribe_References.Look(ref map, "PhobosRaidOperator_Map");
        Scribe_Values.Look(ref town, "PhobosRaidOperator_Town", -1);
        Scribe_Values.Look(ref lord, "PhobosRaidOperator_Lord", -1);
        Scribe_Values.Look(ref called, "PhobosRaidOperator_Called");
        Scribe_Values.Look(ref fallen, "PhobosRaidOperator_Fallen");
        Scribe_Values.Look(ref sooner, "PhobosRaidOperator_Sooner");
    }
}

/// <summary>
/// One of a raid carries its radio, and a raid going badly calls home (Radio 0.609.0; NR6, NR7 and NR10 in docs/development/npc-radios.md, designed in docs/development/signals-intelligence-files.md).
/// <list type="bullet">
/// <item><b>Who</b>: of a group that came to attack with at least <see cref="PhobosTrafficRulesDef.raidOperatorFrom"/> people, from a faction that keeps radios, the one best with their head
/// (Intellectual) who can talk. No dice. Selecting them says so.</item>
/// <item><b>What they carry</b> is what their town has (NR7): the same field set on their town's bands as the raid's net (<see cref="RaidNets"/>). A town with no shortwave cannot be reached from far away.</item>
/// <item><b>The call</b>: once a third of them are lost in the fighting, whoever carries the set tells the town what stands here (<see cref="CarriedHome.Told"/>), as survivors would have done on foot. So a raid
/// wiped out can still be told of. <b>It cannot call</b> with the operator down, dead or taken, with our jammers over them on every band they could use, or with no band open.</item>
/// <item><b>When the operator falls</b> (Radio 0.612.0; the owner's card si-raid-operator-lost): the storyteller's say in trouble (<see cref="StoryMercy.Share"/>) decides what else the group loses
/// (<see cref="RaidCutOffRule"/>): nothing for a colony that can take it, its plan or its staying power in between, both for one that has fared badly. A plan is a wall to dig or break through,
/// or something of the colony's they came to wreck: without it they assault as any raid does. Told in one message, where it makes a difference.</item>
/// </list>
/// <para>It adds no raid and makes none larger: the storyteller's choices stand. What the town learns is what it learns today from any raider who gets away.</para>
/// <para>Cost: one look over a group's people as it comes. While such a raid is on a map, every 250 ticks a comparison, and a link sum only once it goes badly. Nothing otherwise.</para>
/// </summary>
public static class RaidOperators
{
    static PhobosTrafficRulesDef Figures => PhobosTrafficRulesDef.Current;

    /// <summary>A group came to attack: one of them has the radio.</summary>
    internal static void Came(Lord lord, Map map)
    {
        if (GameComponent_PhobosRaidOperators.Current is not { } store || lord.faction is not { IsPlayer: false } faction || !SettlementRadios.KeepsRadio(faction)) return;
        if (lord.ownedPawns.Count < Figures.raidOperatorFrom || TownOf(faction, map) is not { } town) return;
        Pawn? best = null;
        int most = -1;
        foreach (Pawn pawn in lord.ownedPawns)
        {
            if (!pawn.RaceProps.Humanlike || pawn.Downed || !RadioUsers.Talks(pawn)) continue;
            int level = pawn.skills?.GetSkill(SkillDefOf.Intellectual)?.Level ?? 0;
            if (level < most || level == most && best != null && pawn.thingIDNumber > best.thingIDNumber) continue;
            (best, most) = (pawn, level);
        }
        if (best == null) return;
        store.Add(new RaidOperator { pawn = best, faction = faction, map = map, town = town.ID, lord = lord.loadID });
        // Radio 0.617.0 (GZ31): and something to read on the way.
        TownPapers.Carry(best, town);
        if (Seen.Wants("radio.raid-operator", best)) Seen.Note("radio.raid-operator", best, faction.Name + " from " + town.LabelCap + ", " + lord.ownedPawns.Count + " came");
    }

    /// <summary>The town they came from: the one their raid was sent by, else the faction's nearest.</summary>
    static Settlement? TownOf(Faction faction, Map map)
    {
        if (GameComponent_PhobosOperations.Current is { } operations)
            for (int i = operations.Accounts.Count - 1; i >= 0; i--)
                if (operations.Accounts[i] is { Over: false } account && account.faction == faction && account.map == map.uniqueID && TrafficLedger.TownOf(account.town) is { } sent && sent.Faction == faction)
                    return sent;
        Settlement? nearest = null;
        float best = float.MaxValue;
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (town.Faction == faction && !town.Destroyed && WorldPlaces.TilesApart(map.Tile, town.Tile) is var apart && apart < best) (nearest, best) = (town, apart);
        return nearest;
    }

    /// <summary>One raid's look: whether it is over, and whether they call home now. False once there is nothing more to look for.</summary>
    internal static bool Look(RaidOperator raid)
    {
        if (raid.map is not { } map || !Find.Maps.Contains(map) || raid.faction is not { } faction) return false;
        if (map.lordManager.lords.Find(lord => lord.loadID == raid.lord) is not { } group) return false;
        if (!raid.fallen && raid.pawn is { } one && (one.Dead || one.Downed || one.IsPrisoner)) Fell(raid, one, group);
        bool waits = raid.sooner > 0f && !RunsAlready(group);
        if (waits && RaidCutOffRule.RunsNow(group.numPawnsEverGained, group.numPawnsLostViolently, RunsAt(group), raid.sooner) && ToRun(group) is { } run)
        {
            if (Seen.Wants("radio.raid-ran-sooner", null))
                Seen.Note("radio.raid-ran-sooner", null, faction.Name, null, new[] { new KeyValuePair<string, double>("lost", group.numPawnsLostViolently),
                    new KeyValuePair<string, double>("came", group.numPawnsEverGained), new KeyValuePair<string, double>("normallyAt", RunsAt(group)) });
            // The game's own way out, with its own message.
            run.Execute(group);
            waits = false;
        }
        if (raid.called || raid.pawn is not { Dead: false, Destroyed: false } pawn) return waits;
        // Gone from the map, a prisoner, or of another side: no radio operator of theirs any more.
        if (pawn.MapHeld != map || pawn.Faction != faction || pawn.IsPrisoner) return waits;
        if (pawn.Downed || !pawn.Spawned || !pawn.Awake() || !InterceptRule.GoesBadly(group.numPawnsEverGained, group.numPawnsLostViolently, Figures.raidCallsHomeAt)) return true;
        if (TrafficLedger.TownOf(raid.town) is not { } town || SettlementRadios.EndOf(town) is not { } home || TrafficLedger.SetOf(town, map.Tile, TrafficEnd.Raid) is not { } set) return true;
        int now = Find.TickManager.TicksGame;
        // Whichever band would carry it within the next look.
        if (TrafficNets.Carry(TrafficDefOf.PhobosTraffic_RaidCallsHome, set, home, now) is not { } sent || sent.Tick > now + GenDate.TicksPerHour) return true;
        if (JammedCalls.Jammed(map, pawn.Position, sent.Band, default, out _))
        {
            if (Seen.Wants("radio.raid-call-jammed", pawn, sent.Band.defName)) Seen.Note("radio.raid-call-jammed", pawn, faction.Name + " on " + sent.Band.label, sent.Band.defName);
            return true;
        }
        raid.called = true;
        CarriedHome.Told(faction, map);
        TrafficLedger.RaidCalled(set, faction, town);
        if (Seen.Wants("radio.raid-called-home", pawn))
            Seen.Note("radio.raid-called-home", pawn, faction.Name + " to " + town.LabelCap + " on " + sent.Band.label, null,
                new[] { new KeyValuePair<string, double>("lost", group.numPawnsLostViolently), new KeyValuePair<string, double>("came", group.numPawnsEverGained) });
        // Told only where somebody of ours heard it, on a station here that has the band.
        if (RadioWatch.Of(map).Reached is not { } listener || !FactionDoctors.StationEnds(map).Exists(end => end.End.Bands.Contains(sent.Band))) return false;
        string text = "PhobosRaidOperator_Called".Translate(listener.LabelShort.Named("LISTENER"), faction.Name.Named("FACTION")).Resolve();
        Messages.Message(text, pawn, MessageTypeDefOf.NegativeEvent, historical: false);
        RadioLog.Add(RadioLogKind.Urgent, text);
        return false;
    }

    // ---- When the operator falls (Radio 0.612.0) ----

    /// <summary>The share of losses at which the game makes this group run: its own figure, drawn from the group's number, so the same however often it is asked.</summary>
    static float RunsAt(Lord group) => group.faction.def.attackersDownPercentageRangeForAutoFlee.RandomInRangeSeeded(group.loadID);

    static bool RunsAlready(Lord group) => group.CurLordToil is LordToil_PanicFlee or LordToil_ExitMap;

    /// <summary>The game's own step from what the group does now to running, or null for those who never run.</summary>
    static Transition? ToRun(Lord group) => group.Graph.transitions.Find(step => step.target is LordToil_PanicFlee && step.sources.Contains(group.CurLordToil));

    static bool HasPlan(Lord group) => group.CurLordToil is LordToil_AssaultColonySappers or LordToil_AssaultColonyBreaching or LordToil_AssaultThings
        && group.Graph.lordToils.Exists(static toil => toil is LordToil_AssaultColony);

    static void Fell(RaidOperator raid, Pawn pawn, Lord group)
    {
        raid.fallen = true;
        if (RunsAlready(group)) return;
        PhobosTrafficRulesDef figures = Figures;
        float share = StoryMercy.Share();
        RaidCutOff cut = RaidCutOffRule.Of(share, HasPlan(group), ToRun(group) != null, figures.cutOffHardFrom, figures.cutOffKindBelow);
        if (cut.PlanLost) DropPlan(group);
        if (cut.GivesUpSooner) raid.sooner = figures.cutOffRunsSooner;
        if (Seen.Wants("radio.raid-cut-off", null, Case(cut))) Seen.Note("radio.raid-cut-off", null, group.faction.Name, Case(cut), new[] { new KeyValuePair<string, double>("storytellersSay", share) });
        if (cut == default) return;
        string text = (cut is { PlanLost: true, GivesUpSooner: true } ? "PhobosRaidOperator_LostBoth".Translate(group.faction.Name.Named("FACTION"))
            : cut.PlanLost ? "PhobosRaidOperator_LostPlan".Translate(group.faction.Name.Named("FACTION")) : "PhobosRaidOperator_LostSooner".Translate(group.faction.Name.Named("FACTION"))).Resolve();
        Messages.Message(text, new LookTargets(pawn.PositionHeld, group.Map), MessageTypeDefOf.PositiveEvent, historical: false);
        RadioLog.Add(RadioLogKind.World, text);
    }

    static string Case(RaidCutOff cut) => cut is { PlanLost: true, GivesUpSooner: true } ? "both" : cut.PlanLost ? "plan" : cut.GivesUpSooner ? "sooner" : "call only";

    /// <summary>They leave what they came for, by its own way on where it has one, and assault the colony as any raid does.</summary>
    static void DropPlan(Lord group)
    {
        if (group.CurLordToil is LordToil_AssaultThings now)
            group.Graph.transitions.Find(step => step.sources.Contains(now) && step.target is LordToil_AssaultColony or LordToil_AssaultColonySappers or LordToil_AssaultColonyBreaching)?.Execute(group);
        if (HasPlan(group) && group.Graph.lordToils.Find(static toil => toil is LordToil_AssaultColony) is { } assault) group.GotoToil(assault);
    }

    /// <summary>What selecting this colonist's enemy says about the radio they carry, or null for anybody else.</summary>
    internal static string? Line(Pawn pawn) => pawn.Faction is not { IsPlayer: false } || GameComponent_PhobosRaidOperators.Current?.Of(pawn) is not { } raid || pawn.Faction != raid.faction || pawn.Dead ? null
        : (raid.called ? "PhobosRaidOperator_LineCalled" : pawn.Downed ? "PhobosRaidOperator_LineDown" : "PhobosRaidOperator_Line").Translate().Resolve();
}

/// <summary>The raids whose radio operator is on a map now: one short list, empty most of the time.</summary>
public sealed class GameComponent_PhobosRaidOperators : GameComponent
{
    List<RaidOperator> raids = new();

    public GameComponent_PhobosRaidOperators(Game game) { }

    public static GameComponent_PhobosRaidOperators? Current => RememberedPart.Of<GameComponent_PhobosRaidOperators>(Verse.Current.Game);

    internal void Add(RaidOperator raid) => raids.Add(raid);

    internal RaidOperator? Of(Pawn pawn)
    {
        foreach (RaidOperator raid in raids)
            if (raid.pawn == pawn) return raid;
        return null;
    }

    public override void GameComponentTick()
    {
        if (raids.Count == 0 || Find.TickManager.TicksGame % 250 != 67) return;
        for (int i = raids.Count - 1; i >= 0; i--)
            // One that has called stays on the list while its operator is there, so that selecting them still says so.
            if (!RaidOperators.Look(raids[i]) && !(raids[i].called && raids[i].pawn is { Dead: false, Spawned: true })) raids.RemoveAt(i);
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref raids, "PhobosRaidOperators", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        raids ??= new List<RaidOperator>();
        // The dead are not kept by the save; a group that gives up sooner is, without them.
        raids.RemoveAll(static raid => raid == null || raid.pawn == null && raid.sooner <= 0f);
    }
}

/// <summary>
/// Says of a raid's radio operator that they carry its set (Radio 0.609.0, NR6): one more line where the game writes what a selected person is doing. A postfix that only adds, and only while a
/// raid with an operator is on a map. There is no event or hook for the line of a pawn that is not ours.
/// </summary>
[HarmonyPatch(typeof(Pawn), nameof(Pawn.GetInspectString))]
internal static class Patch_Pawn_GetInspectString_RaidOperator
{
    static void Postfix(Pawn __instance, ref string __result)
    {
        if (RaidOperators.Line(__instance) is { } line) __result = __result.NullOrEmpty() ? line : __result + "\n" + line;
    }
}
