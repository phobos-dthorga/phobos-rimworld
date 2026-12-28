using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Mail;

/// <summary>
/// The stages of a tie between two places by their letters (Framework 0.507.0; docs/development/radio-mail-answers.md, MA14, MA15 and MA16): each stage's name, the points it begins
/// at and what it gives, in words. One Def holds them all, so another mod adds or changes a stage with a patch; the Framework reads <see cref="PhobosMailTieStagesDef.Only"/>.
/// </summary>
public class PhobosMailTieStagesDef : Def
{
    public List<MailTieStage> stages = new();
    /// <summary>Days of silence that take a stage away [A].</summary>
    public float daysToFade = MailTieRule.DaysToFade;
    /// <summary>Points for an exchange answered, and for a promise kept [A].</summary>
    public float exchangePoints = 1f, promisePoints = 2f;

    [Unsaved] List<float>? from;

    public static PhobosMailTieStagesDef Only => DefDatabase<PhobosMailTieStagesDef>.GetNamed("PhobosMail_TieStages");

    /// <summary>The points each stage begins at, in order.</summary>
    public IReadOnlyList<float> From => from ??= stages.ConvertAll(static stage => stage.points);

    /// <summary>A stage's name: "" for none yet.</summary>
    public string LabelOf(int stage) => stage <= 0 || stage > stages.Count ? "" : stages[stage - 1].label;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        for (int i = 1; i < stages.Count; i++)
            if (stages[i].points <= stages[i - 1].points) yield return "stages must begin at ever more points";
    }
}

/// <summary>One stage of a tie: its name, the points it begins at, and what it gives, in words.</summary>
public sealed class MailTieStage
{
    [MustTranslate] public string label = "";
    public float points;
    [MustTranslate] public string gives = "";
}

/// <summary>
/// How close two places are by their letters (Framework 0.507.0; MA14 and MA15): a town and the colony (the second place null), or two of the colony's homes, in either order. Saved
/// with the mail. Its points fade when read, never by a tick (<see cref="MailTieRule"/>).
/// </summary>
public sealed class MailTie : IExposable
{
    public WorldObject? a, b;
    public string aName = "?", bName = "";
    public float points;
    /// <summary>When something last passed between them, as a tick since the world began.</summary>
    public long lastAt;
    /// <summary>Whatever else whoever uses it keeps (<c>MailFactsRule</c>, in Signals and Society), such as when a town last wrote unasked.</summary>
    public string data = "";

    public void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving && a is { Destroyed: true }) a = null;
        if (Scribe.mode == LoadSaveMode.Saving && b is { Destroyed: true }) b = null;
        Scribe_References.Look(ref a, "PhobosA");
        Scribe_References.Look(ref b, "PhobosB");
        Scribe_Values.Look(ref aName, "PhobosAName", "?");
        Scribe_Values.Look(ref bName, "PhobosBName", "");
        Scribe_Values.Look(ref points, "PhobosPoints");
        Scribe_Values.Look(ref lastAt, "PhobosLastAt");
        Scribe_Values.Look(ref data, "PhobosData", "");
    }
}

/// <summary>
/// Ties between places by their letters (Framework 0.507.0; MA14 and MA15): read, added to and dropped here. When a tie reaches a new stage, the letter that did it shows so as a result,
/// and <see cref="StageChanged"/> tells whoever gives the stage its effects.
/// <para>Cost: a short list, searched when something passes between two places or a stage is asked for. Nothing per tick.</para>
/// </summary>
public static class MailTies
{
    static List<MailTie> ties = new();

    /// <summary>A tie moved to another stage: the tie, the stage before and the stage now.</summary>
    public static event Action<MailTie, int, int>? StageChanged;

    public static IReadOnlyList<MailTie> All => ties;

    static long Now => Find.TickManager.TicksAbs;

    internal static void Clear() => ties = new List<MailTie>();

    internal static void ExposeData()
    {
        Scribe_Collections.Look(ref ties, "PhobosMailTies", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        ties ??= new List<MailTie>();
        // A tie with a place the game let go of ends with it.
        ties.RemoveAll(static tie => tie == null || tie.a == null || tie.bName.Length > 0 && tie.b == null);
    }

    static bool Same(MailTie tie, WorldObject one, WorldObject? other) =>
        tie.a == one && tie.b == other || other != null && tie.a == other && tie.b == one;

    /// <summary>The tie between two places, or between a place and the colony when the second is null; null when nothing has passed between them.</summary>
    public static MailTie? Of(WorldObject one, WorldObject? other = null) => ties.Find(tie => Same(tie, one, other));

    /// <summary>A tie's points as they stand today, its silence counted.</summary>
    public static float Points(MailTie tie)
    {
        PhobosMailTieStagesDef stages = PhobosMailTieStagesDef.Only;
        return MailTieRule.Faded(tie.points, (Now - tie.lastAt) / (double)GenDate.TicksPerDay, stages.From, stages.daysToFade);
    }

    /// <summary>The stage two places stand at; nought for none.</summary>
    public static int Stage(WorldObject one, WorldObject? other = null) => Of(one, other) is { } tie ? Stage(tie) : 0;

    public static int Stage(MailTie tie) => MailTieRule.Stage(Points(tie), PhobosMailTieStagesDef.Only.From);

    /// <summary>The stage's name for two places, "" for none.</summary>
    public static string StageLabel(WorldObject one, WorldObject? other = null) => PhobosMailTieStagesDef.Only.LabelOf(Stage(one, other));

    /// <summary>Something passed between two places that brings them closer: an exchange answered, a promise kept. <paramref name="letter"/> shows it when the stage rises.</summary>
    public static void Closer(WorldObject one, WorldObject? other, float points, PhobosMessage? letter = null)
    {
        if (one.Destroyed || points <= 0f) return;
        MailTie tie = Of(one, other) ?? Begin(one, other);
        int before = Stage(tie);
        tie.points = Points(tie) + points;
        tie.lastAt = Now;
        Moved(tie, before, letter);
    }

    /// <summary>A stage's worth lost at once, as a broken promise costs.</summary>
    public static void Dropped(WorldObject one, WorldObject? other, PhobosMessage? letter = null)
    {
        if (Of(one, other) is not { } tie) return;
        int before = Stage(tie);
        tie.points = MailTieRule.Dropped(Points(tie), PhobosMailTieStagesDef.Only.From);
        tie.lastAt = Now;
        Moved(tie, before, letter);
    }

    static MailTie Begin(WorldObject one, WorldObject? other)
    {
        var tie = new MailTie { a = one, b = other, aName = one.LabelCap, bName = other?.LabelCap ?? "", lastAt = Now };
        ties.Add(tie);
        return tie;
    }

    static void Moved(MailTie tie, int before, PhobosMessage? letter)
    {
        int now = Stage(tie);
        if (now == before) return;
        string who = tie.bName.Length > 0 ? "PhobosMail_TieBetween".Translate(tie.aName.Named("ONE"), tie.bName.Named("OTHER")).Resolve()
            : "PhobosMail_TieWithYou".Translate(tie.aName.Named("TOWN")).Resolve();
        string stage = now > 0 ? PhobosMailTieStagesDef.Only.LabelOf(now) : "PhobosMail_TieNone".Translate().Resolve();
        if (letter != null) PhobosMail.AddResult(letter, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Trust, now - before, "PhobosMail_TieResult".Translate(who.Named("WHO"), stage.Named("STAGE")).Resolve().CapitalizeFirst(), tie.a));
        Messages.Message((now > before ? "PhobosMail_TieUp" : "PhobosMail_TieDown").Translate(who.Named("WHO"), stage.Named("STAGE")).Resolve().CapitalizeFirst(), tie.a is { Destroyed: false } place ? new GlobalTargetInfo(place) : GlobalTargetInfo.Invalid,
            now > before ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NegativeEvent, historical: false);
        StageChanged?.Invoke(tie, before, now);
        string variant = tie.bName.Length > 0 ? "homes" : "town";
        if (Seen.Wants("framework.mail-tie", null, variant)) Seen.Note("framework.mail-tie", null, who + ": " + before + " to " + now, variant, new[] { new KeyValuePair<string, double>("stage", now) });
    }
}
