using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.Grammar;

namespace Phobos.Radio.Services;

/// <summary>
/// How word of a find gets round (Radio 0.195.0; docs/development/radio-huge-telescopes.md, "The ties"): among the colonists where a mod writes what they say, on the front page where a mod prints
/// newspapers, and on the achievements board where there is one.
/// <para>Cost: one look in a list of Defs for each find; the rest only when another mod asks.</para>
/// </summary>
internal static class TelescopeTales
{
    /// <summary>The newest great find of no more than so many days ago, or null.</summary>
    static TelescopeFind? Newest(float days)
    {
        if (Current.ProgramState != ProgramState.Playing) return null;
        for (int i = TelescopeFinds.Book.Count - 1; i >= 0 && Find.TickManager.TicksGame - TelescopeFinds.Book[i].tick <= days * GenDate.TicksPerDay; i--)
            if (TelescopeFinds.Book[i].great) return TelescopeFinds.Book[i];
        return null;
    }

    static string Ago(TelescopeFind find) => (Find.TickManager.TicksGame - find.tick).ToStringTicksToPeriodVague(vagueMax: false);

    // ---- Achievements ----

    /// <summary>
    /// Something worth an achievement happened. Vanilla Achievements Expanded watches incidents that fire, so each feat is an incident of its own that does nothing, in a folder loaded only with that
    /// mod; a record on every colonist would have moved the records of other mods in older saves, as the game saves them by their place in a list.
    /// </summary>
    /// <summary>Whether what was done before is on the board: that mod may have come after the finds, or a feat with no home to fire it at. A card already won takes no notice.</summary>
    static bool caughtUp;

    public static void Clear() => caughtUp = false;

    /// <summary>Each hour: nothing, but once after a load and after a feat that could not be told.</summary>
    public static void Hourly()
    {
        if (caughtUp || Find.AnyPlayerHomeMap == null) return;
        caughtUp = true;
        if (DefDatabase<IncidentDef>.GetNamedSilentFail("PhobosRadio_FeatPulsar") == null) return;
        var kinds = new HashSet<TelescopeFindKind>();
        foreach (TelescopeFind find in TelescopeFinds.Book)
            if (kinds.Add(find.kind)) Feat(find.kind.ToString());
        foreach (ITelescope telescope in Telescopes.All)
            if (telescope is Outpost_PhobosValley { Finished: true })
            {
                Feat("Valley");
                break;
            }
    }

    /// <summary>Those there are: kinds of find, and two more.</summary>
    internal static readonly string[] Feats = { "Pulsar", "Rock", "Molecule", "Oven", "Galaxy", "Valley", "Clock", "Odd" };

    public static void Feat(string what)
    {
        if (DefDatabase<IncidentDef>.GetNamedSilentFail("PhobosRadio_Feat" + what) is not { } feat) return;
        if (Find.AnyPlayerHomeMap is not { } home)
        {
            caughtUp = false;
            return;
        }
        feat.Worker.TryExecute(new IncidentParms { target = home, forced = true });
        if (Seen.Wants("radio.telescope-feat", null, what)) Seen.Note("radio.telescope-feat", null, what, what);
    }

    // ---- Talk ----

    /// <summary>RimTalk asks, for each conversation, what there is to know about a map: the colony's newest find, for some days. By name, once, when the game has started up.</summary>
    static class Talk
    {
        static readonly Type? Api = AccessTools.TypeByName("RimTalk.API.RimTalkPromptAPI"), Position = AccessTools.TypeByName("RimTalk.API.ContextHookRegistry+InjectPosition");
        static readonly FieldInfo? Events = AccessTools.Field(AccessTools.TypeByName("RimTalk.API.ContextCategories+Environment"), "Events");
        static readonly MethodInfo? Inject = AccessTools.Method(Api, "InjectEnvironmentSection");

        static readonly OptionalTie Tie = new("cj.rimtalk", "colonists talk about what the telescope found", static () => new object?[] { Api, Position, Events, Inject });

        public static void Join() => Tie.Try(() =>
            Inject!.Invoke(null, new[] { "PhobosDthorga.RadioFramework", "telescope", Events!.GetValue(null), Enum.Parse(Position!, "After"), (Func<Map, string>)Say, 100 }));

        static string Say(Map map)
        {
            if (map is not { IsPlayerHome: true } || Newest(TelescopeRulesDef.Current.talkDays) is not { } find) return "";
            if (Seen.Wants("radio.telescope-talk")) Seen.Note("radio.telescope-talk", null, find.Label);
            return "PhobosRadioTelescope_Talk".Translate(find.finder.Named("PAWN"), find.telescope.Named("TELESCOPE"), find.Label.Named("FIND"), Ago(find).Named("TIME")).Resolve();
        }
    }

    internal static void Join()
    {
        if (Phobos.Framework.OptionalMods.IsActive("cj.rimtalk")) Talk.Join();
    }

    // ---- Newspapers ----

    /// <summary>What the front page says of the newest find, or null.</summary>
    internal static string? FrontPage() => Newest(TelescopeRulesDef.Current.newsDays) is { } find
        ? "PhobosRadioTelescope_FrontPage".Translate(find.finder.Named("PAWN"), find.telescope.Named("TELESCOPE"), find.Label.Named("FIND")).Resolve().StripTags()
            // What a player named may hold brackets, and those are the grammar's own.
            .Replace('[', '(').Replace(']', ')') : null;
}

/// <summary>Joins what asks for word of finds, once the game has started up.</summary>
[StaticConstructorOnStartup]
internal static class TelescopeTalesStartup
{
    static TelescopeTalesStartup() => TelescopeTales.Join();
}

/// <summary>An incident that only says that something has happened (<see cref="TelescopeTales.Feat"/>). The storyteller never picks it.</summary>
public class IncidentWorker_PhobosFeat : IncidentWorker
{
    protected override bool CanFireNowSub(IncidentParms parms) => false;
    protected override bool TryExecuteWorker(IncidentParms parms) => true;
}

/// <summary>Puts the colony's newest telescope find on the front page of what is printed. For the doers of a book's comp; its text asks for [phobosfrontpage] (Radio 0.195.0).</summary>
public class BookOutcomeProperties_PhobosFrontPage : BookOutcomeProperties
{
    public override Type DoerClass => typeof(BookOutcomeDoer_PhobosFrontPage);
}

/// <summary>Reading it gives nothing: it only adds a line to the text when the paper is printed, while there is a find to tell of.</summary>
public class BookOutcomeDoer_PhobosFrontPage : BookOutcomeDoer
{
    public override bool DoesProvidesOutcome(Pawn reader) => false;

    public override IEnumerable<Rule_String> GetTopicRuleStrings()
    {
        if (TelescopeTales.FrontPage() is not { } page) yield break;
        yield return new Rule_String("phobosfrontpage", page);
        if (Seen.Wants("radio.telescope-newspaper", Book)) Seen.Note("radio.telescope-newspaper", Book, page);
    }
}
