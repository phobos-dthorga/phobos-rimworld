using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Launch;

/// <summary>
/// Two keys at the panel (Framework 0.753.0; docs/development/strategic-submarine-tubes.md, TB16; the owner's card tb-two-keys, 17 Dec 2026: "A
/// setting", for a land silo and the boat alike). With the setting on, a strike launch needs two of the colony's people at the panel, each able
/// and willing: awake and not downed, in no mental break, and not of a kind that refuses violence. On land the two nearest who can reach the
/// silo are called to it with an ordered job and each turns a key; the missile goes when the second key turns. Aboard a boat the crew is at the
/// panel already, so two able crew aboard suffice. A defence launch needs nobody: real batteries fire by themselves once released.
/// <para>Cost: nothing per tick. One look over the map's free colonists when the player orders a strike.</para>
/// </summary>
public static class TwoKeys
{
    /// <summary>How many must agree [authored, as real crews: two].</summary>
    public const int Needed = 2;

    /// <summary>How long turning a key takes, in ticks [authored: a few seconds of game time, for the two to check the order].</summary>
    public const int TurnTicks = 120;

    /// <summary>Whether a strike needs two keys now: the setting.</summary>
    public static bool On => FrameworkMod.Settings.missilesNeedTwoKeys;

    /// <summary>Whether this person may turn a key: one of the colony's, awake, not downed, in no mental break, and willing to do violence.</summary>
    public static bool Able(Pawn pawn) =>
        pawn.IsColonist && !pawn.Dead && !pawn.Downed && !pawn.InMentalState && pawn.Awake() && !pawn.WorkTagIsDisabled(WorkTags.Violent);

    /// <summary>The two nearest who can reach the panel and turn a key, or why there are not two.</summary>
    public static (List<Pawn> Two, string? Refused) Choose(Thing panel)
    {
        if (panel.Map is not { } map) return (new List<Pawn>(), "PhobosTwoKeys_Nobody".Translate().Resolve());
        List<Pawn> two = map.mapPawns.FreeColonistsSpawned
            .Where(pawn => Able(pawn) && pawn.CanReach(panel, PathEndMode.Touch, Danger.Some))
            .OrderBy(pawn => pawn.Position.DistanceToSquared(panel.Position))
            .Take(Needed).ToList();
        return two.Count < Needed ? (two, "PhobosTwoKeys_Nobody".Translate().Resolve()) : (two, null);
    }

    /// <summary>Whether this person may turn a key once woken: as <see cref="Able"/>, asleep or not (Framework 0.817.0; PE8 of
    /// docs/development/strategic-submarine-people.md: those on watch first, then those awake, then sleepers woken).</summary>
    public static bool AbleIfWoken(Pawn pawn) =>
        pawn.IsColonist && !pawn.Dead && !pawn.Downed && !pawn.InMentalState && !pawn.WorkTagIsDisabled(WorkTags.Violent);

    /// <summary>Why the people aboard cannot launch, or null: fewer than two able and willing, counting sleepers, who are woken for it.</summary>
    public static string? AboardRefusal(IEnumerable<Pawn> aboard) =>
        !On || aboard.Count(AbleIfWoken) >= Needed ? null : "PhobosTwoKeys_NotAboard".Translate().Resolve();

    /// <summary>Calls the two to the panel, each with an ordered job to turn a key. Messages who is going.</summary>
    public static void Call(Thing panel, List<Pawn> two)
    {
        foreach (Pawn pawn in two) pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(TwoKeysDefOf.PhobosFramework_TurnLaunchKey, panel), JobTag.Misc);
        Messages.Message("PhobosTwoKeys_Called".Translate(two[0].LabelShort.Named("FIRST"), two[1].LabelShort.Named("SECOND"), panel.LabelShort.Named("PANEL")),
            new LookTargets(two), MessageTypeDefOf.NeutralEvent, historical: false);
    }
}

/// <summary>A thing with a launch panel that two keys can be turned at (a silo's launch bay).</summary>
public interface ITwoKeyPanel
{
    /// <summary>Whether a launch waits for keys now.</summary>
    bool AwaitingKeys { get; }

    /// <summary>The pawn has turned a key; the panel launches when enough have.</summary>
    void TurnKey(Pawn pawn);
}

/// <summary>Walks to the panel and turns a launch key there (Framework 0.753.0, TB16).</summary>
public class JobDriver_PhobosTurnLaunchKey : JobDriver
{
    ITwoKeyPanel? Panel => (job.targetA.Thing as ThingWithComps)?.AllComps.OfType<ITwoKeyPanel>().FirstOrDefault();

    // Two people at one panel at once: the reservation is for no one, so both may stand there.
    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => Panel is not { AwaitingKeys: true } || !TwoKeys.Able(pawn));
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        yield return Toils_General.Wait(TwoKeys.TurnTicks).WithProgressBarToilDelay(TargetIndex.A).FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch);
        Toil turn = ToilMaker.MakeToil("PhobosTurnLaunchKey");
        turn.initAction = () => Panel?.TurnKey(pawn);
        turn.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return turn;
    }
}

[DefOf]
public static class TwoKeysDefOf
{
    public static JobDef PhobosFramework_TurnLaunchKey = null!;

    static TwoKeysDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(TwoKeysDefOf));
}
