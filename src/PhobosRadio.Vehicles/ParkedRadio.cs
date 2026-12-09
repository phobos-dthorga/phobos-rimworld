using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using Phobos.Radio.Work;
using Phobos.VehicleSystems;
using RimWorld;
using Vehicles;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// A vehicle standing on a map as a small radio station (Radio 0.139.0; docs/development/radio-everywhere.md, RV6; the owner's card of 2 Dec 2026,
/// "Aboard and beside it"): whoever is aboard, or a colonist who walks up to it, calls other factions through its HF set or any of its voice radios, at
/// home as anywhere. Since Radio 0.196.1 those are every voice radio, an aircraft's aviation and a boat's marine radio among them, as on the road and in
/// flight (the owner's report of 4 Dec 2026: a Mongoose over a map had no radio button; agent choice, where the card had named the two). The vehicle's own battery powers it, so it works in a power cut. It is no station: nobody listens to it, it carries no
/// hand-held's call for this, and no regular call is agreed over it.
/// <para>Cost: the button, a look at two fittings and the people aboard while the vehicle is selected; the search, only once a menu is opened, kept
/// as a convoy's is.</para>
/// </summary>
public static class ParkedRadio
{
    /// <summary>What a vehicle's searches keep their answers under: another map, set, antenna or a vehicle that has stopped is asked afresh.</summary>
    sealed record Origin(VehiclePawn Vehicle, Map Map, VehicleHfSetDef? Set, VehicleHfAntennaDef? Antenna, int Voices, SkyGear? Dome, bool Moving);

    /// <summary>Whether this vehicle carries a radio that calls factions from where it stands, working or not.</summary>
    public static bool Offered(VehiclePawn vehicle) =>
        vehicle is { Spawned: true } && vehicle.Faction == Faction.OfPlayer
        && (VehicleHf.Carries(vehicle) || VehicleRadios.CarriesAny(vehicle));

    /// <summary>Its voice radios and its HF set as ends, each that works now, the HF set with nobody aboard too: whoever calls is at its key.</summary>
    public static List<RelayNode> Ends(VehiclePawn vehicle)
    {
        var ends = new List<RelayNode>();
        if (!vehicle.Spawned) return ends;
        foreach (CompRadio voice in VehicleVoice.Of(vehicle))
            ends.Add(new RelayNode(VehicleVoice.EndOf(vehicle, voice), vehicle.Map.Tile, vehicle.LabelShort, vehicle, SiteMetres: RelayNode.SiteOf(vehicle.Map.Tile)));
        if (VehicleHf.StandingNode(vehicle) is { } hf) ends.Add(hf);
        return ends;
    }

    /// <summary>The vehicle as a place to call from, for whoever is aboard.</summary>
    public static CallSite Aboard(VehiclePawn vehicle) => Site(CallFrom.Aboard, vehicle, vehicle.AllPawnsAboard);

    /// <summary>The vehicle as a place to call from, for one colonist standing at it.</summary>
    public static CallSite Beside(VehiclePawn vehicle, Pawn caller) => Site(CallFrom.Beside, vehicle, new[] { caller });

    static CallSite Site(CallFrom from, VehiclePawn vehicle, IEnumerable<Pawn> people)
    {
        VehicleHfSetDef? set = VehicleHf.SetOf(vehicle);
        var origin = new Origin(vehicle, vehicle.Map, set, set == null ? null : VehicleHf.AntennaOf(vehicle), Voices(vehicle), SatelliteDome.On(vehicle),
            VehicleHf.Moving(vehicle));
        return new CallSite(from, origin, vehicle.Map.Tile, vehicle, () => Ends(vehicle), people) { Home = WorldPlaces.PlayersPlace(vehicle.Map) ? vehicle.Map : null };
    }

    /// <summary>Which voice radios work now, as bits: the kit's, the dual-band, the aviation and the marine.</summary>
    static int Voices(VehiclePawn vehicle) => (VehicleRadios.Fitted(vehicle) ? 1 : 0) | (CrossBand.Fitted(vehicle) ? 2 : 0)
        | (VehicleRadios.AviationFitted(vehicle) ? 4 : 0) | (VehicleRadios.MarineFitted(vehicle) ? 8 : 0);

    /// <summary>The vehicle's button: the same as a convoy's, greyed out with nobody aboard able to call. Null with no radio; a vehicle that
    /// left the factory with a radio and has none now shows it greyed out, saying so (Radio 0.196.1).</summary>
    public static Gizmo? Button(VehiclePawn vehicle)
    {
        bool missing = vehicle is { Spawned: true } && vehicle.Faction == Faction.OfPlayer && VehicleRadios.Missing(vehicle);
        // Radio 0.248.1: with nobody aboard able to call it stays, greyed out by its own refusal (phobos-modkit rules/designs.md, "What is possible stays in view").
        if (!missing && !Offered(vehicle)) return null;
        Gizmo button = AwayCalls.Button(Aboard(vehicle));
        if (missing && button is Command gone) gone.Disable("PhobosRadioParked_Missing".Translate().Resolve());
        // Several vehicles selected: each has its own list, so the buttons are not made one.
        if (button is Command command) command.groupable = false;
        return button;
    }
}

[DefOf]
public static class ParkedRadioDefOf
{
    public static JobDef PhobosRadio_CallFactionAtVehicle = null!;

    static ParkedRadioDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ParkedRadioDefOf));
}

/// <summary>
/// The right-click order on a vehicle with a radio (Radio 0.139.0, RV6): the factions it reaches, each a job for the selected
/// colonist. Nothing is searched until the order is clicked. Presentation only.
/// </summary>
public class FloatMenuOptionProvider_PhobosCallAtVehicle : FloatMenuOptionProvider
{
    protected override bool Drafted => true;
    protected override bool Undrafted => true;
    protected override bool Multiselect => false;

    public override bool SelectedPawnValid(Pawn pawn, FloatMenuContext context) =>
        pawn is not VehiclePawn && pawn.IsColonistPlayerControlled && base.SelectedPawnValid(pawn, context);

    protected override FloatMenuOption GetSingleOptionFor(Pawn clickedPawn, FloatMenuContext context)
    {
        if (clickedPawn is not VehiclePawn vehicle || !ParkedRadio.Offered(vehicle)) return null!;
        Pawn caller = context.FirstSelectedPawn;
        string label = "PhobosRadioParked_Order".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve();
        string? refused = VehicleHf.Moving(vehicle) ? "PhobosRadioParked_Moving".Translate().Resolve()
            : AwayCalls.Refusal(ParkedRadio.Beside(vehicle, caller))
            ?? (caller.CanReach(vehicle, PathEndMode.Touch, Danger.Deadly) ? null : "NoPath".Translate().Resolve());
        return refused != null ? new FloatMenuOption(label + ": " + refused, null)
            : new FloatMenuOption(label, () => Find.WindowStack.Add(new FloatMenu(AwayCalls.Menu(ParkedRadio.Beside(vehicle, caller), link => Order(caller, vehicle, link.Faction)))));
    }

    static void Order(Pawn caller, VehiclePawn vehicle, Faction faction)
    {
        Job job = JobMaker.MakeJob(ParkedRadioDefOf.PhobosRadio_CallFactionAtVehicle, vehicle);
        job.commTarget = faction;
        job.playerForced = true;
        caller.jobs.TryTakeOrderedJob(job, JobTag.Misc);
    }
}

/// <summary>
/// A colonist calling another faction at a vehicle's radio (target A, the vehicle; the faction is the job's comms target, as at a desk): walks up to
/// it, keys the call where it goes by Morse, and makes it. Ends with a message when the vehicle drives off or the faction goes out of reach.
/// </summary>
public class JobDriver_PhobosCallFactionAtVehicle : JobDriver
{
    /// <summary>What it waits for and how far it has come, as the bar and the job's line show it.</summary>
    readonly CallProgress progress = new();

    VehiclePawn? Vehicle => job.targetA.Thing as VehiclePawn;

    // The vehicle is not booked: others may board it, load it or mend it meanwhile. Its HF antenna carries one call at a time (RadioOnAir).
    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    public override string GetReport() => progress.Report(job.commTarget as Faction, job.targetA.Thing) ?? base.GetReport();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        AddFinishAction(_ => RadioOnAir.Release(pawn));
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        yield return progress.Show(AtVehicle("PhobosRadio_CallSetupAtVehicle", () =>
        {
            if (Link() is not { } link) return;
            progress.Begin(pawn, link);
        }, () =>
        {
            if (Link() is { } link && progress.Answered(link)) ReadyForNextToil();
        }, ToilCompleteMode.Never));
        Toil call = AtVehicle("PhobosRadio_CallFactionAtVehicle", () =>
        {
            if (Link() is not { } link) return;
            AwayCalls.Note(ParkedRadio.Beside(Vehicle!, pawn), link);
            RadioCallDialog.OpenForJob(this, link.Faction, link);
        }, null, ToilCompleteMode.Delay);
        call.defaultDuration = FactionCallOnTheGo.OnTheLineTicks;
        yield return call;
    }

    Toil AtVehicle(string name, System.Action begin, System.Action? tick, ToilCompleteMode mode)
    {
        Toil toil = ToilMaker.MakeToil(name);
        toil.initAction = () =>
        {
            pawn.pather.StopDead();
            begin();
        };
        toil.tickIntervalAction = _ =>
        {
            pawn.rotationTracker.FaceTarget(job.targetA);
            tick?.Invoke();
        };
        toil.handlingFacing = true;
        toil.defaultCompleteMode = mode;
        return toil;
    }

    /// <summary>The line to the faction now, or null with the job ended and the player told why.</summary>
    FactionDoctorLink? Link()
    {
        string why;
        if (Vehicle is not { Spawned: true } vehicle || job.commTarget is not Faction faction) why = "PhobosRadioConvoyCall_NoRadio".Translate().Resolve();
        else if (VehicleHf.Moving(vehicle)) why = "PhobosRadioParked_Moving".Translate().Resolve();
        else if (AwayCalls.LinkTo(ParkedRadio.Beside(vehicle, pawn), faction) is not { } link)
            why = "PhobosRadioCall_LostTouch".Translate(pawn.LabelShort.Named("PAWN"), faction.Name.Named("FACTION")).Resolve();
        else if (RadioOnAir.Blocking(pawn.Map, link, pawn) is { } other)
            why = "PhobosRadioParked_Busy".Translate(other.LabelShort.Named("PAWN"), vehicle.LabelShort.Named("VEHICLE")).Resolve();
        else return link;
        Messages.Message(why, new LookTargets(pawn), MessageTypeDefOf.RejectInput, historical: false);
        EndJobWith(JobCondition.Incompletable);
        return null;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        progress.ExposeData();
    }
}
