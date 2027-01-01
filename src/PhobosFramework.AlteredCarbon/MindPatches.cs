using System;
using HarmonyLib;
using Phobos.Framework.Health;
using Phobos.Framework.Identity;
using RimWorld;
using Verse;

namespace Phobos.Framework.AlteredCarbon;

/// <summary>
/// Where Altered Carbon moves a mind (Framework 0.1065.0; docs/development/other-mods/altered-carbon-plans.md, step 11). Each patch only listens: none changes what
/// their mod does. They are put in together or not at all, for half of them would give one person's letters to another.
/// </summary>
static class MindPatches
{
    /// <summary>More than 0 while a cast begins or ends: a body is written over then, and nobody moves.</summary>
    static int castChanging;

    /// <summary>More than 0 while a stored mind is destroyed: they write it over a made-up body and let that die.</summary>
    static int erasing;

    /// <summary>The made-up body a destroyed mind was last written over, where its death is the person's.</summary>
    static Pawn? diesIn;

    /// <summary>Where the stack being destroyed stood, for it is off the map before its mind is.</summary>
    static (Thing Stack, Map Map, IntVec3 At)? wentFrom;

    internal static string? Apply(Harmony harmony)
    {
        try
        {
            // A mind is saved: our mark of who it is goes in beside it.
            harmony.Patch(Theirs.SaveMind, postfix: Ours(nameof(MindSaved)));
            // A stack is read from a save: it is met, so that its mind counts as kept.
            harmony.Patch(Theirs.SaveHolder, postfix: Ours(nameof(HolderSaved)));
            // A mind is read off a body: it is whoever is awake there.
            harmony.Patch(Theirs.ReadFromBody, postfix: Ours(nameof(MindRead)));
            // A mind is copied from one record into another: the same person, or a copy of them where a stack was duplicated.
            harmony.Patch(Theirs.CopyMind, postfix: Ours(nameof(MindCopied)));
            // A mind is written over a body: its person lives there from now on. The prefix reads who they are, and who lived there, before it is done.
            harmony.Patch(Theirs.WriteOver, prefix: Ours(nameof(BeforeWriting)), postfix: Ours(nameof(Written)));
            // A cast begins: the far body is borrowed, and nobody moves. A finalizer, so that a fault in theirs never leaves us deaf to the next move.
            harmony.Patch(Theirs.StartCast, prefix: Ours(nameof(CastChanges)), postfix: Ours(nameof(CastBegan)), finalizer: Ours(nameof(CastChanged)));
            // A cast ends: the far body is its own again.
            harmony.Patch(Theirs.EndCast, prefix: Ours(nameof(CastChanges)), postfix: Ours(nameof(CastEnded)), finalizer: Ours(nameof(CastChanged)));
            // A stack is destroyed: where it was is remembered, so that keepsakes drop there.
            harmony.Patch(Theirs.DestroyStack, prefix: Ours(nameof(StackGoes)), finalizer: Ours(nameof(StackWent)));
            // The mind in it dies with it, in a made-up body: that death is the person's, or nobody's where they live elsewhere.
            harmony.Patch(Theirs.EraseMind, prefix: Ours(nameof(Erases)), finalizer: Ours(nameof(Erased)));
            // A stack is taken out of a body: from now on the mind is kept in a thing.
            harmony.Patch(Theirs.TakeOut, postfix: Ours(nameof(TakenOut)));
            // A body is left empty, as a grown one is from the start: nobody lives in it.
            harmony.Patch(Theirs.MakeSleeve, postfix: Ours(nameof(SleeveMade)));
            // The game's own: a body with a stack is dying, and what its person chose is read off it while it is there. And their made-up bodies die for nobody.
            harmony.Patch(AccessTools.Method(typeof(Pawn), nameof(Pawn.Kill)), prefix: Ours(nameof(BodyDies)));
            return null;
        }
        catch (Exception error)
        {
            harmony.UnpatchAll(harmony.Id);
            return "a patch did not go in: " + error.GetType().Name + ", " + error.Message;
        }
    }

    static HarmonyMethod Ours(string name) => new(AccessTools.Method(typeof(MindPatches), name));

    // ---- Who a mind is ----

    static void MindSaved(object __instance) => Minds.Expose(__instance);

    static void HolderSaved(Thing __instance)
    {
        if (Scribe.mode == LoadSaveMode.PostLoadInit && Theirs.MindIn(__instance) is { } mind && Theirs.Says(mind)) Minds.Met(__instance);
    }

    static void MindRead(object __instance, Pawn __0)
    {
        if (__0 == null) return;
        Minds.ReadFrom(__instance, __0);
        Minds.Met(Theirs.StackOf(__instance));
    }

    static void MindCopied(object __instance, object __0, bool __1)
    {
        if (!Theirs.Says(__0)) return;
        Minds.Copied(__instance, __0, __1);
        Minds.Met(Theirs.StackOf(__instance));
    }

    // ---- Into a body ----

    sealed class Writing
    {
        internal Mark Who = null!;
        internal Pawn? From;
        internal string Name = "";
        internal bool Ours;
    }

    static void BeforeWriting(object __instance, Pawn __0, bool __1, out Writing? __state)
    {
        __state = null;
        // They also write a mind over a made-up body only to show it, and then say that nothing else changes.
        if (!__1 || castChanging > 0 || __0 == null) return;
        __state = new Writing
        {
            Who = Minds.Of(__instance),
            From = Theirs.HostPawn(__instance),
            Name = __0.LabelShortCap,
            Ours = __0.Faction == Faction.OfPlayer && !Persons.LeftBehind(__0),
        };
    }

    static void Written(object __instance, Pawn __0, Writing? __state)
    {
        if (__state == null) return;
        Mark who = __state.Who;
        Pawn? from = __state.From != null && __state.From != __0 && !Theirs.StandIn(__state.From) ? __state.From : null;
        // Their own mind written over them again, as an edit of it does.
        if (Persons.SettledOf(__0) == who.Person && !Persons.LeftBehind(__0)) return;
        if (Persons.LivingBody(who.Person) is { } living && living != __0 && living != from)
        {
            if (erasing > 0)
            {
                Persons.StandIn(__0);
                return;
            }
            // The same mind in two living bodies: whoever woke last is a copy.
            who = Minds.Put(__instance, Minds.NewCopy(who, __instance));
        }
        Persons.Move(who.Person, from, __0, who.Text, __state.Name, __state.Ours && erasing == 0, toDie: erasing > 0);
        StackAnswerer.Stale();
        if (erasing > 0)
        {
            diesIn = __0;
            return;
        }
        bool held = Persons.Of(__0) == who.Person && !Persons.LeftBehind(__0);
        if (Seen.WantsResult("framework.mind-moved", held, __0)) Seen.Result("framework.mind-moved", held, __0, who.Text + " into " + __0.ThingID);
    }

    // ---- A cast ----

    static void CastChanges() => castChanging++;

    static void CastChanged()
    {
        if (castChanging > 0) castChanging--;
    }

    static void CastBegan(Hediff __instance)
    {
        StackAnswerer.SayCast(__instance.pawn, __instance);
        bool held = Persons.Of(__instance.pawn) != Persons.SettledOf(__instance.pawn);
        if (Seen.WantsResult("framework.mind-cast", held, __instance.pawn)) Seen.Result("framework.mind-cast", held, __instance.pawn, Persons.TextOf(__instance.pawn) + " awake in " + __instance.pawn.ThingID);
    }

    static void CastEnded(Hediff __instance)
    {
        Persons.GiveBack(__instance.pawn);
        bool held = Persons.Of(__instance.pawn) == Persons.SettledOf(__instance.pawn);
        if (Seen.WantsResult("framework.mind-back", held, __instance.pawn)) Seen.Result("framework.mind-back", held, __instance.pawn, __instance.pawn.ThingID + " is its own again");
    }

    // ---- Out of a body, or lost ----

    static void TakenOut(object? __result)
    {
        if (__result is Thing stack) Minds.Met(stack);
        StackAnswerer.Stale();
    }

    static void SleeveMade(Pawn __0) => Persons.Leave(__0);

    static void BodyDies(Pawn __instance)
    {
        if (__instance.Dead || __instance.RaceProps is not { Humanlike: true }) return;
        if (Theirs.StandIn(__instance)) Persons.StandIn(__instance);
        else if (NeuralStacks.In(__instance) != null)
        {
            Persons.Dying(__instance);
            StackAnswerer.Stale();
        }
    }

    static void StackGoes(Thing __instance)
    {
        if (__instance.MapHeld is { } map) wentFrom = (__instance, map, __instance.PositionHeld);
    }

    static void StackWent()
    {
        wentFrom = null;
        StackAnswerer.Stale();
    }

    static void Erases(Thing __instance)
    {
        erasing++;
        diesIn = null;
        if (wentFrom == null) StackGoes(__instance);
    }

    static void Erased(Thing __instance)
    {
        if (erasing > 0) erasing--;
        if (diesIn is { } body && wentFrom is { } place && place.Stack == __instance) Keepsakes.MindGone(body, place.Map, place.At);
        diesIn = null;
    }
}
