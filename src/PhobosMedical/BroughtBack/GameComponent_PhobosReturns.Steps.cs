using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Health;
using Phobos.Framework.Identity;
using Phobos.Medical.BroughtBack.Rules;
using Phobos.Medical.Care;
using Phobos.Triage;
using Phobos.Triage.Rules;
using Phobos.Triage.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Medical.BroughtBack;

/// <summary>The steps of one return: the stack out of the body (SV169, SV170), a body for them (SV171), the operation (SV173), and who is promised what (SV181).</summary>
public sealed partial class GameComponent_PhobosReturns
{
    /// <summary>What the people of one map are asked to do for the dead just now.</summary>
    sealed class Works
    {
        public readonly List<Thing> TakeOut = new(), Carry = new();
        /// <summary>Whether somebody here is good enough to take a stack out with care; asked once a look.</summary>
        public bool? Doctor;
    }

    [Unsaved] readonly Dictionary<Map, Works> works = new();
    /// <summary>The promised bodies that lie in the warm with no cold store to take them.</summary>
    [Unsaved] internal readonly HashSet<Thing> NoCold = new();
    static readonly List<Thing> nothing = new();

    Works On(Map map)
    {
        if (!works.TryGetValue(map, out Works? found)) works[map] = found = new Works();
        return found;
    }

    /// <summary>The dead here whose stack waits for a good doctor.</summary>
    public List<Thing> ToTakeOut(Map map) => works.TryGetValue(map, out Works? found) ? found.TakeOut : nothing;

    /// <summary>The bodies here that are to be carried: a dead one to the cold, an empty one to a bed.</summary>
    public List<Thing> ToCarry(Map map) => works.TryGetValue(map, out Works? found) ? found.Carry : nothing;

    static void Say(ReturnNote note, CareState state, string key, params NamedArgument[] with) => note.Look = new CareLook(state, key.Translate(with).Resolve());

    void Promise(Thing body, ReturnNote note) => promised[body] = note.Name;

    void Step(ReturnNote note, int now)
    {
        if (note.Copy >= 0)
        {
            Say(note, CareState.NeedsYou, "PhobosBack_WhyAskCopy");
            return;
        }
        // Their own body is gone and they are awake in another for a while: when that ends, they are as dead as anybody, and it goes on then.
        if (!Persons.Empty && Persons.Among(PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists, note.Person) is { } far)
        {
            note.Map = far.MapHeld;
            Say(note, CareState.Waits, "PhobosBack_WhyAway");
            return;
        }
        Thing? where = Persons.StackOf(note.Person);
        if (where == null)
        {
            Lost(note, now);
            return;
        }
        note.LostSince = -1;
        note.Where = where;
        if (where is Corpse theirs) note.Body = theirs;
        if (note.Body is { Destroyed: true }) note.Body = null;
        Map? map = where.MapHeld;
        if (note.Body != null && (where is Corpse || MayMend(note, note.Body))) Promise(note.Body, note);
        if (map is not { IsPlayerHome: true })
        {
            Say(note, CareState.Waits, "PhobosBack_WhyNotHome");
            return;
        }
        note.Map = map;
        if (note.Asking)
        {
            Say(note, CareState.NeedsYou, "PhobosBack_WhyAsk");
            ToTheCold(note, map);
            return;
        }
        if (note.Objects && TriageMod.Settings.partsRespectBeliefs)
        {
            promised.Remove(where);
            if (note.Body != null) promised.Remove(note.Body);
            Say(note, CareState.LeftOut, "PhobosCare_WhyBelief");
            return;
        }
        if (!TriageMod.Settings.enabled)
        {
            Say(note, CareState.Waits, "PhobosBack_WhyOff");
            return;
        }
        if (now < note.NotBefore)
        {
            Say(note, CareState.Waits, "PhobosBack_WhyStopped");
            return;
        }
        if (where is Corpse body) OutOfTheBody(note, body, map, now);
        else Into(note, where, map, now);
    }

    /// <summary>No stack of theirs is anywhere. After an hour it is sure, and a copy of them is all that may be left (SV174).</summary>
    void Lost(ReturnNote note, int now)
    {
        if (note.LostSince < 0) note.LostSince = now;
        Say(note, CareState.Waits, "PhobosBack_WhyLooking");
        if (now - note.LostSince < PhobosReturnRulesDef.Current.gatherTicks) return;
        LetGo(note);
        if (Persons.CopyOf(note.Person) is { } copy)
        {
            (note.Copy, note.Asking, note.Asked) = (copy, true, false);
            Say(note, CareState.NeedsYou, "PhobosBack_WhyAskCopy");
        }
        else notes.Remove(note);
    }

    /// <summary>Whether their own body is still the one they are to wake in.</summary>
    static bool MayMend(ReturnNote note, Corpse body) => !note.BodyLost && note.Choice is (BodyChoice.None or BodyChoice.Own) && Gestators.CouldMend(body, null);

    // ---- The stack out (SV169, SV170) ----

    void OutOfTheBody(ReturnNote note, Corpse body, Map map, int now)
    {
        PhobosReturnRulesDef rules = PhobosReturnRulesDef.Current;
        if (!body.Spawned)
        {
            bool carried = body.ParentHolder is Pawn_CarryTracker;
            Say(note, carried ? CareState.InHand : CareState.NeedsYou, carried ? "PhobosBack_WhyCarried" : "PhobosBack_WhyBuried");
            return;
        }
        // A body outside the home area falls forbidden. It is allowed once, when no enemy is about, so nobody runs into a battle for it.
        if (!note.Allowed && !GenHostility.AnyHostileActiveThreatToPlayer(map))
        {
            note.Allowed = true;
            if (body.IsForbidden(Faction.OfPlayer)) body.SetForbidden(false, warnOnFail: false);
        }
        if (body.IsForbidden(Faction.OfPlayer))
        {
            Say(note, note.Allowed ? CareState.NeedsYou : CareState.Waits, note.Allowed ? "PhobosBack_WhyForbidden" : "PhobosBack_WhyDanger");
            return;
        }
        if (note.WaitsSince < 0) note.WaitsSince = now;
        Works here = On(map);
        bool doctor = here.Doctor ??= map.mapPawns.FreeColonistsSpawned.Any(GoodEnough) || ModsConfig.BiotechActive && map.mapPawns.SpawnedColonyMechs.Any(GoodEnough);
        switch (ReturnRule.WayOut(Gestators.CouldMend(body, null), doctor, (now - note.WaitsSince) / (float)GenDate.TicksPerHour, rules.doctorWaitHours))
        {
            case StackWay.WithCare:
                here.TakeOut.Add(body);
                Say(note, CareState.InHand, "PhobosBack_WhyTakeOut");
                ToTheCold(note, map);
                break;
            case StackWay.WaitForDoctor:
                Say(note, CareState.NeedsYou, "PhobosBack_WhyNoCarefulDoctor", rules.carefulMedicine.Named("LEVEL"));
                ToTheCold(note, map);
                break;
            default:
                Say(note, CareState.InHand, "PhobosBack_WhyQuick");
                if (DefDatabase<DesignationDef>.GetNamedSilentFail("AC_ExtractStackDesignation") is { } mark && map.designationManager.DesignationOn(body, mark) == null)
                {
                    map.designationManager.AddDesignation(new Designation(body, mark));
                    if (Seen.Wants("medical.back-quick", body)) Seen.Note("medical.back-quick", body, note.Name);
                }
                break;
        }
    }

    /// <summary>Whether this is one of the colony's doctors, good enough to take a stack out with care.</summary>
    public static bool GoodEnough(Pawn doctor) => Surgeons.MightDo(doctor) && !doctor.Dead && Doctors.MedicineLevel(doctor) >= PhobosReturnRulesDef.Current.carefulMedicine;

    /// <summary>A promised body that lies in the warm is to be carried to the cold, where there is some; where there is none, the body itself says so.</summary>
    void ToTheCold(ReturnNote note, Map map)
    {
        if (note.Body is not { Spawned: true } body || body.Map != map || IsCold(body.Position, map)) return;
        if (ColdPlaces.Any(map, body)) On(map).Carry.Add(body);
        else NoCold.Add(body);
    }

    public static bool IsCold(IntVec3 at, Map map) => at.GetTemperature(map) <= PhobosReturnRulesDef.Current.coldCelsius;

    /// <summary>A doctor has just taken the stack out of this body: their next step at once, and one message that says how it goes on (SV183).</summary>
    public void TakenOut(Corpse from, Thing stack)
    {
        if (notes.Find(note => note.Body == from && note.Answer == ReturnAnswer.Yes) is not { } theirs) return;
        Look();
        string key = theirs.Choice switch
        {
            BodyChoice.Own => "PhobosBack_SafeOwn",
            BodyChoice.Ready => "PhobosBack_SafeReady",
            BodyChoice.Grown => "PhobosBack_SafeGrown",
            _ => "PhobosBack_SafeWaits",
        };
        Messages.Message(key.Translate(theirs.Name.Named("NAME"), theirs.Look.Why.Named("WHY")), stack, MessageTypeDefOf.PositiveEvent);
    }

    // ---- A body (SV171) ----

    void Into(ReturnNote note, Thing stack, Map map, int now)
    {
        if (note.Gestator != null && InGestator(note, map, now)) return;
        if (note.Sleeve != null && Operate(note, stack, map)) return;
        Pick(note, stack, map);
    }

    /// <summary>A gestator at work for them. False where it is no longer, and another body is looked for.</summary>
    bool InGestator(ReturnNote note, Map map, int now)
    {
        if (note.Gestator is not { Spawned: true } at)
        {
            note.Gestator = null;
            return false;
        }
        GestatorLook look = Gestators.Look(at, note.Body, note.BodyNumber);
        if (!look.Ours)
        {
            note.Gestator = null;
            // It was opened, and they lie beside it or are being carried to a bed.
            if (note.Sleeve is { Destroyed: false, Dead: false }) return false;
            // Somebody pressed Cancel: the player wants it for something else.
            note.NotBefore = now + PhobosReturnRulesDef.Current.afterStoppedTicks;
            note.Choice = BodyChoice.None;
            Say(note, CareState.Waits, "PhobosBack_WhyStopped");
            return true;
        }
        if (look.Body != null) note.BodyNumber = look.Body.thingIDNumber;
        if (look.Spoiled)
        {
            Gestators.Clear(at);
            note.BodyLost |= note.Choice == BodyChoice.Own;
            (note.Gestator, note.BodyNumber, note.Choice) = (null, -1, BodyChoice.None);
            return false;
        }
        if (look.Ready)
        {
            note.Sleeve = look.Body;
            Promise(look.Body!, note);
            if (map.designationManager.DesignationOn(at, DesignationDefOf.Open) == null) map.designationManager.AddDesignation(new Designation(at, DesignationDefOf.Open));
            Say(note, CareState.InHand, "PhobosBack_WhyOpen");
            return true;
        }
        (ThingDef? fuel, float held) = Gestators.FuelOf(at);
        float cost = look.Cost > 0f ? look.Cost : PhobosReturnRulesDef.Current.mendCostGuess;
        int shortOf = fuel == null ? 0 : ReturnRule.ShortOf(cost, look.Progress, held, map.resourceCounter.GetCount(fuel));
        if (!Gestators.Powered(at)) Say(note, CareState.NeedsYou, "PhobosBack_WhyNoPower");
        else if (shortOf > 0) Say(note, CareState.NeedsYou, "PhobosBack_WhyShort", shortOf.Named("COUNT"), fuel!.label.Named("ITEM"));
        else if (!look.Started) Say(note, CareState.InHand, note.Choice == BodyChoice.Own ? "PhobosBack_WhyToGestator" : "PhobosBack_WhyToStart");
        else Say(note, CareState.InHand, note.Choice == BodyChoice.Own ? "PhobosBack_WhyMending" : "PhobosBack_WhyGrowing", look.TicksLeft.ToStringTicksToPeriod().Named("TIME"));
        return true;
    }

    void Pick(ReturnNote note, Thing stack, Map map)
    {
        bool beliefs = TriageMod.Settings.partsRespectBeliefs;
        List<Building> gestators = Gestators.On(map);
        List<Building> free = gestators.Where(static at => Gestators.Free(at)).ToList();
        bool own = !note.BodyLost && note.Body is { Destroyed: false, Spawned: true } body && body.Map == map && NeuralStacks.In(body.InnerPawn) == null
            && Gestators.CouldMend(body, gestators.Count > 0 ? gestators[0] : null);
        Pawn? ready = own && gestators.Count > 0 ? null : Nearest(note, stack, map, beliefs);
        note.Choice = ReturnRule.Choose(new BodiesAtHand(own, gestators.Count, ready != null ? 1 : 0, !beliefs || !note.SameXenotypeOnly));
        switch (note.Choice)
        {
            case BodyChoice.Own or BodyChoice.Grown:
                if (note.Choice == BodyChoice.Own) ToTheCold(note, map);
                if (free.Count == 0)
                {
                    Say(note, CareState.Waits, "PhobosBack_WhyGestatorsBusy");
                    return;
                }
                if (free.Find(static at => Gestators.Powered(at)) is not { } at)
                {
                    Say(note, CareState.NeedsYou, "PhobosBack_WhyNoPower");
                    return;
                }
                if (note.Choice == BodyChoice.Own)
                {
                    On(map).Carry.Remove(note.Body!);
                    Gestators.Mend(at, note.Body!);
                }
                else
                {
                    note.BodyNumber = Gestators.Grow(at, note.Kind is { } kind && kind.race == note.Race ? kind : PawnKindDefOf.Colonist, note.Sex, ReturnRule.AgeToGrow(note.Years, PhobosReturnRulesDef.Current.grownAgeLeast));
                    if (note.BodyNumber < 0) throw new InvalidOperationException("no body could be ordered in " + at.LabelShort);
                }
                note.Gestator = at;
                InGestator(note, map, Find.TickManager.TicksGame);
                break;
            case BodyChoice.Ready:
                note.Sleeve = ready;
                Operate(note, stack, map);
                break;
            default:
                Say(note, CareState.NeedsYou, gestators.Count > 0 ? "PhobosBack_WhyBeliefsBody" : "PhobosBack_WhyNoBody");
                return;
        }
        if (Seen.WantsResult("medical.back-body", note.Gestator != null || note.Sleeve != null, stack, note.Choice.ToString()))
            Seen.Result("medical.back-body", note.Gestator != null && Gestators.Look(note.Gestator, note.Body, note.BodyNumber).Ours || note.Sleeve != null && PromisedTo(note.Sleeve) == note.Name, stack,
                note.Name, note.Choice.ToString());
    }

    /// <summary>The ready empty body nearest to the one they had: nobody else's, with no operation of the player's own on it, and one their beliefs allow.</summary>
    static Pawn? Nearest(ReturnNote note, Thing stack, Map map, bool beliefs)
    {
        if (Gestators.OperationFor(stack) is not { } recipe) return null;
        Pawn? best = null;
        BodyLikeness likest = default;
        IReadOnlyList<Pawn> all = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < all.Count; i++)
        {
            Pawn empty = all[i];
            if (!empty.RaceProps.Humanlike || !EmptyBodies.IsEmpty(empty) || PromisedBodies.For(empty) != null || empty.BillStack.Count > 0 || empty.Faction is { IsPlayer: false }
                || !empty.DevelopmentalStage.Adult() || !Gestators.Takes(empty, recipe)) continue;
            var like = new BodyLikeness(empty.def == note.Race, empty.gender == note.Sex, Math.Abs(empty.ageTracker.AgeBiologicalYearsFloat - note.Years));
            if (beliefs && (note.SameRaceOnly && !like.SameRace || note.SameSexOnly && !like.SameSex || note.SameXenotypeOnly && empty.genes?.Xenotype != note.Xenotype)) continue;
            if (best != null && ReturnRule.Nearer(like, likest) >= 0) continue;
            (best, likest) = (empty, like);
        }
        return best;
    }

    // ---- The operation (SV173) ----

    /// <summary>The stack into the empty body that is theirs. False where that body is no good any more, and another is looked for.</summary>
    bool Operate(ReturnNote note, Thing stack, Map map)
    {
        Pawn empty = note.Sleeve!;
        if (empty.Destroyed || empty.Dead || !EmptyBodies.IsEmpty(empty) || Gestators.OperationFor(stack) is not { } recipe || empty.Spawned && !Gestators.Takes(empty, recipe))
        {
            if (OurBill(note) is { } old) empty.BillStack.Delete(old);
            (note.Sleeve, note.Bill, note.Choice) = (null, -1, BodyChoice.None);
            return false;
        }
        Promise(empty, note);
        if (!empty.Spawned || empty.Map != map)
        {
            Say(note, empty.MapHeld == map ? CareState.InHand : CareState.Waits, empty.MapHeld == map ? "PhobosBack_WhyCarried" : "PhobosBack_WhyNotHome");
            return true;
        }
        if (!empty.InBed())
        {
            bool bed = RestUtility.FindBedFor(empty, empty, checkSocialProperness: false, ignoreOtherReservations: true) != null;
            if (bed) On(map).Carry.Add(empty);
            Say(note, bed ? CareState.InHand : CareState.NeedsYou, bed ? "PhobosBack_WhyToBed" : "PhobosBack_WhyNoBed");
            return true;
        }
        if (OurBill(note) != null)
        {
            Say(note, CareState.InHand, "PhobosCare_WhyOrdered");
            return true;
        }
        int atOnce = PhobosReturnRulesDef.Current.atOnce;
        if (notes.Count(static other => OurBill(other) != null) >= atOnce)
        {
            Say(note, CareState.Waits, "PhobosCare_WhyNext", atOnce.Named("COUNT"));
            return true;
        }
        if (!recipe.AvailableNow)
        {
            Say(note, CareState.NeedsYou, "PhobosBack_WhyResearch");
            return true;
        }
        if (TriagePlanner.Hurt(empty))
        {
            Say(note, CareState.Waits, "PhobosCare_WhyHealing");
            return true;
        }
        int least = Surgeons.LeastLevel(map, recipe, empty, TriageMod.Settings.leastSuccess);
        if (least < 0)
        {
            Say(note, CareState.NeedsYou, "PhobosBack_WhyNoSurgeon");
            return true;
        }
        if (Gestators.Order(stack, empty, recipe) is not { } bill)
        {
            Say(note, CareState.NeedsYou, "PhobosBack_WhyRefused");
            return true;
        }
        bill.allowedSkillRange.min = Math.Max(bill.allowedSkillRange.min, least);
        note.Bill = BillNumber(bill);
        Say(note, CareState.InHand, "PhobosCare_WhyOrdered");
        bool held = EmptyBodies.IsEmpty(empty) && OurBill(note) == bill && Persons.StackOf(note.Person) == stack;
        if (Seen.WantsResult("medical.back-ordered", held, empty, note.Choice.ToString())) Seen.Result("medical.back-ordered", held, empty, note.Name, note.Choice.ToString(),
            new[] { new KeyValuePair<string, double>("asksMedicine", bill.allowedSkillRange.min), new KeyValuePair<string, double>("ordered", notes.Count(static other => OurBill(other) != null)) });
        return true;
    }

    /// <summary>Whether this is an operation of ours, and why it must not go on: somebody is in that body now, or the stack is somebody else's. Null where it may.</summary>
    public string? WhyStop(Pawn into, Bill bill, List<Thing> with)
    {
        if (bill == null || notes.Find(note => note.Bill == BillNumber(bill) && note.Sleeve == into) is not { } theirs) return null;
        if (!EmptyBodies.IsEmpty(into)) return "PhobosBack_StopSomebody".Translate(theirs.Name.Named("NAME"), into.LabelShort.Named("BODY")).Resolve();
        // Where no stack of theirs can be found at this moment, the surgeon holds it: only another one's is a reason to stop.
        return Persons.StackOf(theirs.Person) is { } stack && !with.Contains(stack) ? "PhobosBack_StopStack".Translate(theirs.Name.Named("NAME")).Resolve() : null;
    }
}
