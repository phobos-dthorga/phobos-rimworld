using System.Linq;
using Phobos.Radio.Services;
using Phobos.Radio.Work;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// A convoy with nobody aboard that the player ordered somewhere on the world map, waiting to hear it (Radio 0.146.0, D'thorga Framework 0.407.0;
/// docs/development/autonomous-vehicles.md, step 12; the owner's word of 3 Dec 2026): any free colonist who can reach it sends it on its way, the
/// one with the least trouble first, and is free again at once. Someone already on the line, for a town it stands at or another convoy, gives its
/// order too. One with no working route kit needs an operator until it arrives (the owner's answer of the same day): somebody who does Remote
/// operation work, at a station, up to the rules' vehicles each, as on a map, or (Radio 0.149.0) a passenger in a convoy beside a slow-scan console, on a signal clean
/// enough for its pictures.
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

    bool Drives => order.NeedsOperator;

    /// <summary>An order is heard whole or not at all: it wants a workable line.</summary>
    protected override bool ByFaint => false;

    protected override bool HoldsLine => Drives;

    protected override bool Moves => Drives;

    /// <summary>A vehicle is driven from a console, not a hand-held (the owner's answer of 3 Dec 2026: "only at a station or in a caravan").</summary>
    protected override bool MayUse(DutyWay way) => !Drives || way != DutyWay.Handheld;

    public override JobDef Job => Drives ? TradeByRadioDefOf.PhobosRadio_DriveByRadio : TradeByRadioDefOf.PhobosRadio_SendByRadio;
    public override string WhyNoReach => (Drives ? "PhobosRadioOrder_WhyNoReachDrive" : "PhobosRadioOrder_WhyNoReach").Translate().Resolve();
    public override string WhyNobodyFree => (Drives ? "PhobosRadioOrder_WhyNoOperator" : "PhobosRadioOrder_WhyNobodyFree").Translate().Resolve();

    /// <summary>Only a walk to a station is told of: anyone else gives the order at once, and that says it.</summary>
    protected override string? CalledText(Pawn pawn) => Way == DutyWay.Desk
        ? (Drives ? "PhobosRadioOrder_CalledToDrive" : "PhobosRadioOrder_Called").Translate(pawn.LabelShort.Named("PAWN"), From.Named("STATION"), Vehicle.LabelShort.Named("VEHICLE")).Resolve() : null;

    protected override string JoinedText(Pawn pawn) =>
        (Drives ? "PhobosRadioOrder_JoinedDrive" : "PhobosRadioOrder_Joined").Translate(pawn.LabelShort.Named("PAWN"), Vehicle.LabelShort.Named("VEHICLE")).Resolve();

    protected override bool Suits(Pawn pawn) => pawn.Faction == Faction.OfPlayer && !pawn.IsSlave && !pawn.IsQuestLodger()
        && (!Drives || pawn.workSettings is { EverWork: true } work && work.WorkIsActive(TradeByRadioDefOf.PhobosRadio_RemoteOperation));

    protected override float Score(Pawn pawn, DutyWay way, Thing? station) => way switch
    {
        DutyWay.Handheld => OnHandheld,
        DutyWay.Caravan => FromACaravan,
        _ => 1f / (1f + (station == null ? 0f : pawn.Position.DistanceTo(station.Position))),
    };

    protected override Pawn? BestIn(Caravan caravan) =>
        caravan == order.Convoy ? null : Drives ? OperatorIn(caravan)
            : caravan.PawnsListForReading.FirstOrDefault(p => p.IsColonist && Suits(p) && RadioUsers.Able(p));

    /// <summary>A passenger who can drive it, the most rested first, in a vehicle whose console nobody works yet.</summary>
    Pawn? OperatorIn(Caravan caravan)
    {
        if (caravan is not VehicleCaravan convoy) return null;
        foreach (VehiclePawn vehicle in convoy.VehiclesListForReading)
        {
            if (!SlowScan.Works(vehicle) || SlowScan.Passengers(vehicle).Any(p => RadioDuties.CalledTo(p) is OrderDuty { Drives: true })) continue;
            if (SlowScan.Passengers(vehicle).Where(p => p.IsColonist && RadioDuties.CalledTo(p) == null && Suits(p) && Able(p) && !RadioDuties.Spent(p))
                    .OrderByDescending(p => p.needs?.rest?.CurLevel ?? 1f).FirstOrDefault() is { } rider) return rider;
        }
        return null;
    }

    /// <summary>Still beside a working console, and fit to go on: never one who has taken the wheel.</summary>
    protected override bool StillIn(Caravan caravan, Pawn pawn) => !Drives || !RadioDuties.Spent(pawn) && SlowScan.ConsoleOf(caravan, pawn) != null;

    /// <summary>Slow-scan pictures need a clean signal, as the camera kit's do for advice; they take one voice channel at each relay, as speech does.</summary>
    protected override double CaravanMarginDb => Drives ? RadioRulesDef.Current.cleanDb : double.NegativeInfinity;

    /// <summary>Driving needs neither speech nor hearing: they watch and steer.</summary>
    protected override bool Able(Pawn pawn) => RadioUsers.Able(pawn, talk: !Drives, hear: !Drives);

    /// <summary>A word can be given by anyone called already; driving only by another operator with a hand free.</summary>
    protected override bool MayJoin(RadioDuty lead) =>
        (!Drives || lead is OrderDuty { Drives: true } && RadioDuties.SharedBy(lead) < RadioRulesDef.Current.vehiclesPerOperator)
        && RadioDuties.ReachesFromPlaceOf(lead, this);

    /// <summary>The home station's kept reach to it counts too, however it is made: its HF set, and for a word from the desk by Morse or weak-signal digital.</summary>
    protected override bool AlsoReaches(Thing station, DutyWay way) =>
        ConvoyRadio.Of(order.Convoy) is { CarriesOrders: true } reach && station.Map is { } map && (int)map.Tile == reach.HomeTile
        && (way == DutyWay.Desk && !Drives || !reach.Morse && !reach.Digital);

    protected override void Speak(Pawn pawn) => order.Give(pawn, From, WayKind);

    protected override void Quiet()
    {
        order.Called = null;
        order.Leave();
    }

    protected override void SwitchedOff() => order.Withdrawn = true;
}
