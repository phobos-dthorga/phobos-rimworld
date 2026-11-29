using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// "In touch with home": reads the net's cache, or since Radio 0.34.0 a cross-band vehicle's kept answer, or since Radio 0.44.0 a caravan's
/// kept reach home on the world map; never computes a link itself.
/// </summary>
public class ThoughtWorker_RadioInTouch : ThoughtWorker
{
    private const int StageInTouch = 0;
    private const int StageFaint = 1;

    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (!RadioMod.Settings.inTouchThought) return ThoughtState.Inactive;
        if (!p.Spawned)
        {
            // Radio 0.44.0 (the owner's card of 27 Nov 2026): in a caravan of the player's on the world map, its kept reach home.
            if (p.GetCaravan() is { } caravan) return caravan.Faction == Faction.OfPlayer ? StateFor(AwayReach.KeptCaravanOutcome(caravan)) : ThoughtState.Inactive;
            // Radio 0.95.0 (docs/development/radio-vehicle-hf.md): aboard an aircraft in flight whose HF set reaches home, its kept answer.
            return p.Faction == Faction.OfPlayer && AwayReach.KeptMarginDb(p) is { } aloft
                ? StateFor(RadioRulesDef.Current.MarginBands.Classify(aloft)) : ThoughtState.Inactive;
        }
        if (p.Map == null) return ThoughtState.Inactive;
        var net = RadioNet.For(p.Map);
        if (!net.TryGetBest(p, out var link) || link == null)
        {
            // Radio 0.34.0: no station of theirs serves them here (a camp, a site), but a vehicle's dual-band radio may: its kept answer.
            if (net.ServedBy(p) != null || AwayReach.KeptMarginDb(p) is not { } margin) return ThoughtState.Inactive;
            return StateFor(RadioRulesDef.Current.MarginBands.Classify(margin));
        }
        return link.Outcome switch
        {
            // In touch only on a channel (Radio 0.7.0): with every channel taken, the net is busy and there is no mood.
            LinkOutcome.Clean or LinkOutcome.Workable => net.ServedBy(p) != null ? ThoughtState.ActiveAtStage(StageInTouch) : ThoughtState.Inactive,
            LinkOutcome.Marginal => ThoughtState.ActiveAtStage(StageFaint),
            _ => ThoughtState.Inactive,
        };
    }

    static ThoughtState StateFor(LinkOutcome? outcome) => outcome switch
    {
        LinkOutcome.Clean or LinkOutcome.Workable => ThoughtState.ActiveAtStage(StageInTouch),
        LinkOutcome.Marginal => ThoughtState.ActiveAtStage(StageFaint),
        _ => ThoughtState.Inactive,
    };
}
