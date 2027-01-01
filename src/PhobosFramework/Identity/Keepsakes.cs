using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Correspondence;
using Phobos.Framework.Incidents;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Identity;

/// <summary>
/// Somebody's personal effects, kept only when the player asks (Framework 0.473.0; docs/development/identity-keepsakes-and-duplicates.md, KS1 to
/// KS7): a mark on a body or a living colonist, or a bench that keeps everyone's; the effects drop at the act, as the body is cremated, butchered,
/// buried or destroyed any other way, and nothing waits for them (the owner, 5 Dec 2026). One for each person, ever.
/// <para>Cost: nothing per tick. A body being destroyed asks one set while anything is marked or a bench's job holds a body; the effects are made
/// once, and put down at the next tick.</para>
/// </summary>
public static class Keepsakes
{
    /// <summary>The player's choice of when a kept mind's owner counts as gone (Framework 0.1065.0; the owner's card sv2-keepsake-when, 31 Dec 2026).</summary>
    static bool AtBurial => FrameworkMod.Settings.keepsakesWhen == KeepsakesWhen.BodyGone;

    static GameComponent_PhobosIdentity? Kept => IdentityCards.Kept;

    /// <summary>Whether this person's effects are to be kept when their body goes.</summary>
    public static bool Marked(Pawn pawn) => Kept?.marked.Contains(Persons.Of(pawn)) == true;

    /// <summary>Whether this person's effects have been kept already: there is only ever one.</summary>
    public static bool KeptAlready(Pawn pawn) => Kept?.kept.Contains(Persons.Of(pawn)) == true;

    /// <summary>Whether this person's effects may be marked to be kept, and if not, why not.</summary>
    public static AcceptanceReport MayMark(Pawn pawn)
    {
        if (!pawn.RaceProps.Humanlike) return false;
        if (KeptAlready(pawn)) return "PhobosIdentity_KeepAlreadyKept".Translate(pawn.LabelShort.Named("NAME")).Resolve();
        if (!pawn.Dead && !IdentityCards.Ours(pawn)) return "PhobosIdentity_KeepNotOurs".Translate(pawn.LabelShort.Named("NAME")).Resolve();
        return true;
    }

    /// <summary>Marks this person's effects to be kept, or takes the mark off (KS1, KS3), and says which.</summary>
    public static void Toggle(Pawn pawn)
    {
        AcceptanceReport may = MayMark(pawn);
        if (Kept is not { } kept || !may.Accepted)
        {
            if (!may.Reason.NullOrEmpty()) Messages.Message(may.Reason, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        bool on = kept.marked.Add(Persons.Of(pawn));
        if (!on) kept.marked.Remove(Persons.Of(pawn));
        string text = (on ? pawn.Dead ? "PhobosIdentity_KeepMarkedBody" : "PhobosIdentity_KeepMarkedLiving" : "PhobosIdentity_KeepUnmarked")
            .Translate(pawn.LabelShort.Named("NAME")).Resolve();
        Messages.Message(text, IdentityCards.Spot(pawn) is { Spawned: true } spot ? new LookTargets(spot) : LookTargets.Invalid, MessageTypeDefOf.SilentInput, historical: false);
        if (on && Seen.Wants("framework.keepsake-marked", pawn, pawn.Dead ? "body" : "living"))
            Seen.Note("framework.keepsake-marked", pawn, pawn.LabelShort, pawn.Dead ? "body" : "living");
    }

    /// <summary>A bench keeps everyone's effects from now on, or no longer (KS4), and says which.</summary>
    public static void SetKeepAll(CompPhobosKeepEffects bench, bool on)
    {
        bench.keepAll = on;
        Messages.Message((on ? "PhobosIdentity_KeepAllNowOn" : "PhobosIdentity_KeepAllNowOff").Translate(bench.parent.LabelShort.Named("BENCH")), bench.parent,
            MessageTypeDefOf.SilentInput, historical: false);
    }

    // ---- The act ----

    /// <summary>Whether whoever this body was is alive in another, or their mind is kept: nothing of theirs is kept yet, and the mark waits for their real end. An old
    /// shell is nobody, whatever the player chose.</summary>
    /// <param name="destroyed">The body is being destroyed, and a mind still in it goes too.</param>
    static bool LivesOn(Pawn pawn, bool destroyed) => Persons.LeftBehind(pawn) || !AtBurial && Persons.Kept(Persons.Of(pawn), destroyed ? pawn : null);

    /// <summary>Whether nothing could want keeping: no mark and no bench's body waiting. Asked first as every body is destroyed.</summary>
    internal static bool Idle => Kept is not { } kept || kept.marked.Count == 0 && kept.billBodies.Count == 0;

    /// <summary>
    /// A bench's job is about to take these bodies (KS4): each is noted with how it goes (cremated, butchered), and whether the bench keeps
    /// everyone's effects. Called as the job's toils are made, so again after a load.
    /// </summary>
    internal static void BillTakes(Job job)
    {
        if (Kept is not { } kept || job.bill?.recipe is not { } recipe || job.targetQueueB is not { Count: > 0 } queue) return;
        Thing? bench = job.bill.billStack?.billGiver as Thing;
        bool keep = bench is ThingWithComps withComps && withComps.GetComp<CompPhobosKeepEffects>() is { keepAll: true };
        string how = recipe.specialProducts?.Contains(SpecialProductType.Butchery) == true ? "butchered" : recipe.products.NullOrEmpty() ? "cremated" : "used";
        // A queue the size of a colony's bodies is never more than a few dozen; one left by a job that never finished goes at the next body.
        if (kept.billBodies.Count > 200) kept.billBodies.Clear();
        foreach (LocalTargetInfo target in queue)
            if (target.Thing is Corpse { InnerPawn.RaceProps.Humanlike: true } corpse)
            {
                kept.billBodies[corpse.thingIDNumber] = (how, keep);
                if (keep && Seen.Wants("framework.keepsake-bench", corpse.InnerPawn, how)) Seen.Note("framework.keepsake-bench", corpse.InnerPawn, bench?.LabelShort ?? "?", how);
            }
    }

    /// <summary>A body is being destroyed (KS2): where its person is marked, or a keeping bench took it, their effects drop where it was.</summary>
    internal static void BodyGone(Corpse corpse)
    {
        if (Kept is not { } kept || corpse.InnerPawn is not { RaceProps.Humanlike: true } pawn) return;
        string how = "destroyed";
        bool bench = false;
        if (kept.billBodies.Remove(corpse.thingIDNumber, out (string How, bool Keep) bill))
        {
            how = bill.How;
            bench = bill.Keep;
        }
        if (!bench && !kept.marked.Contains(Persons.Of(pawn)) || kept.kept.Contains(Persons.Of(pawn)) || LivesOn(pawn, destroyed: true)) return;
        if (corpse.MapHeld is { } map) Make(pawn, how, map, corpse.PositionHeld, null);
        else if (corpse.ParentHolder is Pawn_InventoryTracker carried) Make(pawn, how, null, IntVec3.Invalid, carried.innerContainer);
        // Anywhere else (a body destroyed out on the world map with nobody carrying it), the mark stays, and nothing is made.
    }

    /// <summary>A marked body has gone into a grave (KS2): the effects drop beside it.</summary>
    internal static void Buried(Corpse corpse, Building_Grave grave)
    {
        if (Kept is not { } kept || corpse.InnerPawn is not { RaceProps.Humanlike: true } pawn || grave.MapHeld is not { } map) return;
        if (!kept.marked.Contains(Persons.Of(pawn)) || kept.kept.Contains(Persons.Of(pawn)) || LivesOn(pawn, destroyed: false)) return;
        Make(pawn, "buried", map, grave.PositionHeld, null);
    }

    /// <summary>
    /// What kept somebody's mind is destroyed, and they with it (Framework 0.1065.0): where they are marked, their effects drop there. For the tie-in with a mod that keeps
    /// minds; <paramref name="pawn"/> is the body it told the death on.
    /// </summary>
    public static void MindGone(Pawn pawn, Map? map, IntVec3 at)
    {
        if (Kept is not { } kept || map == null || !kept.marked.Contains(Persons.Of(pawn)) || kept.kept.Contains(Persons.Of(pawn))) return;
        Make(pawn, "stack", map, at, null);
    }

    /// <summary>For testing: keeps this body's person's effects now, as if it had been destroyed where it lies.</summary>
    internal static bool KeepNow(Corpse corpse)
    {
        if (Kept is not { } kept || corpse.InnerPawn is not { RaceProps.Humanlike: true } pawn || corpse.MapHeld is not { } map || kept.kept.Contains(Persons.Of(pawn)) || LivesOn(pawn, destroyed: false)) return false;
        Make(pawn, "destroyed", map, corpse.PositionHeld, null);
        return true;
    }

    static void Make(Pawn pawn, string how, Map? map, IntVec3 at, ThingOwner? into)
    {
        if (Kept is not { } kept) return;
        // Keeping a stranger's things is reading them: their cards open, and each kind says what it makes of them.
        if (!IdentityCards.Readable(pawn)) IdentityCards.Search(pawn, null, quiet: true);
        var effects = (PhobosPersonalEffects)ThingMaker.MakeThing(IdentityDefOf.PhobosIdentity_Effects);
        effects.Fill(pawn, how, IdentityCards.For(pawn), CloseTo(pawn));
        IdentityCards.Changed();
        kept.kept.Add(Persons.Of(pawn));
        kept.marked.Remove(Persons.Of(pawn));
        if (into != null) into.TryAdd(effects);
        else if (map != null) kept.drops.Add((effects, map, at));
        NamedArgument name = pawn.LabelShort.Named("NAME");
        TaggedString said = how switch
        {
            "butchered" => "PhobosIdentity_KeptButchered".Translate(name),
            "cremated" => "PhobosIdentity_KeptCremated".Translate(name),
            "buried" => "PhobosIdentity_KeptBuried".Translate(name),
            "used" => "PhobosIdentity_KeptUsed".Translate(name),
            "stack" => "PhobosIdentity_KeptWithStack".Translate(name),
            _ => "PhobosIdentity_KeptDestroyed".Translate(name),
        };
        Messages.Message(said, map != null && at.IsValid ? new LookTargets(at, map) : LookTargets.Invalid,
            MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("framework.keepsake-made", pawn, how)) Seen.Note("framework.keepsake-made", pawn, effects.cards.Count + " cards", how);
    }

    /// <summary>Puts down the effects made since the last tick, beside where the body went (never while the game is destroying things).</summary>
    internal static void PutDown(GameComponent_PhobosIdentity kept)
    {
        if (kept.drops.Count == 0) return;
        foreach ((Thing item, Map map, IntVec3 at) in kept.drops)
            if (!item.Destroyed && Find.Maps.Contains(map)) GenPlace.TryPlaceThing(item, at.InBounds(map) ? at : map.Center, map, ThingPlaceMode.Near);
        kept.drops.Clear();
    }

    /// <summary>
    /// Who of the colony was close to this person (KS6): family and others by relation, friends by opinion, and those who wrote to them. Their ID
    /// numbers, kept with the effects, since the person may be forgotten by the game later.
    /// </summary>
    static List<int> CloseTo(Pawn pawn)
    {
        var close = new List<int>();
        foreach (Pawn each in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists)
        {
            if (each == pawn || each.relations == null) continue;
            bool near = each.GetRelations(pawn).Any() || each.relations.OpinionOf(pawn) >= Pawn_RelationsTracker.FriendOpinionThreshold
                || Correspondences.All.Any(pair => pair.AreBoth(each, pawn))
                || Correspondences.Past.Any(past => past.oursId == Persons.Of(each) && past.otherId == Persons.Of(pawn) || past.oursId == Persons.Of(pawn) && past.otherId == Persons.Of(each));
            if (near) close.Add(Persons.Of(each));
        }
        return close;
    }

    // ---- Giving and sending home ----

    /// <summary>Sends <paramref name="pawn"/> to pick up these effects and keep them (KS6), or says why not.</summary>
    public static void OrderGive(Pawn pawn, PhobosPersonalEffects effects)
    {
        if (!pawn.CanReserveAndReach(effects, PathEndMode.Touch, Danger.Deadly))
        {
            Messages.Message("PhobosIdentity_GiveUnreachable".Translate(pawn.LabelShort.Named("PAWN"), effects.personName.Named("NAME")), effects, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(IdentityDefOf.PhobosIdentity_TakeEffects, effects), JobTag.Misc);
    }

    /// <summary>
    /// <paramref name="pawn"/> takes these effects into their own things (KS6). Somebody close to the dead remembers them by it, a mood for a while;
    /// anybody else just carries it.
    /// </summary>
    public static void Give(Pawn pawn, PhobosPersonalEffects effects)
    {
        if (effects.Destroyed || pawn.inventory == null) return;
        if (effects.Spawned) effects.DeSpawn();
        else effects.holdingOwner?.Remove(effects);
        if (!pawn.inventory.innerContainer.TryAdd(effects)) return;
        effects.givenTo = pawn.LabelShort;
        effects.givenAt = Find.TickManager.TicksAbs;
        bool close = effects.closeIds.Contains(Persons.Of(pawn));
        if (close && pawn.needs?.mood?.thoughts?.memories is { } memories && ThoughtMaker.MakeThought(IdentityDefOf.PhobosIdentity_HasKeepsake) is Thought_PhobosKeepsake thought)
        {
            thought.person = effects.personName;
            memories.TryGainMemory(thought);
        }
        Messages.Message((close ? "PhobosIdentity_GivenClose" : "PhobosIdentity_Given").Translate(pawn.LabelShort.Named("PAWN"), effects.personName.Named("NAME")), pawn,
            close ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("framework.keepsake-given", pawn, close ? "close" : "other")) Seen.Note("framework.keepsake-given", pawn, effects.personName, close ? "close" : "other");
    }

    /// <summary>Why these effects cannot go home to this faction, or nothing where they can.</summary>
    public static AcceptanceReport MayReturn(PhobosPersonalEffects effects, Faction? to)
    {
        if (to == null || effects.faction != to) return "PhobosIdentity_ReturnNotTheirs".Translate(effects.personName.Named("NAME")).Resolve();
        if (to.IsPlayer || to.defeated) return "PhobosIdentity_ReturnNobody".Translate(effects.personName.Named("NAME")).Resolve();
        return true;
    }

    /// <summary>
    /// Sends these effects home to their faction (KS7), and they write back. Where the colony did not kill them, thanks and a little goodwill; where it
    /// did, the storyteller's say in trouble chooses how it is taken (<see cref="KeepsakeRule.Receive"/>), from slightly appreciated to a slap in the
    /// face. A year's goodwill from these is capped either way (<see cref="KeepsakeRule"/>). The effects are gone once sent.
    /// </summary>
    public static void Return(PhobosPersonalEffects effects, Faction faction, GlobalTargetInfo where)
    {
        if (Kept is not { } kept || !MayReturn(effects, faction).Accepted) return;
        int year = GenDate.Year(Find.TickManager.TicksAbs, 0f);
        string variant;
        int amount;
        if (!effects.byColony)
        {
            variant = "thanks";
            amount = Moved(kept, faction, year, "thanks", KeepsakeRule.ThanksEach, KeepsakeRule.ThanksEachYear);
        }
        else
        {
            KeepsakeReception reception = KeepsakeRule.Receive(StoryMercy.Share(), faction.PlayerGoodwill, Rand.Value);
            variant = reception.ToString().ToLowerInvariant();
            amount = Moved(kept, faction, year, "enemy", KeepsakeRule.GoodwillOf(reception), KeepsakeRule.EnemyEachYear);
            if (reception == KeepsakeReception.Slap) StoryMercy.Note();
        }
        if (amount != 0) Faction.OfPlayer.TryAffectGoodwillWith(faction, amount, canSendMessage: false, canSendHostilityLetter: true, IdentityDefOf.PhobosIdentity_EffectsReturned, where);
        string name = effects.personName, people = faction.Name;
        TaggedString text = variant switch
        {
            "thanks" => "PhobosIdentity_ReturnThanks".Translate(name.Named("NAME"), people.Named("FACTION")),
            "appreciated" => "PhobosIdentity_ReturnAppreciated".Translate(name.Named("NAME"), people.Named("FACTION")),
            "slap" => "PhobosIdentity_ReturnSlap".Translate(name.Named("NAME"), people.Named("FACTION")),
            _ => "PhobosIdentity_ReturnColdly".Translate(name.Named("NAME"), people.Named("FACTION")),
        };
        if (amount != 0) text += "\n\n" + "PhobosIdentity_ReturnGoodwill".Translate(amount.ToStringWithSign().Named("GOODWILL"), people.Named("FACTION"));
        else if (variant is "thanks" or "appreciated" or "slap") text += "\n\n" + "PhobosIdentity_ReturnNoMore".Translate(people.Named("FACTION"));
        Find.LetterStack.ReceiveLetter("PhobosIdentity_ReturnLabel".Translate(name.Named("NAME")), text,
            amount > 0 ? LetterDefOf.PositiveEvent : amount < 0 ? LetterDefOf.NegativeEvent : LetterDefOf.NeutralEvent, new LookTargets(where));
        if (Seen.Wants("framework.keepsake-returned", null, variant)) Seen.Note("framework.keepsake-returned", null, people + " " + amount.ToStringWithSign(), variant);
        effects.holdingOwner?.Remove(effects);
        if (!effects.Destroyed) effects.Destroy();
    }

    /// <summary>How much goodwill may move now, within the year's cap for this faction and kind, counted as it moves.</summary>
    static int Moved(GameComponent_PhobosIdentity kept, Faction faction, int year, string kind, int amount, int cap)
    {
        string key = faction.loadID + ":" + year + ":" + kind;
        int allowed = KeepsakeRule.Allowed(kept.returned.TryGetValue(key, out int moved) ? moved : 0, amount, cap);
        if (allowed != 0) kept.returned[key] = (kept.returned.TryGetValue(key, out int before) ? before : 0) + System.Math.Abs(allowed);
        return allowed;
    }

    /// <summary>The effects a caravan carries.</summary>
    static IEnumerable<PhobosPersonalEffects> CarriedBy(Caravan caravan) => CaravanInventoryUtility.AllInventoryItems(caravan).OfType<PhobosPersonalEffects>();

    /// <summary>The caravan's button at a town (KS7): hands over every effects of the town's people it carries. Null where it carries none at all.</summary>
    internal static Command? ReturnCommand(Caravan caravan, Settlement town)
    {
        List<PhobosPersonalEffects> carried = CarriedBy(caravan).ToList();
        if (carried.Count == 0) return null;
        List<PhobosPersonalEffects> theirs = carried.Where(each => MayReturn(each, town.Faction).Accepted).ToList();
        var command = new Command_Action
        {
            defaultLabel = "PhobosIdentity_ReturnCommand".Translate(),
            defaultDesc = "PhobosIdentity_ReturnCommandDesc".Translate(town.LabelCap.Named("TOWN"), town.Faction?.Name.Named("FACTION") ?? "?".Named("FACTION")),
            icon = IdentityTextures.Return,
            action = () => ReturnFrom(caravan, town),
        };
        if (theirs.Count == 0) command.Disable("PhobosIdentity_ReturnNoneHere".Translate(town.LabelCap.Named("TOWN")));
        return command;
    }

    /// <summary>Hands over every effects of the town's people the caravan carries, and says how many.</summary>
    public static void ReturnFrom(Caravan caravan, Settlement town)
    {
        List<PhobosPersonalEffects> theirs = CarriedBy(caravan).Where(each => MayReturn(each, town.Faction).Accepted).ToList();
        if (theirs.Count == 0)
        {
            Messages.Message("PhobosIdentity_ReturnNoneHere".Translate(town.LabelCap.Named("TOWN")), caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        foreach (PhobosPersonalEffects each in theirs) Return(each, town.Faction, town);
    }

    /// <summary>Transport pods given as a gift to a town (KS7): the effects of the town's people among them are sent home as above, not as a gift.</summary>
    internal static void FromPods(List<ActiveTransporterInfo> pods, Settlement town)
    {
        if (town?.Faction == null) return;
        foreach (ActiveTransporterInfo pod in pods)
        {
            ThingOwner inside = pod.innerContainer;
            for (int i = inside.Count - 1; i >= 0; i--)
                if (inside[i] is PhobosPersonalEffects effects && MayReturn(effects, town.Faction).Accepted)
                {
                    inside.Remove(effects);
                    Return(effects, town.Faction, town);
                }
        }
    }
}

/// <summary>When somebody's effects are kept, where a mod can keep a mind outside its body. Without one the two are the same.</summary>
public enum KeepsakesWhen
{
    /// <summary>Once they are really gone: no body, and nothing keeps their mind.</summary>
    ReallyGone,
    /// <summary>As their body is buried, burnt or otherwise used up, though their mind is kept and they may come back.</summary>
    BodyGone,
}
