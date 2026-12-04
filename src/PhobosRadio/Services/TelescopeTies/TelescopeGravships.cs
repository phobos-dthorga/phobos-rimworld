using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Services;

/// <summary>
/// Vanilla Gravship Expanded and the huge telescopes (Radio 0.195.0; docs/development/radio-huge-telescopes.md, "The ties"), all by name.
/// <para>Chapter 2: whoever hunts gravships finds a colony's ship sooner the more it is seen. A telescope's radar is seen a long way off; listening is not.</para>
/// <para>Chapter 1: with the pulsar clock kept, the pulsars' beats come a little early or late as gravity's own waves pass. A ship's black box keeps that as gravdata, its measure of gravity.
/// Whoever studies the stars at a telescope may do so at ours too (<see cref="Patch_VanillaGravshipExpanded_AnalyzeTheStars"/>).</para>
/// <para>Cost: once a game hour, two checks; with the black box, one look at a list of things of one kind on each map.</para>
/// </summary>
internal static class TelescopeGravships
{
    /// <summary>What is found by name, looked up only once its mod is known to be there.</summary>
    static class Hunters
    {
        public static readonly FieldInfo? Instance = AccessTools.Field(AccessTools.TypeByName("VanillaGravshipExpanded2.WorldComponent_GravshipCombat"), "Instance");
        public static readonly MethodInfo? AddVisibility =
            AccessTools.Method(AccessTools.TypeByName("VanillaGravshipExpanded2.WorldComponent_GravshipCombat"), "AddVisibility", new[] { typeof(float), typeof(bool), typeof(bool) });
    }

    static class BlackBox
    {
        public static readonly ThingDef? Def = OptionalMods.ThingDefNamed("VGE_GravshipBlackBox");
        public static readonly MethodInfo? AddGravdata = AccessTools.Method(AccessTools.TypeByName("VanillaGravshipExpanded.Building_GravshipBlackBox"), "AddGravdata", new[] { typeof(float) });
    }

    static readonly OptionalTie Seeing = new("vanillaexpanded.gravship2", "a telescope's radar makes a gravship easier to find", static () => new object?[] { Hunters.Instance, Hunters.AddVisibility });
    static readonly OptionalTie Waves = new("vanillaexpanded.gravship", "the pulsar clock gives gravdata", static () => new object?[] { BlackBox.Def, BlackBox.AddGravdata });

    /// <summary>Whether a telescope's radar could give a gravship away: then its setting is shown.</summary>
    public static bool RadarCouldBeSeen => Seeing.Works;
    /// <summary>Whether it does: then its button says so.</summary>
    public static bool RadarIsSeen => Seeing.Works && RadioMod.Settings.radarShowsGravship;

    public static void Hourly()
    {
        if (RadarIsSeen)
        {
            float seen = 0f;
            foreach (ITelescope telescope in Telescopes.All)
                if (telescope.State.radar && telescope.Stopped == null) seen += telescope.Figures.radarSeen;
            if (seen > 0f) Show(seen);
        }
        if (Waves.Works && TelescopeFinds.Share > 0f && TelescopeFinds.ClockRuns) Keep(TelescopeRulesDef.Current.gravdataPerDay / GenDate.HoursPerDay * TelescopeFinds.Share);
    }

    static void Show(float seen)
    {
        // Its own call does nothing for a colony with no gravship, and weighs it by the ship's own hiding.
        if (!Seeing.Try(() => { if (Hunters.Instance!.GetValue(null) is { } hunt) Hunters.AddVisibility!.Invoke(hunt, new object[] { seen, false, true }); })) return;
        if (Seen.Wants("radio.telescope-gravship", null, "radar")) Seen.Note("radio.telescope-gravship", null, "its radar was seen", "radar", new[] { new KeyValuePair<string, double>("seen", seen) });
    }

    /// <summary>A little gravdata for the first working black box of the colony's. The first time, a letter says why.</summary>
    static void Keep(float gravdata)
    {
        foreach (Map map in Find.Maps)
            foreach (Thing box in map.listerThings.ThingsOfDef(BlackBox.Def))
            {
                if (box.Faction is not { IsPlayer: true } || box.IsBrokenDown()) continue;
                if (!Waves.Try(() => BlackBox.AddGravdata!.Invoke(box, new object[] { gravdata }))) return;
                if (TelescopeFinds.Once("gravdata"))
                    Find.LetterStack.ReceiveLetter("PhobosRadioTelescope_GravdataLabel".Translate(), "PhobosRadioTelescope_Gravdata".Translate(box.LabelNoCount.Named("BOX"),
                        (TelescopeRulesDef.Current.gravdataPerDay * TelescopeFinds.Share).ToString("0.#").Named("AMOUNT")), LetterDefOf.PositiveEvent, box);
                if (Seen.Wants("radio.telescope-gravship", box, "gravdata"))
                    Seen.Note("radio.telescope-gravship", box, "in an hour", "gravdata", new[] { new KeyValuePair<string, double>("gravdata", gravdata) });
                return;
            }
    }
}

/// <summary>
/// Vanilla Gravship Expanded - Chapter 1: its ability to study the stars asks for the game's own telescope by its Def. A postfix on that one question: one of our huge telescopes that works will
/// do as well. Only with that mod.
/// </summary>
[HarmonyPatch]
internal static class Patch_VanillaGravshipExpanded_AnalyzeTheStars
{
    const string TypeName = "VanillaGravshipExpanded.CompAbilityAnalyzeTheStars";

    static bool Prepare() => OptionalMods.IsActive("vanillaexpanded.gravship") && TargetMethod() != null;

    static MethodBase? TargetMethod() => AccessTools.TypeByName(TypeName) is { } type ? AccessTools.Method(type, "Valid", new[] { typeof(LocalTargetInfo), typeof(bool) }) : null;

    static void Postfix(object __instance, LocalTargetInfo target, bool throwMessages, ref bool __result)
    {
        if (__result || target.Thing?.TryGetComp<CompTelescope>() is not { } telescope || (__instance as AbilityComp)?.parent?.pawn is not { } pawn) return;
        if (telescope.Stopped is { } stopped)
        {
            if (throwMessages) Messages.Message(stopped, target.Thing, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        __result = pawn.CanReserve(target.Thing);
        if (__result && Seen.Wants("radio.telescope-gravship", target.Thing, "navigator")) Seen.Note("radio.telescope-gravship", target.Thing, pawn.LabelShort, "navigator");
    }
}
