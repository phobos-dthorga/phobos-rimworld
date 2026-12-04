using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Real Ruins and the huge telescopes (Radio 0.195.0; docs/development/radio-huge-telescopes.md, "The ties"): now and then a faint signal on a tape of the sky came in from the side, from an old
/// beacon here on the ground, and leads to one of that mod's ruins. Its own search finds the place and makes its own quest. By name.
/// <para>Cost: one random number for each tape of the sky that is worked out.</para>
/// </summary>
internal static class TelescopeRuins
{
    /// <summary>What is found by name, looked up only once its mod is known to be there.</summary>
    static class Its
    {
        public static readonly PropertyInfo? Tracker = AccessTools.Property(AccessTools.TypeByName("RealRuins.RuinsScanTracker"), "Instance");
        public static readonly FieldInfo? Pending = AccessTools.Field(AccessTools.TypeByName("RealRuins.RuinsScanTracker"), "signalPending");
        public static readonly FieldInfo? Finder = AccessTools.Field(AccessTools.TypeByName("RealRuins.RuinsScanTracker"), "scannerName");
        public static readonly FieldInfo? Scanner = AccessTools.Field(AccessTools.TypeByName("RealRuins.RuinsScanTracker"), "scanBuildingLabel");
        public static readonly FieldInfo? MapId = AccessTools.Field(AccessTools.TypeByName("RealRuins.RuinsScanTracker"), "mapId");
        public static readonly FieldInfo? Scan = AccessTools.Field(AccessTools.TypeByName("RealRuins.RuinsScanTracker"), "scanDef");
        public static readonly MethodInfo? Search = AccessTools.Method(AccessTools.TypeByName("RealRuins.RuinsScanTracker"), "StartSearch");
        public static readonly PropertyInfo? Store = AccessTools.Property(AccessTools.TypeByName("RealRuins.SnapshotStoreManager"), "Instance");
        public static readonly MethodInfo? Enough = AccessTools.Method(AccessTools.TypeByName("RealRuins.SnapshotStoreManager"), "CanFireLargeEvent");
        /// <summary>Its scan by radio: how big a ruin is looked for, and its quest.</summary>
        public static readonly Def? Radio = AccessTools.TypeByName("RealRuins.RuinsScanDef") is { } kind ? GenDefDatabase.GetDefSilentFail(kind, "RealRuins_RuinsScan_Radio") : null;
    }

    static readonly OptionalTie Tie = new("woolstrand.realruins", "a telescope's tape leads to ruins",
        static () => new object?[] { Its.Tracker, Its.Pending, Its.Finder, Its.Scanner, Its.MapId, Its.Scan, Its.Search, Its.Store, Its.Enough, Its.Radio });

    /// <summary>A tape of the sky worked out: perhaps there is something on it that is not of the sky.</summary>
    public static void MayHear(SkyTape tape, Pawn reader)
    {
        if (Tie.Works && Rand.Chance(TelescopeRulesDef.Current.ruinsChance)) Hear(tape.from, reader);
    }

    /// <summary>It is. False when the other mod is busy with one, knows of too few ruins, or is not there.</summary>
    internal static bool Hear(string telescope, Pawn reader)
    {
        if ((reader.MapHeld ?? Find.AnyPlayerHomeMap) is not { } home) return false;
        bool began = false;
        Tie.Try(() =>
        {
            if (Its.Tracker!.GetValue(null) is not { } tracker || Its.Pending!.GetValue(tracker) is true || Its.Store!.GetValue(null) is not { } store || Its.Enough!.Invoke(store, null) is not true) return;
            // As its own "SignalFound" does for a scanner of its own, with the telescope's name in place of a building's.
            Its.Pending.SetValue(tracker, true);
            Its.Finder!.SetValue(tracker, reader.LabelShortCap);
            Its.Scanner!.SetValue(tracker, telescope);
            Its.MapId!.SetValue(tracker, home.uniqueID);
            Its.Scan!.SetValue(tracker, Its.Radio);
            try
            {
                Its.Search!.Invoke(tracker, null);
            }
            catch
            {
                // Left set, it would refuse its own scanners too.
                Its.Pending.SetValue(tracker, false);
                throw;
            }
            began = true;
        });
        if (!began) return false;
        Messages.Message("PhobosRadioTelescope_Ruins".Translate(reader.LabelShort.Named("PAWN"), telescope.Named("TELESCOPE")).Resolve(), reader, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.telescope-ruins", reader)) Seen.Note("radio.telescope-ruins", reader, telescope);
        return true;
    }
}
