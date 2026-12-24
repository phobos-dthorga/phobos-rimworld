using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Phobos.Radio.Physics;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The tie with Silence the Witnesses (Metinuas; Radio 0.554.0; docs/development/client-states-wars-diplomacy.md, CS15), which makes a faction's anger wait
/// for a witness who gets home. It knows nothing of client states, so a client's visitor who saw a skull told on the colony that protects them. Now a
/// client that still does as asked (<see cref="ClientWitnessRule"/>) is no witness to what was done to others, and holds less against the colony for what
/// was done to its own. Every other faction's people are left to that mod. Found by name, from the source it ships (4.5.0); nothing of ours references
/// its assembly, and nothing is saved.
/// </summary>
internal static class ClientWitnesses
{
    const string PackageId = "metinuas.silencethewitnesses";
    /// <summary>The reason it gives for skulls, spikes and cages: seen by a visitor and held against the colony by the visitor's own faction.</summary>
    const string GruesomeReason = "STW_EvidenceReason";
    const string GibbetCage = "GibbetCage";

    // In a class of their own, so none is looked for without the mod; written out in full, so scripts/check-targets.py checks each after an update.
    static class Theirs
    {
        public static readonly MethodInfo? Cares = AccessTools.Method(AccessTools.TypeByName("SilenceTheWitnesses.EvidenceUtility"), "DoesObserverCareAboutVictimFaction");
        public static readonly MethodInfo? Relevant = AccessTools.Method(AccessTools.TypeByName("SilenceTheWitnesses.EvidenceUtility"), "IsEvidenceRelevantToObserver");
        public static readonly MethodInfo? Witnesses = AccessTools.Method(AccessTools.TypeByName("SilenceTheWitnesses.WitnessUtility"), "CanWitnessCrimeAgainstFaction");
        public static readonly MethodInfo? Record = AccessTools.Method(AccessTools.TypeByName("SilenceTheWitnesses.MapComponent_WitnessTracker"), "RecordHiddenCrime");
        public static readonly MethodInfo? Told = AccessTools.Method(AccessTools.TypeByName("SilenceTheWitnesses.MapComponent_WitnessTracker"), "ApplyLeakedRumor");
        public static readonly MethodInfo? Missing = AccessTools.Method(AccessTools.TypeByName("SilenceTheWitnesses.WorldComponent_FactionSuspicion"), "RegisterMissingMembers");
        public static readonly MethodInfo? MissingPreview = AccessTools.Method(AccessTools.TypeByName("SilenceTheWitnesses.WorldComponent_FactionSuspicion"), "PreviewMissingMembersPenalty");
        public static readonly FieldInfo? Crimes = AccessTools.Field(AccessTools.TypeByName("SilenceTheWitnesses.LeakedRumor"), "crimes");
        public static readonly FieldInfo? Target = AccessTools.Field(AccessTools.TypeByName("SilenceTheWitnesses.CrimeRecord"), "targetFaction");
        public static readonly FieldInfo? Reason = AccessTools.Field(AccessTools.TypeByName("SilenceTheWitnesses.CrimeRecord"), "customReasonKey");
        public static readonly FieldInfo? Victim = AccessTools.Field(AccessTools.TypeByName("SilenceTheWitnesses.CrimeRecord"), "victimPawnId");
    }

    static readonly OptionalTie Tie = new(PackageId, "client states keeping quiet about what they see at the colony", static () => new object?[]
    {
        Theirs.Cares, Theirs.Relevant, Theirs.Witnesses, Theirs.Record, Theirs.Told, Theirs.Missing, Theirs.MissingPreview,
        Theirs.Crimes, Theirs.Target, Theirs.Reason, Theirs.Victim,
    });

    /// <summary>Whether that mod is here and is as this tie knows it.</summary>
    public static bool Works => Tie.Works;

    public static bool KeepsQuiet(ClientState client) => ClientWitnessRule.KeepsQuiet(client.loyalty, ClientStates.F.asksLoyaltyLeast);

    static bool KeepsQuiet(Faction? faction) => ClientStates.Of(faction) is { } client && KeepsQuiet(client);

    static int OwnLoss(Faction? faction, int loss)
    {
        if (loss >= 0 || ClientStates.Of(faction) is not { } client) return loss;
        int left = ClientWitnessRule.OwnLoss(loss, client.loyalty, ClientStates.F.asksLoyaltyLeast);
        if (left != loss && Seen.Wants("radio.client-forgave"))
            Seen.Note("radio.client-forgave", null, client.Name, values: new[]
            {
                new KeyValuePair<string, double>("asked", -loss), new KeyValuePair<string, double>("held", -left), new KeyValuePair<string, double>("loyalty", client.loyalty),
            });
        return left;
    }

    static void NoteQuiet(Pawn observer, string about)
    {
        if (Seen.Wants("radio.client-kept-quiet", observer)) Seen.Note("radio.client-kept-quiet", observer, observer.Faction.Name + ": " + about);
    }

    /// <summary>A body, blood, gear or a captive of another faction's: no business of a quiet client's visitor.</summary>
    [HarmonyPatch]
    static class CaresPatch
    {
        static bool Prepare() => Works;
        static MethodBase TargetMethod() => Theirs.Cares!;

        static void Postfix(Pawn observer, Faction victimFaction, ref bool __result)
        {
            if (!__result || observer.Faction == victimFaction || !KeepsQuiet(observer.Faction)) return;
            __result = false;
            NoteQuiet(observer, "another faction's");
        }
    }

    /// <summary>Skulls and spikes name no victim, so they shock every visitor there; not a quiet client's. Bodies and cages were judged above.</summary>
    [HarmonyPatch]
    static class RelevantPatch
    {
        static bool Prepare() => Works;
        static MethodBase TargetMethod() => Theirs.Relevant!;

        static void Postfix(Pawn observer, Thing evidence, ref bool __result)
        {
            if (!__result || evidence is Corpse || evidence.def.defName == GibbetCage || !KeepsQuiet(observer.Faction)) return;
            __result = false;
            NoteQuiet(observer, evidence.def.defName);
        }
    }

    /// <summary>A crime against another faction, seen or heard as it happens.</summary>
    [HarmonyPatch]
    static class WitnessesPatch
    {
        static bool Prepare() => Works;
        static MethodBase TargetMethod() => Theirs.Witnesses!;

        static void Postfix(Pawn observer, Faction targetFaction, ref bool __result)
        {
            if (!__result || observer.Faction == targetFaction || !KeepsQuiet(observer.Faction)) return;
            __result = false;
            NoteQuiet(observer, "a crime");
        }
    }

    /// <summary>A wrong to a client's own people, as it is written down, so the marker, the alert, the price of silence and the letter all give one figure.</summary>
    [HarmonyPatch]
    static class RecordPatch
    {
        static bool Prepare() => Works;
        static MethodBase TargetMethod() => Theirs.Record!;

        static void Prefix(Faction targetFaction, ref int goodwillPenalty) => goodwillPenalty = OwnLoss(targetFaction, goodwillPenalty);
    }

    /// <summary>Word already on its way when this came, or when the client's loyalty rose: what a quiet client saw of others is dropped as it arrives.
    /// With nothing left in it, that mod sends no letter.</summary>
    [HarmonyPatch]
    static class ToldPatch
    {
        static bool Prepare() => Works;
        static MethodBase TargetMethod() => Theirs.Told!;

        static void Prefix(object[] __args)
        {
            if (__args.Length == 0 || __args[0] is not { } rumour || Theirs.Crimes!.GetValue(rumour) is not IList crimes) return;
            for (int i = crimes.Count - 1; i >= 0; i--)
                if (crimes[i] is { } crime && (string?)Theirs.Reason!.GetValue(crime) == GruesomeReason && (int)Theirs.Victim!.GetValue(crime)! < 0
                    && KeepsQuiet((Faction?)Theirs.Target!.GetValue(crime)))
                    crimes.RemoveAt(i);
        }
    }

    /// <summary>A client's own people who never came home: what it suspects weighs as a wrong to its own does, and so does the price quoted beforehand.</summary>
    [HarmonyPatch]
    static class MissingPatch
    {
        static bool Prepare() => Works;

        static IEnumerable<MethodBase> TargetMethods()
        {
            yield return Theirs.Missing!;
            yield return Theirs.MissingPreview!;
        }

        static void Postfix(Faction faction, ref int __result) => __result = OwnLoss(faction, __result);
    }
}
