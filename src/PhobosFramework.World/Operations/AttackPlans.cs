using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Phobos.Framework.Defs;
using Phobos.Framework.Incidents;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Operations;

/// <summary>
/// The starting figures of plans (Framework 0.710.0; FA7, FA8 in docs/development/faction-attacks.md). One Def; the first loaded wins. Every
/// figure is authored [A], for the replay (FA123) to set: no measurement exists yet.
/// </summary>
public class PhobosAttackPlansRulesDef : PhobosRulesDef
{
    /// <summary>Days a plan spends looking at its target.</summary>
    public float lookDays = 2f;
    /// <summary>Days a plan spends gathering at its town, and more for each hundred tiles to the target.</summary>
    public float gatherDays = 3f;
    public float gatherDaysPerHundredTiles = 2f;
    /// <summary>Days a ripe plan waits for the storyteller before it stands down (FA8); less than 0: for ever.</summary>
    public float ripeDays = 40f;
    /// <summary>The most plans afoot in the whole world at once (FA7); none or less: no cap.</summary>
    public int worldCap = 12;
    /// <summary>Plans that ended kept for each faction, for their telling (FA82, FA84); the oldest beyond this is dropped.</summary>
    public int endedPerFaction = 5;
    /// <summary>A plan stands down when its town has less than this share of the means it gathered (Framework 0.802.0; FA29).</summary>
    public float standDownBelow = 0.5f;
    /// <summary>The share of its gathering a plan slips when the colony's people come to its town, before what they destroy there counts (FA29, FA36).</summary>
    public float attackSlipShare = 0.25f;

    public PlanTimes Times => new((int)(lookDays * GenDate.TicksPerDay), (int)(gatherDays * GenDate.TicksPerDay),
        (int)(gatherDaysPerHundredTiles * GenDate.TicksPerDay), ripeDays < 0f ? -1 : (int)(ripeDays * GenDate.TicksPerDay));

    public static PhobosAttackPlansRulesDef Current => Current<PhobosAttackPlansRulesDef>();
}

/// <summary>
/// One plan of attack (Framework 0.710.0; FA1 in docs/development/faction-attacks.md): who plans it, from which town, against which place of
/// the colony's (a home's map, named the knowledge kit's way, so a later target of another kind needs no new field: FA108), for which reason,
/// its stage since when, and each stage it reached with its tick. Two slots are kept from the start, empty until later: a campaign and a
/// commander (generation 2). Saved; every key is pinned by tests/test_attack_plan_save_keys.py.
/// </summary>
public sealed class PhobosAttackPlan : IExposable
{
    public int id = -1;
    public Faction? faction;
    /// <summary>The sending town's world-object ID, and its name when the plan was made.</summary>
    public int town = -1;
    public string townName = "";
    public SubjectKind targetKind = SubjectKind.Map;
    public int target = -1;
    /// <summary>The reason's defName and its words, as when the plan was made.</summary>
    public string reason = "";
    public string cause = "";
    public PlanStage stage = PlanStage.Look;
    /// <summary>The tick the plan came to its stage.</summary>
    public int since = -1;
    /// <summary>Tiles from the town to the target when the plan was made.</summary>
    public float tiles;
    /// <summary>Every stage reached, by name, with its tick, the first first.</summary>
    public List<string> stages = new();
    public List<int> stageTicks = new();
    /// <summary>Generation 2's campaign (-1 for none) and commander (empty for none).</summary>
    public int campaign = -1;
    public string commander = "";
    /// <summary>Its town's fighters and vehicles at home when it began gathering (Framework 0.802.0; FA29): -1 until noted.</summary>
    public float meansFighters = -1f;
    public int meansVehicles = -1;
    /// <summary>The share of those means its town had at the last day's pass, 1 at first: a fall since slips the plan.</summary>
    public float meansLeft = 1f;

    public bool Afoot => AttackPlanRule.Afoot(stage);

    internal void Reach(PlanStage next, int now)
    {
        stage = next;
        since = now;
        stages.Add(next.ToString());
        stageTicks.Add(now);
        // Framework 0.1002.0: a plan being made has no number yet, and is told of once it has.
        if (id >= 0) AttackPlans.TellReached(this);
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosPlanId", -1);
        Scribe_References.Look(ref faction, "PhobosPlanFaction");
        Scribe_Values.Look(ref town, "PhobosPlanTown", -1);
        Scribe_Values.Look(ref townName, "PhobosPlanTownName", "");
        Scribe_Values.Look(ref targetKind, "PhobosPlanTargetKind", SubjectKind.Map);
        Scribe_Values.Look(ref target, "PhobosPlanTarget", -1);
        Scribe_Values.Look(ref reason, "PhobosPlanReason", "");
        Scribe_Values.Look(ref cause, "PhobosPlanCause", "");
        Scribe_Values.Look(ref stage, "PhobosPlanStage", PlanStage.Look);
        Scribe_Values.Look(ref since, "PhobosPlanSince", -1);
        Scribe_Values.Look(ref tiles, "PhobosPlanTiles", 0f);
        Scribe_Collections.Look(ref stages, "PhobosPlanStages", LookMode.Value);
        Scribe_Collections.Look(ref stageTicks, "PhobosPlanStageTicks", LookMode.Value);
        Scribe_Values.Look(ref campaign, "PhobosPlanCampaign", -1);
        Scribe_Values.Look(ref commander, "PhobosPlanCommander", "");
        Scribe_Values.Look(ref meansFighters, "PhobosPlanMeansFighters", -1f);
        Scribe_Values.Look(ref meansVehicles, "PhobosPlanMeansVehicles", -1);
        Scribe_Values.Look(ref meansLeft, "PhobosPlanMeansLeft", 1f);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            stages ??= new List<string>();
            stageTicks ??= new List<int>();
            townName ??= "";
            reason ??= "";
            cause ??= "";
            commander ??= "";
        }
    }
}

/// <summary>
/// Factions plan their attacks (Framework 0.710.0; slice 3 of docs/development/faction-attacks.md, first step: FA1, FA2, FA3's home, FA5, FA7,
/// FA8). Once a day, a hostile faction that holds a cause against one of the colony's homes, and has a town on its layer of the world, makes a
/// plan from that town: it looks, then gathers, then is ripe, each for its authored days. At each step its reason, its town and its target are
/// asked again (FA5); one gone, the plan stands down. A ripe plan nobody calls on stands down after its days (FA8).
/// <para><b>The storyteller keeps the clock</b>: a plan never makes a raid. When the storyteller sends a raid by that faction against that home,
/// a ripe plan becomes it: its town is the raid's home, in place of the pick by the towns' people (<see cref="RaidHomes"/>). The raid's time,
/// kind, size and arrival stay the storyteller's (src/AGENTS.md). With no ripe plan the raid is exactly as before.</para>
/// <para>Nothing of a plan is shown but what the colony learns of it (<see cref="PlanKnowledge"/>, Framework 0.714.0: FA32, FA33, FA84).</para>
/// <para>Cost: once a day, for each hostile faction without a plan, the raid-home pick and the reasons' look against each home; for each plan, a
/// date compared. Once per raid's home asked, a walk along the few plans.</para>
/// <para><b>Means lost shrink or slow a plan</b> (Framework 0.802.0; FA29, FA36, slice fa-s4 step 4): with raids' means from their towns
/// (<see cref="MotorPoolPicks.On"/>), a plan notes its town's fighters and vehicles at home when it begins gathering. Each day's pass compares: a
/// share lost since slips it by that share of its gathering (a ripe plan gathers again), and a town left with less than
/// <see cref="PhobosAttackPlansRulesDef.standDownBelow"/> of them stands it down. The colony is told either, if it knew of the plan. Cost: once a
/// day for each plan gathering or ripe, its town's losses and pool read.</para>
/// </summary>
public static class AttackPlans
{
    /// <summary>The tick within each day the day's pass runs at, off the hour so it does not share a tick with the hourly passes.</summary>
    public const int PassOffset = 1777;

    static readonly ConditionalWeakTable<IncidentParms, PhobosAttackPlan> calledOn = new();

    /// <summary>
    /// Told whenever a plan comes to a stage, its first among them, with the plan already in it (Framework 0.1002.0; SI1 in docs/development/signals-intelligence-ledger.md): for what
    /// a stage makes the planners do, such as the orders they send. It changes nothing of when, how or whether the plan goes on, and it is no way for the colony to learn of it
    /// (<see cref="PlanKnowledge"/>).
    /// </summary>
    public static event Action<PhobosAttackPlan>? StageReached;

    internal static void TellReached(PhobosAttackPlan plan) => StageReached?.Invoke(plan);

    static bool On => FrameworkMod.Settings.factionsPlanAttacks;

    /// <summary>Whether a faction may plan against the colony: people hostile to it, with a cause to hold (goodwill, or living by raiding).</summary>
    public static bool MayPlan(Faction? faction) =>
        faction is { IsPlayer: false, defeated: false } && faction.def.humanlikeFaction && Faction.OfPlayerSilentFail is { } player && faction.HostileTo(player)
        && (AttackReasons.MayHoldCause(faction) || AttackReasons.LivesByRaiding(faction));

    /// <summary>The day's pass: plans afoot move on, and factions with none may make one.</summary>
    internal static void Pass(GameComponent_PhobosOperations store)
    {
        if (!On || Current.ProgramState != ProgramState.Playing) return;
        int now = Find.TickManager.TicksGame;
        PhobosAttackPlansRulesDef rules = PhobosAttackPlansRulesDef.Current;
        PlanTimes times = rules.Times;
        int afoot = 0;
        foreach (PhobosAttackPlan plan in store.Plans)
        {
            if (!plan.Afoot) continue;
            MoveOn(plan, times, now);
            if (plan.Afoot && MotorPoolPicks.On) Means(plan, rules, times, now);
            if (!plan.Afoot) continue;
            afoot++;
            // Framework 0.714.0 (FA32): another mod's sensor looks at each plan afoot once a day.
            PlanKnowledge.Looked(plan);
        }
        foreach (Faction faction in Find.FactionManager.AllFactionsListForReading)
        {
            if (!MayPlan(faction) || !AttackPlanRule.MayMake(store.AfootBy(faction), afoot, rules.worldCap)) continue;
            if (Make(store, faction, now) is { }) afoot++;
        }
        store.Prune(rules.endedPerFaction);
    }

    static void MoveOn(PhobosAttackPlan plan, PlanTimes times, int now)
    {
        PlanStage next = AttackPlanRule.Next(plan.stage, plan.since, now, times, plan.tiles);
        if (next == plan.stage) return;
        // A ripe plan whose raid is held back on its way in waits for it, past its days: it is struck when the raid comes (D1).
        if (next == PlanStage.StoodDown && plan.stage == PlanStage.Ripe && HeldFor(plan)) return;
        if (next != PlanStage.StoodDown && !StillHolds(plan)) next = PlanStage.StoodDown;
        plan.Reach(next, now);
        if (next == PlanStage.Gather && MotorPoolPicks.On && TownOf(plan.town) is { } town) NoteMeans(plan, town);
        if (next == PlanStage.StoodDown) PlanKnowledge.Ended(plan);
        if (Seen.Wants("world.attack-plan-stage", null, next.ToString()))
            Seen.Note("world.attack-plan-stage", null, plan.faction?.Name + " from " + plan.townName + ": " + next, next.ToString());
    }

    /// <summary>A town's fighters now (FA29): as many as its people give, less the losses it still feels (<see cref="TownLosses.Felt"/>).</summary>
    static double FightersAt(Settlement town) =>
        Math.Max(0.0, TownLossRule.Fighters(TownKinds.Of(town)?.People ?? RaidHomeRule.UnknownPeople) - TownLosses.Felt(town));

    static void NoteMeans(PhobosAttackPlan plan, Settlement town)
    {
        plan.meansFighters = (float)FightersAt(town);
        plan.meansVehicles = MotorPools.AtHome(town).Count;
        plan.meansLeft = 1f;
    }

    /// <summary>
    /// The day's look at a gathering or ripe plan's means (FA29): noted the first time (a plan that began gathering before this version), then
    /// compared. Too few left: it stands down. Fewer than at the last look: it slips by the share lost.
    /// </summary>
    static void Means(PhobosAttackPlan plan, PhobosAttackPlansRulesDef rules, PlanTimes times, int now)
    {
        if (plan.stage is not (PlanStage.Gather or PlanStage.Ripe) || TownOf(plan.town) is not { } town) return;
        if (plan.meansFighters < 0f || plan.meansVehicles < 0)
        {
            NoteMeans(plan, town);
            return;
        }
        double left = AttackPlanRule.MeansLeft(plan.meansFighters, FightersAt(town), plan.meansVehicles, MotorPools.AtHome(town).Count);
        if (AttackPlanRule.TooWeak(left, rules.standDownBelow))
        {
            plan.meansLeft = (float)left;
            plan.Reach(PlanStage.StoodDown, now);
            PlanKnowledge.Ended(plan);
            if (Seen.Wants("world.attack-plan-weakened", null, "stood down"))
                Seen.Note("world.attack-plan-weakened", null, plan.faction?.Name + " at " + plan.townName + ": " + left.ToString("P0") + " left", "stood down",
                    new[] { new KeyValuePair<string, double>("left", left) });
            return;
        }
        double lost = plan.meansLeft - left;
        plan.meansLeft = (float)left;
        if (lost <= 0.001) return;
        if (SlipBy(plan, times, AttackPlanRule.Slip(lost, AttackPlanRule.GatherTicks(times, plan.tiles)), now))
        {
            PlanKnowledge.SetBack(plan, byAttack: false);
            if (Seen.Wants("world.attack-plan-weakened", null, "slipped"))
                Seen.Note("world.attack-plan-weakened", null, plan.faction?.Name + " at " + plan.townName + ": " + left.ToString("P0") + " left", "slipped",
                    new[] { new KeyValuePair<string, double>("left", left) });
        }
    }

    /// <summary>Slips a gathering or ripe plan by so many ticks (FA29): later done gathering, or a ripe one gathering again. False when nothing moved.</summary>
    static bool SlipBy(PhobosAttackPlan plan, PlanTimes times, int slip, int now)
    {
        if (slip <= 0 || plan.stage is not (PlanStage.Gather or PlanStage.Ripe)) return false;
        int since = AttackPlanRule.SlippedSince(plan.stage, plan.since, now, slip, AttackPlanRule.GatherTicks(times, plan.tiles));
        if (plan.stage == PlanStage.Ripe) plan.Reach(PlanStage.Gather, now);
        plan.since = since;
        return true;
    }

    /// <summary>FA5: whether a plan may go on: its faction still hostile, its town still theirs, its target still a home of the colony's, and a
    /// cause still held against it.</summary>
    static bool StillHolds(PhobosAttackPlan plan)
    {
        if (!MayPlan(plan.faction) || TownOf(plan.town) is not { } town || town.Faction != plan.faction) return false;
        if (plan.targetKind != SubjectKind.Map || Known.MapOf(plan.target) is not { IsPlayerHome: true }) return false;
        return AttackReasons.CauseOf(plan.faction, town) != null;
    }

    static PhobosAttackPlan? Make(GameComponent_PhobosOperations store, Faction faction, int now)
    {
        int day = now / GenDate.TicksPerDay;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            int seed = Gen.HashCombineInt(Gen.HashCombineInt(map.Tile.tileId, faction.loadID), day);
            if (RaidHomes.Pick(map.Tile, faction, seed) is not { } town || AttackReasons.CauseOf(faction, town) is not { } cause) continue;
            var plan = new PhobosAttackPlan
            {
                faction = faction, town = town.ID, townName = town.LabelCap, targetKind = SubjectKind.Map, target = map.uniqueID,
                reason = cause.Reason.defName, cause = cause.Words, tiles = WorldPlaces.TilesApart(map.Tile, town.Tile),
            };
            if (float.IsInfinity(plan.tiles) || float.IsNaN(plan.tiles)) plan.tiles = 0f;
            plan.Reach(PlanStage.Look, now);
            store.AddPlan(plan);
            TellReached(plan);
            if (Seen.Wants("world.attack-plan-made", null, cause.Reason.defName))
                Seen.Note("world.attack-plan-made", null, faction.Name + " from " + town.LabelCap + " against " + map.Parent?.LabelCap + ", for " + cause.Words, cause.Reason.defName);
            return plan;
        }
        return null;
    }

    /// <summary>
    /// A raid by this faction is being sent against this map (FA3): a ripe plan against it becomes the raid, and its town is the raid's home.
    /// Asked again (FA5) first; one that no longer holds stands down instead. Null: no plan, and the raid is as before.
    /// </summary>
    internal static Settlement? CallOn(IncidentParms parms, Faction faction, Map map)
    {
        if (!On || GameComponent_PhobosOperations.Current is not { } store) return null;
        if (calledOn.TryGetValue(parms, out PhobosAttackPlan? already))
        {
            // A link made while the raid was another faction's (a look ahead chose that faction, then put the raid back) is no link for this
            // one: the fault-read of 16 Dec 2026, D1.
            if (Fits(already, faction, map) && TownOf(already.town) is { } linked) return linked;
            calledOn.Remove(parms);
        }
        int now = Find.TickManager.TicksGame;
        foreach (PhobosAttackPlan plan in store.Plans)
        {
            if (plan.stage != PlanStage.Ripe || !Fits(plan, faction, map) || HeldFor(plan)) continue;
            if (!StillHolds(plan) || TownOf(plan.town) is not { } town)
            {
                plan.Reach(PlanStage.StoodDown, now);
                PlanKnowledge.Ended(plan);
                continue;
            }
            // Only linked here: the plan is struck when the raid really comes (Struck). A look ahead asks for a raid's home and may then put the
            // raid back as it came, and a look ahead puts back what it chose (D1).
            calledOn.AddOrUpdate(parms, plan);
            return town;
        }
        return null;
    }

    static bool Fits(PhobosAttackPlan plan, Faction faction, Map map) => plan.faction == faction && plan.targetKind == SubjectKind.Map && plan.target == map.uniqueID;

    /// <summary>Whether a raid one of our mods holds back became this plan: it is on its way, so no other raid takes the plan meanwhile.</summary>
    static bool HeldFor(PhobosAttackPlan plan) => GameComponent_PhobosRaidHolds.Current?.Names(plan.id) ?? false;

    /// <summary>
    /// The raid has come, its people made and landing (the fault-read of 16 Dec 2026, D1): the plan it became, if it is still that faction's and
    /// still ripe, is struck now. Called through <see cref="RaidHomes.Landed"/>, which asks the raid's home first.
    /// </summary>
    internal static void Struck(IncidentParms parms)
    {
        if (!calledOn.TryGetValue(parms, out PhobosAttackPlan? plan)) return;
        if (plan.faction != parms.faction)
        {
            calledOn.Remove(parms);
            return;
        }
        if (plan.stage != PlanStage.Ripe) return;
        plan.Reach(PlanStage.Struck, Find.TickManager.TicksGame);
        if (Seen.Wants("world.attack-plan-struck", null))
            Seen.Note("world.attack-plan-struck", null, plan.faction?.Name + " from " + plan.townName + ", planned since day " + (plan.stageTicks[0] / GenDate.TicksPerDay));
    }

    /// <summary>The raid this plan became turned back before it came (Framework 0.861.0; FA31): the plan is over, told if the colony knew of it.</summary>
    internal static void TurnedBack(int planId)
    {
        if (planId < 0 || GameComponent_PhobosOperations.Current is not { } store) return;
        foreach (PhobosAttackPlan plan in store.Plans)
        {
            if (plan.id != planId) continue;
            if (plan.stage != PlanStage.Ripe) return;
            plan.Reach(PlanStage.StoodDown, Find.TickManager.TicksGame);
            PlanKnowledge.Ended(plan);
            if (Seen.Wants("world.attack-plan-stage", null, "turned back"))
                Seen.Note("world.attack-plan-stage", null, plan.faction?.Name + " from " + plan.townName + ": its raid turned back", "turned back");
            return;
        }
    }

    /// <summary>Forgets the plan a raid was linked to (its choices were put back, or it failed to come): the plan stays ripe for the raid that does.</summary>
    internal static void Forget(IncidentParms? parms)
    {
        if (parms != null) calledOn.Remove(parms);
    }

    /// <summary>
    /// A raid one of our mods held is let go (the fault-read of 16 Dec 2026, D4): it takes back the plan it became, which its saved record names,
    /// as a save and load makes the raid's choices anew and the link was kept by them. Nothing when the plan is gone, ended or another faction's.
    /// </summary>
    internal static void Relink(IncidentParms? parms, int planId)
    {
        if (parms == null || planId < 0 || GameComponent_PhobosOperations.Current is not { } store || calledOn.TryGetValue(parms, out _)) return;
        foreach (PhobosAttackPlan plan in store.Plans)
        {
            if (plan.id != planId) continue;
            if (plan.stage == PlanStage.Ripe && plan.faction == parms.faction) calledOn.AddOrUpdate(parms, plan);
            return;
        }
    }

    /// <summary>
    /// The colony's people came to a hostile town (Framework 0.714.0; slice 3's fifth step, FA29 and FA36). It is a wrong done to them (FA36: spoiling
    /// has a price), kept in the ledger of the colony's wrongs, so it may be the cause of their next plan (FA12). A town razed already stood its plans
    /// down (FA5). <b>With means from their towns</b> (Framework 0.802.0, slice fa-s4 step 4), every plan afoot from that town slips by
    /// <see cref="PhobosAttackPlansRulesDef.attackSlipShare"/> of its gathering, told if the colony knew of it, and what is destroyed or taken there
    /// decides the rest at the next day's pass (<see cref="Means"/>). Without, as before: every plan afoot from it stands down.
    /// <para>Cost: once each time a town's map is made, a walk along the few plans.</para>
    /// </summary>
    internal static void TownAttacked(Settlement town)
    {
        if (Current.ProgramState != ProgramState.Playing || Faction.OfPlayerSilentFail is not { } player || town.Faction is not { IsPlayer: false } faction
            || !faction.HostileTo(player)) return;
        int now = Find.TickManager.TicksGame;
        GameComponent_PhobosWars.Current?.NoteColonyWrong(faction, PhobosColonyWrongKind.TownAttacked, town.Tile, now);
        if (!On || GameComponent_PhobosOperations.Current is not { } store) return;
        PhobosAttackPlansRulesDef rules = PhobosAttackPlansRulesDef.Current;
        PlanTimes times = rules.Times;
        foreach (PhobosAttackPlan plan in store.Plans)
        {
            if (!plan.Afoot || plan.town != town.ID) continue;
            if (MotorPoolPicks.On)
            {
                // A plan still looking has gathered nothing to set back; it goes on, and the wrong done may give it more cause.
                if (!SlipBy(plan, times, AttackPlanRule.Slip(rules.attackSlipShare, AttackPlanRule.GatherTicks(times, plan.tiles)), now)) continue;
                PlanKnowledge.SetBack(plan, byAttack: true);
                if (Seen.Wants("world.attack-plan-weakened", null, "attacked"))
                    Seen.Note("world.attack-plan-weakened", null, faction.Name + " at " + town.LabelCap, "attacked");
                continue;
            }
            plan.Reach(PlanStage.StoodDown, now);
            PlanKnowledge.Ended(plan, spoiled: true);
            if (Seen.Wants("world.attack-plan-spoiled", null)) Seen.Note("world.attack-plan-spoiled", null, faction.Name + " at " + town.LabelCap);
        }
    }

    /// <summary>The plan a raid became, or null.</summary>
    public static PhobosAttackPlan? Of(IncidentParms? parms) => parms != null && calledOn.TryGetValue(parms, out PhobosAttackPlan? plan) ? plan : null;

    static Settlement? TownOf(int townId)
    {
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (town.ID == townId && !town.Destroyed) return town;
        return null;
    }
}
