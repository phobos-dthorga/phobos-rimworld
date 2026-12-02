using System.Linq;
using Phobos.Radio.Services;
using Phobos.Radio.Work;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// A convoy with nobody aboard that the player ordered somewhere on the world map, waiting to hear it (Radio 0.146.0, D'thorga Framework 0.407.0;
/// docs/development/autonomous-vehicles.md, step 12; the owner's word of 3 Dec 2026): any free colonist who can reach it sends it on its way, the
/// one with the least trouble first, and is free again at once. Someone already on the line, for a town it stands at or another convoy, gives its
/// order too.
/// </summary>
public sealed class OrderDuty : RadioDuty
{
    // Who has the least trouble: at once on a hand-held, then at once from a caravan's radio, then the nearest to a desk (below 1).
    const float OnHandheld = 3f;
    const float FromACaravan = 2f;

    readonly RoadOrder order;

    public OrderDuty(RoadOrder order) : base(() => ConvoyReachSource.ConvoyEnds(order.Convoy)) => this.order = order;

    public override Thing Vehicle => order.Shown;
    public override bool Open => order.Open;

    protected override string? Why
    {
        set
        {
            order.Why = value;
            order.Called = value == null ? Called : null;
        }
    }

    public override JobDef Job => TradeByRadioDefOf.PhobosRadio_SendByRadio;
    public override string WhyNoReach => "PhobosRadioOrder_WhyNoReach".Translate().Resolve();
    public override string WhyNobodyFree => "PhobosRadioOrder_WhyNobodyFree".Translate().Resolve();

    /// <summary>Only a walk to a station is told of: anyone else gives the order at once, and that says it.</summary>
    protected override string? CalledText(Pawn pawn) => Way == DutyWay.Desk
        ? "PhobosRadioOrder_Called".Translate(pawn.LabelShort.Named("PAWN"), From.Named("STATION"), Vehicle.LabelShort.Named("VEHICLE")).Resolve() : null;

    protected override string JoinedText(Pawn pawn) =>
        "PhobosRadioOrder_Joined".Translate(pawn.LabelShort.Named("PAWN"), Vehicle.LabelShort.Named("VEHICLE")).Resolve();

    protected override bool Suits(Pawn pawn) => pawn.Faction == Faction.OfPlayer && !pawn.IsSlave && !pawn.IsQuestLodger();

    protected override float Score(Pawn pawn, DutyWay way, Thing? station) => way switch
    {
        DutyWay.Handheld => OnHandheld,
        DutyWay.Caravan => FromACaravan,
        _ => 1f / (1f + (station == null ? 0f : pawn.Position.DistanceTo(station.Position))),
    };

    protected override Pawn? BestIn(Caravan caravan) =>
        caravan == order.Convoy ? null : caravan.PawnsListForReading.FirstOrDefault(p => p.IsColonist && Suits(p) && RadioUsers.Able(p));

    protected override bool MayJoin(RadioDuty lead) => RadioDuties.ReachesFromPlaceOf(lead, this);

    /// <summary>The home station's kept reach to it counts too, however it is made: its HF set, and from the desk by Morse or weak-signal digital.</summary>
    protected override bool AlsoReaches(Thing station, DutyWay way) =>
        ConvoyRadio.Of(order.Convoy) is { InTouch: true } reach && station.Map is { } map && (int)map.Tile == reach.HomeTile
        && (way == DutyWay.Desk || !reach.Morse && !reach.Digital);

    protected override void Speak(Pawn pawn) => order.Give(pawn, From, WayKind);

    protected override void Quiet() => order.Called = null;

    protected override void SwitchedOff() => order.Withdrawn = true;
}
