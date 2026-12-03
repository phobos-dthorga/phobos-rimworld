using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;
using Verse.AI.Group;

namespace Phobos.VehicleSystems;

/// <summary>
/// A test hole on the world map meets the game's insects (Framework 0.322.0, EM35; the owner's card of 26 Nov 2026: high risk, so its
/// setting starts off). The game's deep drill rule, as the rig keeps it on a map (<c>CompPhobosDrillRig.MaybeInsects</c>): the storyteller's
/// own mean time between infestations a drill, its difficulty's factor, and the same threat points. A convoy has no map, so the insects
/// open one, as an ambush does.
/// </summary>
public static class RoadInsects
{
    /// <summary>The game's insects by their own Def names, cheapest first; any missing is left out.</summary>
    static readonly string[] Kinds = { "Megascarab", "Spelopede", "Megaspider" };

    /// <summary>The game's roll for these hours of drilling at the plain pace: the same risk a portion as on a map.</summary>
    public static bool Roll(Caravan caravan, float drilledHours)
    {
        if (Faction.OfInsects == null || drilledHours <= 0f) return false;
        float chance = Find.Storyteller.difficulty.deepDrillInfestationChanceFactor;
        float baseMtb = Find.Storyteller.def.comps.OfType<StorytellerCompProperties_DeepDrillInfestation>().FirstOrDefault()?.baseMtbDaysPerDrill ?? -1f;
        if (chance <= 0f || baseMtb <= 0f) return false;
        return Rand.MTBEventOccurs(DrillRule.InsectMtbDays(baseMtb / chance, 1f), GenDate.TicksPerDay, drilledHours * GenDate.TicksPerHour);
    }

    /// <summary>The insects come up the hole: an encounter map opens round the convoy, with the rig's own threat points.</summary>
    public static void Bring(Caravan caravan, VehiclePawn rig)
    {
        float points = Mathf.Clamp(StorytellerUtility.DefaultThreatPointsNow(caravan) * Rand.Range(0.3f, 0.6f), 200f, 1000f);
        List<Pawn> insects = Generate(points);
        if (insects.Count == 0) return;
        if (Seen.Wants("vehicles.road-test-hole", rig, "insects")) Seen.Note("vehicles.road-test-hole", rig, insects.Count + " insects", "insects");
        LongEventHandler.QueueLongEvent(() =>
        {
            if (caravan.Destroyed) return;
            Map map = CaravanIncidentUtility.SetupCaravanAttackMap(caravan, insects, sendLetterIfRelatedPawns: false);
            LordMaker.MakeNewLord(Faction.OfInsects, new LordJob_AssaultColony(Faction.OfInsects, canKidnap: false, canTimeoutOrFlee: false, canSteal: false), map, insects);
            Find.LetterStack.ReceiveLetter("PhobosRoadWork_TestHoleInsectsLabel".Translate(), "PhobosRoadWork_TestHoleInsectsText".Translate(rig.LabelShort.Named("VEHICLE")),
                LetterDefOf.ThreatBig, insects[0]);
            Find.TickManager.Notify_GeneratedPotentiallyHostileMap();
        }, "GeneratingMapForNewEncounter", doAsynchronously: false, null);
    }

    static List<Pawn> Generate(float points)
    {
        List<PawnKindDef> kinds = Kinds.Select(name => DefDatabase<PawnKindDef>.GetNamedSilentFail(name)).Where(k => k != null).ToList();
        var pawns = new List<Pawn>();
        if (kinds.Count == 0) return pawns;
        float least = kinds.Min(k => k.combatPower);
        for (int guard = 0; points >= least && guard < 50; guard++)
        {
            PawnKindDef kind = kinds.Where(k => k.combatPower <= points).RandomElement();
            pawns.Add(PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, Faction.OfInsects)));
            points -= kind.combatPower;
        }
        return pawns;
    }
}

/// <summary>
/// What a warned convoy does about an ambush (Framework 0.322.0, EM44; docs/development/vehicle-road-work.md; the owner's card of 26 Nov
/// 2026: one named roll, shaped by the convoy's state, with its own setting; the game's default, to fight, stays). A convoy on the move
/// sees the ambush coming and the game stops for the player's choice: fight, as the game would; drive through; or turn back. A way out is
/// <see cref="AmbushRule.Chance"/>, rolled once; if it fails, the ambush goes ahead as the game's. The rules are here; the dialog only asks.
/// Framework 0.415.0 (the owner's yes of 3 Dec 2026): people may also be paid to let the convoy by, as raiders at home are by radio.
/// </summary>
public static class AmbushChoices
{
    /// <summary>True while the game's own ambush runs from here, so the patch lets it through.</summary>
    static bool running;

    /// <summary>The vehicles' outer armour against sharp hits counted as full armour (agent's figures): a rating of 1 without Combat
    /// Extended (a truck's panels are 0.1 to 0.35, an armour kit adds to them); 10 mm with it, where ratings are millimetres.</summary>
    public const float FullArmour = 1f;
    public const float FullArmourCombatExtended = 10f;

    /// <summary>The game's ambush itself, to run once the player has chosen.</summary>
    static readonly System.Reflection.MethodInfo? GameAmbush = AccessTools.Method(typeof(IncidentWorker_Ambush), "TryExecuteWorker");

    /// <summary>Who lies in wait, chosen before the player is asked, while the game's own ambush runs: it would choose again (Framework 0.415.0).</summary>
    static Faction? lyingInWait;

    /// <summary>The faction the game's ambush must choose now, or null to let it choose.</summary>
    public static Faction? Decided => running ? lyingInWait : null;

    /// <summary>
    /// Who lies in wait: the game chooses them only as it makes them, after the player was asked, so until 0.415.0 the window called every
    /// ambush one of wild animals. Asked of the game's own chooser, so what other mods change there still counts. False when there is nobody, and
    /// the game is left to say so.
    /// </summary>
    static bool ChooseAmbushers(IncidentWorker_Ambush worker, IncidentParms parms)
    {
        lyingInWait = null;
        if (worker.GetType() != typeof(IncidentWorker_Ambush_EnemyFaction)) return true;
        if (!PawnGroupMakerUtility.TryGetRandomFactionForCombatPawnGroup(parms.points, out Faction faction)) return false;
        parms.faction = lyingInWait = faction;
        return true;
    }

    // ---- Paying them (Framework 0.415.0) ----

    /// <summary>Whether they are people who could be talked to: never insects, machines or animals.</summary>
    public static bool TakePay(Faction? faction) => faction is { Hidden: false } && faction.def.humanlikeFaction;

    /// <summary>The silver they want: by their strength, as raiders at home do.</summary>
    public static int Price(IncidentParms parms) => ParleyRule.Price(parms.points, ParleyRule.PayoffPerPoint, ParleyRule.PayoffLeast);

    /// <summary>The silver the convoy carries, its towed trailers' too.</summary>
    static IEnumerable<Thing> Silver(VehicleCaravan convoy) => Contracts.Carried(convoy).Where(t => t.def == ThingDefOf.Silver);

    /// <summary>The chance they take it, from the convoy's best speaker; 0 with nobody aboard to speak.</summary>
    public static float PayChance(VehicleCaravan convoy) => BestCaravanPawnUtility.FindBestDiplomat(convoy) is { } speaker
        ? (float)ParleyRule.Chance(speaker.GetStatValue(StatDefOf.NegotiationAbility), ParleyRule.BaseChance, ParleyRule.ChancePerNegotiation) : 0f;

    /// <summary>Why they cannot be paid now, in-world, or null.</summary>
    static string? PayRefusal(VehicleCaravan convoy, IncidentParms parms)
    {
        if (BestCaravanPawnUtility.FindBestDiplomat(convoy) == null) return "PhobosAmbush_PayNobody".Translate().Resolve();
        int have = Stacks.Count(Silver(convoy));
        return have < Price(parms) ? "PhobosAmbush_PayShort".Translate(have.Named("HAVE")).Resolve() : null;
    }

    /// <summary>Whether this ambush asks the player first: a convoy of the player's vehicles on the move, with the setting on.</summary>
    public static bool Offers(IncidentParms parms) =>
        !running && GameAmbush != null && VehicleSystemsMod.Settings.ambushChoices && parms.target is VehicleCaravan convoy && convoy.Faction == Faction.OfPlayer
        && VehicleMotion.Moving(convoy);

    public readonly struct Odds
    {
        public readonly float DriveThrough;
        public readonly float TurnBack;
        public readonly string? Stuck;
        public readonly bool Warned;
        /// <summary>Who warned on the road channel (Framework 0.387.0, the radio's RN27), when home did not; null otherwise.</summary>
        public readonly string? WarnedOnRoadBy;

        /// <summary>Whether home saw it through the convoy's own camera (Framework 0.430.0).</summary>
        public readonly bool Watched;

        public Odds(float driveThrough, float turnBack, string? stuck, bool warned, string? warnedOnRoadBy = null, bool watched = false)
        {
            Watched = watched;
            DriveThrough = driveThrough;
            TurnBack = turnBack;
            Stuck = stuck;
            Warned = warned;
            WarnedOnRoadBy = warnedOnRoadBy;
        }
    }

    /// <summary>The odds of each way out for this convoy now, and the vehicle that cannot move, if any.</summary>
    public static Odds OddsFor(VehicleCaravan convoy)
    {
        VehiclePawn? stuck = convoy.VehiclesListForReading.FirstOrDefault(Mobility.Stopped);
        float speed = AmbushRule.SpeedTerm(convoy.TicksPerMove, CaravanTicksPerMoveUtility.DefaultTicksPerMove);
        float armour = AmbushRule.ArmourTerm(MeanOuterArmour(convoy), FullArmourNow);
        bool allMove = stuck == null;
        // Framework 0.325.0 (EM33): home, in radio reach, warns of trouble ahead; failing home, since 0.387.0 (the radio's RN27), other
        // travellers heard on the road channel do.
        // Since 0.430.0 home may see what lies ahead through a camera of the convoy's own, and then it warns as well.
        bool watched = ConvoyRadio.SeenFromHome(convoy);
        bool home = watched || ConvoyRadio.InTouch(convoy);
        string? road = home ? null : ConvoyRadio.RoadChannel(convoy);
        bool warned = home || road != null;
        return new Odds(AmbushRule.Chance(AmbushChoice.DriveThrough, speed, armour, allMove, warned, watched),
            AmbushRule.Chance(AmbushChoice.TurnBack, speed, armour, allMove, warned, watched),
            stuck == null ? null : "PhobosAmbush_Stuck".Translate(stuck.LabelShort.Named("VEHICLE")).Resolve(), warned, road, watched);
    }

    /// <summary>The convoy's vehicles' mean sharp armour over their outer parts, Vehicle Framework's own ratings with upgrades.</summary>
    static float MeanOuterArmour(VehicleCaravan convoy)
    {
        float sum = 0f;
        int vehicles = 0;
        foreach (VehiclePawn vehicle in convoy.VehiclesListForReading)
        {
            if (OuterParts(vehicle).Count == 0) continue;
            sum += OuterArmour(vehicle);
            vehicles++;
        }
        return vehicles == 0 ? 0f : sum / vehicles;
    }

    static List<VehicleComponent> OuterParts(VehiclePawn vehicle) =>
        vehicle.statHandler?.components?.Where(p => p.Depth == VehicleComponent.VehiclePartDepth.External).ToList() ?? new List<VehicleComponent>();

    /// <summary>One vehicle's mean sharp armour over its outer parts.</summary>
    static float OuterArmour(VehiclePawn vehicle)
    {
        List<VehicleComponent> outer = OuterParts(vehicle);
        return outer.Count == 0 ? 0f : outer.Average(p => p.ArmorRating(DamageArmorCategoryDefOf.Sharp, out _));
    }

    static float FullArmourNow => OptionalMods.IsActive(OptionalMods.CombatExtended) ? FullArmourCombatExtended : FullArmour;

    /// <summary>
    /// Getting through costs some hits (the owner's answer of 26 Nov 2026 on the Decisions page): each vehicle takes
    /// <see cref="AmbushRule.GauntletHits"/> on outer parts, each lessened by its own armour. Which part a hit lands on is where the shot
    /// fell, not a second roll of the outcome. Returns the hits taken.
    /// </summary>
    static int RunGauntlet(VehicleCaravan convoy)
    {
        int hits = 0;
        float full = FullArmourNow;
        foreach (VehiclePawn vehicle in convoy.VehiclesListForReading)
        {
            List<VehicleComponent> outer = OuterParts(vehicle);
            if (outer.Count == 0) continue;
            float damage = AmbushRule.HitDamage(AmbushRule.ArmourTerm(OuterArmour(vehicle), full));
            for (int i = 0; i < AmbushRule.GauntletHits; i++)
            {
                VehicleComponent part = outer.RandomElement();
                part.SetHealth(Mathf.Max(0f, part.Health - damage));
                hits++;
            }
            if (Seen.Wants("vehicles.road-gauntlet", vehicle)) Seen.Note("vehicles.road-gauntlet", vehicle, damage.ToString("0.#") + " a hit");
        }
        return hits;
    }

    /// <summary>
    /// Asks the player, holding the game's ambush until they choose. The game's dialog cannot be closed but by an option (no cancel, no
    /// accept key), and it closes before the option's action runs, so the choice is made only in the options' actions. False when nobody could
    /// lie in wait, and the game's ambush is to run as it would.
    /// </summary>
    public static bool Offer(IncidentWorker_Ambush worker, IncidentParms parms)
    {
        if (!ChooseAmbushers(worker, parms)) return false;
        var convoy = (VehicleCaravan)parms.target;
        Odds odds = OddsFor(convoy);
        Faction? ambushers = parms.faction;
        string who = ambushers?.Name ?? (worker is IncidentWorker_Ambush_ManhunterPack ? "PhobosAmbush_Animals" : "PhobosAmbush_Unknown").Translate().Resolve();
        string text = "PhobosAmbush_Text".Translate(convoy.LabelCap.Named("CONVOY"), who.Named("WHO")).Resolve();
        if (odds.WarnedOnRoadBy is { } road)
        {
            text += "\n\n" + "PhobosAmbush_WarnedOnRoad".Translate(road.Named("WHO")).Resolve();
            if (Seen.Wants("vehicles.road-channel", convoy.VehiclesListForReading.FirstOrDefault(), "warned"))
                Seen.Note("vehicles.road-channel", convoy.VehiclesListForReading.FirstOrDefault(), road, "warned");
        }
        else if (odds.Watched)
        {
            text += "\n\n" + "PhobosAmbush_Watched".Translate().Resolve();
            if (Seen.Wants("vehicles.road-watched", convoy.VehiclesListForReading.FirstOrDefault()))
                Seen.Note("vehicles.road-watched", convoy.VehiclesListForReading.FirstOrDefault(), odds.DriveThrough.ToStringPercent() + " to drive through");
        }
        else if (odds.Warned)
        {
            text +="\n\n" + "PhobosAmbush_Warned".Translate().Resolve();
            if (Seen.Wants("vehicles.radio-reach", convoy.VehiclesListForReading.FirstOrDefault(), "warned"))
                Seen.Note("vehicles.radio-reach", convoy.VehiclesListForReading.FirstOrDefault(), "ambush warned", "warned");
        }
        if (TakePay(ambushers)) text += "\n\n" + "PhobosAmbush_PayText".Translate(who.Named("WHO")).Resolve();
        var node = new DiaNode(text);
        DiaOption Option(string label, AmbushChoice choice)
        {
            var option = new DiaOption(label)
            {
                resolveTree = true,
                action = () => Choose(worker, parms, choice),
            };
            // Paying needs nobody to drive: a convoy with a wreck in it may still buy its way out.
            string? refused = choice switch
            {
                AmbushChoice.Fight => null,
                AmbushChoice.Pay => PayRefusal(convoy, parms),
                _ => odds.Stuck,
            };
            if (refused != null) option.Disable(refused);
            return option;
        }
        node.options.Add(Option("PhobosAmbush_Fight".Translate().Resolve(), AmbushChoice.Fight));
        node.options.Add(Option("PhobosAmbush_DriveThrough".Translate(odds.DriveThrough.ToStringPercent().Named("CHANCE")).Resolve(), AmbushChoice.DriveThrough));
        node.options.Add(Option("PhobosAmbush_TurnBack".Translate(odds.TurnBack.ToStringPercent().Named("CHANCE"),
            AmbushRule.TurnBackHoldHours.ToString("0").Named("HOURS")).Resolve(), AmbushChoice.TurnBack));
        if (TakePay(ambushers))
            node.options.Add(Option("PhobosAmbush_Pay".Translate(Price(parms).Named("SILVER"), PayChance(convoy).ToStringPercent().Named("CHANCE")).Resolve(), AmbushChoice.Pay));
        Find.WindowStack.Add(new Dialog_NodeTree(node, delayInteractivity: true, radioMode: false, "PhobosAmbush_Title".Translate().Resolve()));
        return true;
    }

    /// <summary>
    /// The player's choice. To fight is the game's ambush. A way out rolls <b>the named roll "drive through or turn back"</b> once, at
    /// <see cref="OddsFor"/>: getting through keeps the convoy's way; turning back stops it and holds it <see cref="AmbushRule.TurnBackHoldHours"/>
    /// hours; a failed roll is the game's ambush. To pay rolls <b>"they take the silver"</b> once, at <see cref="PayChance"/>; refused, no silver is lost.
    /// </summary>
    public static void Choose(IncidentWorker_Ambush worker, IncidentParms parms, AmbushChoice choice)
    {
        var convoy = (VehicleCaravan)parms.target;
        if (choice == AmbushChoice.Fight || convoy.Destroyed)
        {
            RunGameAmbush(worker, parms);
            return;
        }
        Odds odds = OddsFor(convoy);
        bool pay = choice == AmbushChoice.Pay;
        if (pay && PayRefusal(convoy, parms) is { } refusal)
        {
            Messages.Message(refusal, convoy, MessageTypeDefOf.RejectInput, historical: false);
            RunGameAmbush(worker, parms);
            return;
        }
        float chance = pay ? PayChance(convoy) : choice == AmbushChoice.DriveThrough ? odds.DriveThrough : odds.TurnBack;
        bool away = Rand.Chance(chance);
        VehicleSystemsMod.Logger.Debug("Ambush on " + convoy.LabelCap + ": " + choice + " at " + chance.ToStringPercent() + ", " + (away ? "got away" : "caught"));
        if (Seen.Wants("vehicles.road-ambush", convoy.VehiclesListForReading.FirstOrDefault(), choice.ToString()))
            Seen.Note("vehicles.road-ambush", convoy.VehiclesListForReading.FirstOrDefault(), chance.ToStringPercent() + ", " + (away ? "away" : "caught"), choice.ToString());
        if (!away)
        {
            Messages.Message((pay ? "PhobosAmbush_PayRefused".Translate((parms.faction?.Name ?? "").Named("WHO")) : "PhobosAmbush_Caught".Translate(convoy.LabelCap.Named("CONVOY")))
                .Resolve(), convoy, MessageTypeDefOf.ThreatBig, historical: false);
            RunGameAmbush(worker, parms);
            return;
        }
        if (choice == AmbushChoice.TurnBack)
        {
            // The wait alone stops it (its vehicles refuse to move while it lasts), so it keeps its route and drives on when the wait ends
            // (Framework 0.398.1: stopping its pather threw the route away).
            WorldComponent_PhobosRoadWork.Current?.Hold(convoy, Find.TickManager.TicksGame + (int)(AmbushRule.TurnBackHoldHours * GenDate.TicksPerHour), RoadGround.HoldAmbush, null);
        }
        string text = choice switch
        {
            AmbushChoice.Pay => "PhobosAmbush_Paid".Translate(convoy.LabelCap.Named("CONVOY"), Stacks.Spend(Silver(convoy), Price(parms)).Named("SILVER"),
                (parms.faction?.Name ?? "").Named("WHO")).Resolve(),
            AmbushChoice.DriveThrough => "PhobosAmbush_DroveThrough".Translate(convoy.LabelCap.Named("CONVOY"), RunGauntlet(convoy).Named("HITS")).Resolve(),
            _ => "PhobosAmbush_TurnedBack".Translate(convoy.LabelCap.Named("CONVOY"), AmbushRule.TurnBackHoldHours.ToString("0").Named("HOURS")).Resolve(),
        };
        Messages.Message(text, convoy, MessageTypeDefOf.PositiveEvent, historical: true);
        string how = (choice switch
        {
            AmbushChoice.Pay => "PhobosAmbush_LogPaid".Translate(),
            AmbushChoice.DriveThrough => "PhobosAmbush_LogDrove".Translate(),
            _ => "PhobosAmbush_LogTurned".Translate(),
        }).Resolve();
        foreach (VehiclePawn vehicle in convoy.VehiclesListForReading) VehicleStory.Of(vehicle, RoadWorkDefOf.PhobosLog_AmbushEscaped, detail: how);
    }

    static void RunGameAmbush(IncidentWorker_Ambush worker, IncidentParms parms)
    {
        running = true;
        try { GameAmbush?.Invoke(worker, new object[] { parms }); }
        finally
        {
            running = false;
            lyingInWait = null;
        }
    }

    /// <summary>Whether a convoy that turned back is still waiting (read by the caravan's move check: off a map only, and only while any wait).</summary>
    public static bool Holding(VehiclePawn vehicle) =>
        WorldComponent_PhobosRoadWork.Current is { AnyHolds: true } work && vehicle.GetVehicleCaravan() is { } convoy
        && work.HeldUntil(convoy) > Find.TickManager.TicksGame;
}

/// <summary>
/// The game's ambush on a convoy of the player's vehicles waits for the player's choice (Framework 0.322.0, EM44). The game builds the
/// ambush in one protected method with no extension point; this prefix skips it only to ask first, and the choice runs it as it was
/// (<see cref="AmbushChoices.Choose"/>). The incident counts as fired, as the game would count it.
/// </summary>
[HarmonyPatch(typeof(IncidentWorker_Ambush), "TryExecuteWorker")]
public static class AmbushChoicePatch
{
    public static bool Prefix(IncidentWorker_Ambush __instance, IncidentParms parms, ref bool __result)
    {
        if (!AmbushChoices.Offers(parms) || !AmbushChoices.Offer(__instance, parms)) return true;
        __result = true;
        return false;
    }
}

/// <summary>
/// The ambush that comes is by those the player was told of (Framework 0.415.0). The game's ambush chooses its faction as it makes the attackers,
/// and has no way to be given one, so while that ambush runs from our choice its chooser answers with the faction already chosen; at any
/// other time this does nothing. First, so another mod's change to the chooser cannot choose again.
/// </summary>
[HarmonyPatch(typeof(PawnGroupMakerUtility), nameof(PawnGroupMakerUtility.TryGetRandomFactionForCombatPawnGroup))]
public static class AmbushFactionPatch
{
    [HarmonyPriority(Priority.First)]
    public static bool Prefix(ref Faction faction, ref bool __result)
    {
        if (AmbushChoices.Decided is not { } decided) return true;
        faction = decided;
        __result = true;
        return false;
    }
}
