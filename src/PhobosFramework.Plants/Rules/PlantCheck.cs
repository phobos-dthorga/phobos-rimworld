using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>
/// What is wrong with a plant's blueprint, in words for whoever wrote it (Framework 0.423.0): a reaction that does not balance, a device between vessels
/// that are not there, a part that drives nothing. The game asks when it loads Defs and the tests ask of the files we ship. Game-free.
/// </summary>
public static class PlantCheck
{
    public static List<string> Problems(PlantSpec spec, Func<string, SubstanceFigures?> substance, Func<string, ReactionFigures?> reaction)
    {
        var problems = new List<string>();
        var substances = new List<Substance>();
        double air = 0;
        foreach (string key in spec.substances)
        {
            SubstanceFigures? figures = substance(key);
            if (figures == null) problems.Add("no substance is called " + key);
            else if (Make(key, figures, problems) is { } made)
            {
                substances.Add(made);
                air += figures.airShare;
            }
        }
        // Everything else names substances, so it is not worth reading before they are right.
        if (problems.Count > 0) return problems;
        foreach (string key in spec.reactions)
        {
            ReactionFigures? figures = reaction(key);
            if (figures == null) problems.Add("no reaction is called " + key);
            else CheckReaction(key, figures, substances, problems);
        }
        CheckKeys(spec, problems);
        foreach (VesselSpec vessel in spec.vessels)
        {
            if (vessel.litres <= 0) problems.Add("the vessel " + vessel.key + " has no size");
            if (vessel.lossPerDay < 0 || vessel.lossPerDay >= 1 || (vessel.lossPerDay > 0 && !vessel.store)) problems.Add("the vessel " + vessel.key + " loses a share a day that is not one, or is no store");
            foreach (SubstanceAmount loss in vessel.lossOf)
            {
                CheckSubstance(spec, loss.substance, "the vessel " + vessel.key, problems);
                if (!vessel.store || loss.amount < 0 || loss.amount >= 1) problems.Add("the vessel " + vessel.key + " loses a share a day of " + loss.substance + " that is not one, or is no store");
            }
            foreach (string feeds in vessel.breach?.feeds ?? new List<string>()) CheckSubstance(spec, feeds, "the breach of " + vessel.key, problems);
            if (StoreBreachRule.Problem(vessel) is { } breach) problems.Add("the vessel " + vessel.key + " " + breach);
            if (vessel.breach is { seals: not "" } worn && spec.Part(worn.seals) < 0) problems.Add("the vessel " + vessel.key + " leaks by the wear of " + worn.seals + ", which is no part of the plant");
            if (HeatedStoreRule.Problem(vessel) is { } heating) problems.Add("the vessel " + vessel.key + " " + heating);
            foreach (SubstanceAmount held in vessel.holds) CheckSubstance(spec, held.substance, "the vessel " + vessel.key, problems);
        }
        foreach (DeviceSpec device in spec.devices)
        {
            CheckDevice(spec, device, air, problems);
            ReactionFigures? driven = device.reaction == "" ? null : reaction(device.reaction);
            if (device.kind == ProcessDeviceKind.NeutronSource)
            {
                NuclearStep? step = driven?.Build(device.reaction, substances, out _)?.Nuclear;
                foreach (string problem in NeutronSourceRule.Problems(spec, device, spec.reactions.Contains(device.reaction) ? driven : null, step)) problems.Add("the device " + device.key + " " + problem);
            }
            else if (driven?.nuclear != null) problems.Add("the device " + device.key + " drives a nuclear step, and only a neutron source can");
        }
        foreach (PartSpec part in spec.parts) CheckPart(spec, part, problems);
        foreach (ControlSpec control in spec.controls)
        {
            string who = "the control " + control.key;
            if (control.options.Count < 2) problems.Add(who + " has nothing to choose between");
            if (!control.options.Exists(option => option.key == control.start)) problems.Add(who + " starts at no option of its own");
            foreach (ControlOption option in control.options)
            {
                CheckChanges(spec, option.changes, who, problems);
                foreach (string skipped in option.skips)
                {
                    if (!spec.AllSteps().Exists(step => step.key == skipped)) problems.Add(who + "'s option " + option.key + " goes past " + skipped + ", which is no step of the plant's batch");
                }
                if (option.batch != "" && !spec.AllBatches().Exists(each => each.key == option.batch)) problems.Add(who + "'s option " + option.key + " makes " + option.batch + ", which is no batch of the plant");
                if (option.keeps == "" && option.keepsFor.Count == 0) continue;
                int kept = spec.Vessel(option.keeps);
                if (kept < 0 || !spec.vessels[kept].store || option.keepsFor.Count == 0) problems.Add(who + "'s option " + option.key + " keeps no store of the plant, or keeps it for nothing");
                foreach (string wanted in option.keepsFor) CheckSubstance(spec, wanted, who, problems);
            }
        }
        foreach (ReadingSpec reading in spec.readings) CheckReading(spec, reading, reading.reaction != "" && reaction(reading.reaction)?.nuclear != null, problems);
        CheckBatch(spec, problems);
        FoulingRule.Check(spec, problems, (at, figure, who) => CheckTarget(spec, at, figure, who, problems));
        return problems;
    }

    /// <summary>The substance, or null with why its figures cannot make one.</summary>
    public static Substance? Make(string key, SubstanceFigures figures, List<string> problems)
    {
        if (ChemicalFormula.Parse(figures.formula, out string error) == null) problems.Add(key + ": " + error);
        else if (figures.heat.Count == 0) problems.Add(key + " has no heat capacity");
        else if (figures.phase != MatterPhase.Gas && figures.density <= 0) problems.Add(key + " is a liquid or a solid with no density");
        else return figures.Build(key);
        return null;
    }

    /// <summary>What is wrong with one reaction over these substances: one that is missing, atoms that do not balance, or a nuclear step that cannot be one.</summary>
    public static void CheckReaction(string key, ReactionFigures figures, IReadOnlyList<Substance> substances, List<string> problems)
    {
        if (figures.uses.Count == 0 || figures.makes.Count == 0) problems.Add(key + " uses or makes nothing");
        else if (figures.Build(key, substances, out string lacks) is not { } made) problems.Add(key + " needs " + lacks);
        else if (figures.nuclear != null && NuclearStep.Make(figures.nuclear, substances, made.Terms, out string wrong) == null) problems.Add(key + ": " + wrong);
        else if (figures.nuclear != null && figures.rate != 0) problems.Add(key + " is a nuclear step with a rate: only its neutron source says how fast it goes");
        else if (made.Unbalanced() is { } unbalanced) problems.Add(unbalanced);
    }

    /// <summary>What changes to a plant, an upgrade's or a control's, name that it has not.</summary>
    public static void CheckChanges(PlantSpec spec, IEnumerable<PlantChange> changes, string who, List<string> problems)
    {
        foreach (PlantChange change in changes) CheckTarget(spec, change.at, change.figure, who, problems);
    }

    static void CheckTarget(PlantSpec spec, string at, PlantFigure figure, string who, List<string> problems)
    {
        if (PlantFigures.OfVessel(figure) ? spec.Vessel(at) < 0 : spec.DevicesAt(at).Count == 0) problems.Add(who + " changes the " + figure + " of " + at + ", which the plant has not");
        // Its draw is what keeps it from being a reactor, so nothing may lower it: an upgrade or a worn part changes its rating.
        else if (figure == PlantFigure.KilowattHoursPerMole && spec.DevicesAt(at).Any(device => spec.devices[device].kind == ProcessDeviceKind.NeutronSource)) problems.Add(who + " changes what the neutron source " + at + " draws for each mole, which nothing may");
    }

    static void CheckKeys(PlantSpec spec, List<string> problems)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (VesselSpec vessel in spec.vessels) CheckKey(vessel.key, seen, problems);
        foreach (DeviceSpec device in spec.devices) CheckKey(device.key, seen, problems);
        foreach (DeviceSpec device in spec.devices) if (device.group != "" && seen.Contains(device.group)) problems.Add("the device " + device.key + " is of the group " + device.group + ", which is something else's key");
        seen.Clear();
        foreach (PartSpec part in spec.parts) CheckKey(part.key, seen, problems);
        seen.Clear();
        foreach (ControlSpec control in spec.controls) CheckKey(control.key, seen, problems);
        seen.Clear();
        foreach (ReadingSpec reading in spec.readings) CheckKey(reading.key, seen, problems);
    }

    static void CheckKey(string key, HashSet<string> seen, List<string> problems)
    {
        if (key == "" || key == PlantSpec.OpenAir) problems.Add("something has no name of its own, or is called air");
        else if (!seen.Add(key)) problems.Add("two things are called " + key);
    }

    static void CheckSubstance(PlantSpec spec, string substance, string who, List<string> problems)
    {
        if (!spec.substances.Contains(substance)) problems.Add(who + " names the substance '" + substance + "', which is not on the plant's list");
    }

    static bool Air(string vessel) => vessel == "" || vessel == PlantSpec.OpenAir;

    static void CheckPlace(PlantSpec spec, string vessel, string who, List<string> problems)
    {
        if (!Air(vessel) && spec.Vessel(vessel) < 0) problems.Add(who + " names " + vessel + ", which is no vessel of the plant");
    }

    /// <summary>Whether one of the plant's controls gives a device its rating, as the works boiler's fuel does for its coal: until that is chosen, the device rests.</summary>
    static bool RatedByAnOption(PlantSpec spec, string device) =>
        spec.controls.Any(control => control.options.Any(option => option.changes.Any(change => change.at == device && change.figure == PlantFigure.Rating && change.set > 0)));

    static void CheckDevice(PlantSpec spec, DeviceSpec device, double air, List<string> problems)
    {
        string who = "the device " + device.key;
        if (device.rating < 0 || (device.rating == 0 && device.needs == "" && !RatedByAnOption(spec, device.key))) problems.Add(who + " has no rating");
        CheckPlace(spec, device.from, who, problems);
        CheckPlace(spec, device.to, who, problems);
        if (device.watch != "" && spec.Vessel(device.watch) < 0) problems.Add(who + " watches no vessel of the plant");
        foreach (string only in device.only) CheckSubstance(spec, only, who, problems);
        foreach (string held in device.holdsBack) CheckSubstance(spec, held, who, problems);
        if (device.heldBack is < 0 or > 1) problems.Add(who + " holds back a share that is not between 0 and 1");
        foreach (OutletSpec outlet in device.outlets)
        {
            CheckSubstance(spec, outlet.substance, who, problems);
            CheckPlace(spec, outlet.vessel, who, problems);
        }
        if (device.kindledBy != "" && (device.kind != ProcessDeviceKind.Burner || spec.Device(device.kindledBy) is var other && (other < 0 || spec.devices[other].kind != ProcessDeviceKind.Burner || spec.devices[other].to != device.to)))
            problems.Add(who + " is set alight by no burner in the same fire box");
        if (device.kind != ProcessDeviceKind.Burner && (device.flueThrough.Count > 0 || device.airThrough != "" || device.fan || device.pilot)) problems.Add(who + " is no burner, and has a flue, an air duct, a fan or a pilot flame");
        foreach (string through in device.airThrough == "" ? device.flueThrough : device.flueThrough.Append(device.airThrough))
        {
            if (spec.Vessel(through) is var way && (way < 0 || spec.vessels[way].store)) problems.Add(who + " sends its gas or draws its air through " + through + ", which is no vessel that keeps its own heat");
        }
        if (device.flueShare is < 0 or > 1 || device.airShare is < 0 or > 1) problems.Add(who + " gives or brings back a share of heat that is not between 0 and 1");
        if (device.follows != "" && (device.kind != ProcessDeviceKind.Burner || device.watch == "" || spec.Device(device.follows) is var main && (main < 0 || spec.devices[main].kind != ProcessDeviceKind.Main)))
            problems.Add(who + " follows no heat main of the plant, or is no burner that watches a vessel");
        else if (device.follows != "" && double.IsNaN(spec.devices[spec.Device(device.follows)].setCelsius)) problems.Add(who + " follows a heat main that never says at what heat it gives");
        if (device.pacedBy != "" && (device.kind != ProcessDeviceKind.Mover || spec.Device(device.pacedBy) is var pace && (pace < 0 || spec.devices[pace].kind is not (ProcessDeviceKind.Mover or ProcessDeviceKind.Cell) || pace >= spec.devices.IndexOf(device))))
            problems.Add(who + " keeps step with no mover or cell above it in the plant's list");
        if (device.stopsFull != "" && (spec.Vessel(device.stopsFull) is var full && (full < 0 || !spec.vessels[full].store) || device.kind is ProcessDeviceKind.Wall or ProcessDeviceKind.Valve || device.together > 0))
            problems.Add(who + " stops for a full " + device.stopsFull + ", which is no store of the plant, or is of a kind that cannot");
        if (device.airFrom != "" && (device.kind != ProcessDeviceKind.Burner || spec.Device(device.airFrom) is var fan && (fan < 0 || spec.devices[fan].kind != ProcessDeviceKind.Mover || spec.devices[fan].from != "")))
            problems.Add(who + " burns with the air of " + device.airFrom + ", which is no mover that brings air in");
        if (device.linked && device.kind != ProcessDeviceKind.NeutronSource) problems.Add(who + " stands outside the plant, and only a neutron source may");
        if (device.onCall && device.kind is ProcessDeviceKind.Wall or ProcessDeviceKind.Valve or ProcessDeviceKind.Main) problems.Add(who + " waits to be called, and is of a kind that works by itself");
        if (device.least is < 0 or > 1) problems.Add(who + " burns a least share that is not between 0 and 1");
        // A flame's oxygen comes with the rest of the air, whose heat goes up the flue: with no nitrogen in the plant it would burn far too hot.
        if (device.kind == ProcessDeviceKind.Burner && air < 0.9) problems.Add(who + " burns with air, but the plant's list holds only " + air.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " of what air is");
        switch (device.kind)
        {
            case ProcessDeviceKind.Cell or ProcessDeviceKind.Burner:
                if (!spec.reactions.Contains(device.reaction)) problems.Add(who + " drives no reaction of the plant");
                if (Air(device.from)) problems.Add(who + " takes from nothing");
                if (device.kind == ProcessDeviceKind.Cell && device.kilowattHoursPerMole <= 0) problems.Add(who + " takes no electricity");
                break;
            case ProcessDeviceKind.NeutronSource:
                break;
            case ProcessDeviceKind.Main:
                if (Air(device.from) || spec.Vessel(device.from) is var joined && (joined < 0 || spec.vessels[joined].store)) problems.Add(who + " joins a heat main to no vessel that keeps its own heat");
                if (!Air(device.to)) problems.Add(who + " is a heat main's join and goes to no other vessel: its port says which main");
                if (device.feed != "" && (spec.Vessel(device.feed) is var fed && (fed < 0 || !spec.vessels[fed].store) || device.feedPerKwh <= 0)) problems.Add(who + " draws on no store of the plant, or draws nothing");
                break;
            case ProcessDeviceKind.Turbine:
                if (Air(device.from) || Air(device.to) || new[] { device.from, device.to }.Any(end => spec.Vessel(end) is var at && (at < 0 || spec.vessels[at].store)))
                    problems.Add(who + " is a turbine, and needs two vessels that keep their own heat to work between");
                if (double.IsNaN(device.setCelsius)) problems.Add(who + " is a turbine that never stops: it has no setCelsius for what it leaves its heat in");
                if (device.efficiency is <= 0 or >= 1) problems.Add(who + " is a turbine whose efficiency is no share between 0 and 1");
                break;
            case ProcessDeviceKind.Heater or ProcessDeviceKind.Chiller:
                if (double.IsNaN(device.setCelsius)) problems.Add(who + " holds no heat: it has no setCelsius");
                if (device.kind == ProcessDeviceKind.Chiller && device.efficiency <= 0) problems.Add(who + " has no efficiency");
                break;
            default:
                if (Air(device.from) && Air(device.to)) problems.Add(who + " joins the open air to itself");
                break;
        }
    }

    static void CheckPart(PlantSpec spec, PartSpec part, List<string> problems)
    {
        string who = "the part " + part.key;
        if (part.does.Count == 0 && part.catalyst == "" && !spec.vessels.Exists(vessel => vessel.breach?.seals == part.key)) problems.Add(who + " drives nothing");
        if (part.catalyst != "" && spec.Vessel(part.catalyst) < 0) problems.Add(who + " is a catalyst in no vessel");
        foreach (PartEffect effect in part.does)
        {
            CheckTarget(spec, effect.at, effect.figure, who, problems);
            if (effect.from <= effect.to) problems.Add(who + " has failed before it begins to");
        }
        if (part.wear.device != "" && spec.DevicesAt(part.wear.device).Count == 0) problems.Add(who + " wears with no device of the plant");
        if (part.wear.vessel != "" && spec.Vessel(part.wear.vessel) < 0) problems.Add(who + " wears by no vessel of the plant");
        if (part.wear.harmedBy is { } harm)
        {
            CheckSubstance(spec, harm.substance, who + "'s wear", problems);
            if (spec.Vessel(part.wear.vessel) is var held && (held < 0 || spec.vessels[held].store) || harm.amount <= 0) problems.Add(who + " is harmed by what settles in no working vessel of the plant, or by none of it");
        }
    }

    /// <summary>A batch's steps (Framework 0.1022.0): each ends some day, says what it waits for, tests readings the plant has and changes what it has.</summary>
    static void CheckBatch(PlantSpec spec, List<string> problems)
    {
        int shown = spec.readings.FindAll(reading => reading.kind == PlantReadingKind.Step).Count;
        if (spec.batch == null)
        {
            if (spec.batches.Count > 0) problems.Add("the plant has other kinds of batch, and no first one (batch)");
            if (shown > 0) problems.Add("a reading reads a batch's step, but the plant has no batch");
            if (spec.controls.Exists(control => control.options.Exists(option => option.lastBatch))) problems.Add("a control's option asks for a last batch, but the plant has no batch");
            return;
        }
        if (shown != 1) problems.Add("a plant with a batch has one reading of the kind Step, to show it by");
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (PlantBatchSpec kind in spec.AllBatches())
        {
            string who = kind.key == "" ? "the batch" : "the batch " + kind.key;
            if (kind.steps.Count == 0) problems.Add(who + " has no steps");
            CheckNeeds(spec, kind.needs, who, problems);
            if (spec.batches.Count == 0) continue;
            if (kind.key == "" || kind.label == "") problems.Add("a plant that makes more than one kind of batch gives each a key and a label");
            else if (!seen.Add(kind.key)) problems.Add("two batches are called " + kind.key);
            if (!spec.controls.Exists(control => control.options.Exists(option => option.batch == kind.key))) problems.Add(who + " is asked for by no option of a control");
        }
        seen.Clear();
        foreach (PlantStepSpec step in spec.AllSteps())
        {
            string who = "the step " + step.key;
            CheckKey(step.key, seen, problems);
            if (step.key.Contains(' ')) problems.Add(who + " has a space in its key, which a save could not read back");
            if (step.label == "") problems.Add(who + " has no label");
            if (step.hours < 0 || (step.hours == 0 && step.until.Count == 0)) problems.Add(who + " needs hours, or until, or both");
            foreach (ReadingTest test in step.until) CheckTest(spec, test, who, problems);
            CheckNeeds(spec, step.needs, who, problems);
            CheckChanges(spec, step.changes, who, problems);
            foreach (string spared in step.spares)
            {
                if (spec.Part(spared) is var part && (part < 0 || double.IsNaN(spec.parts[part].wear.hardAbove))) problems.Add(who + " spares " + spared + ", which is no part that heat wears faster");
            }
        }
    }

    static void CheckNeeds(PlantSpec spec, List<PlantStepNeed> needs, string who, List<string> problems)
    {
        foreach (PlantStepNeed need in needs)
        {
            CheckTest(spec, need, who, problems);
            if (need.waits == "") problems.Add(who + " needs something of " + need.reading + " and has no words for waiting (waits)");
        }
    }

    static void CheckTest(PlantSpec spec, ReadingTest test, string who, List<string> problems)
    {
        int reading = spec.Reading(test.reading);
        if (reading < 0 || spec.readings[reading].kind == PlantReadingKind.Step) problems.Add(who + " tests '" + test.reading + "', which is no reading of the plant's vessels or devices");
        if (double.IsNaN(test.atLeast) && double.IsNaN(test.atMost)) problems.Add(who + " tests " + test.reading + " against nothing: give atLeast, atMost or both");
        else if (test.atLeast > test.atMost) problems.Add(who + " tests " + test.reading + " for what can never be");
    }

    static void CheckReading(PlantSpec spec, ReadingSpec reading, bool nuclear, List<string> problems)
    {
        string who = "the reading " + reading.key;
        bool vessel = reading.kind is PlantReadingKind.Celsius or PlantReadingKind.Bar or PlantReadingKind.Kilograms or PlantReadingKind.Full or PlantReadingKind.GasShare
            or PlantReadingKind.MostGasShare or PlantReadingKind.MassShare or PlantReadingKind.Converted or PlantReadingKind.MadePerDay or PlantReadingKind.HoldsBar or PlantReadingKind.Turned
            or PlantReadingKind.Activity;
        bool device = reading.kind is PlantReadingKind.FlowPerDay or PlantReadingKind.KilowattHoursPerKilogram or PlantReadingKind.Neutrons;
        bool reaction = reading.kind is PlantReadingKind.MostGasShare or PlantReadingKind.MadePerDay or PlantReadingKind.HoldsBar or PlantReadingKind.Turned;
        bool substance = reading.kind is PlantReadingKind.GasShare or PlantReadingKind.MostGasShare or PlantReadingKind.MassShare or PlantReadingKind.Converted
            or PlantReadingKind.MadePerDay or PlantReadingKind.KilowattHoursPerKilogram;
        if ((vessel || reading.vessel != "") && spec.Vessel(reading.vessel) < 0) problems.Add(who + " reads no vessel of the plant");
        if ((device || reading.device != "") && spec.Device(reading.device) < 0) problems.Add(who + " reads no device of the plant");
        else if (reading.kind == PlantReadingKind.Neutrons && !spec.devices[spec.Device(reading.device)].linked) problems.Add(who + " reads the neutrons of " + reading.device + ", which is no source that stands outside the plant");
        if ((reaction || reading.reaction != "") && !spec.reactions.Contains(reading.reaction)) problems.Add(who + " reads no reaction of the plant");
        else if (reading.kind == PlantReadingKind.Turned && !nuclear) problems.Add(who + " reads how far a nuclear step has come, of a reaction that is none");
        else if (nuclear && reading.kind is PlantReadingKind.MostGasShare or PlantReadingKind.HoldsBar or PlantReadingKind.MadePerDay)
            problems.Add(who + " reads a rate or a balance of a nuclear step, which has neither: read Turned, or its source's FlowPerDay");
        if (substance || reading.substance != "") CheckSubstance(spec, reading.substance, who, problems);
        if (reading.kind == PlantReadingKind.Converted) CheckSubstance(spec, reading.second, who, problems);
        if (reading.kind == PlantReadingKind.Fouled && spec.fouling == null) problems.Add(who + " reads how fouled a plant is that never fouls");
        if (reading.kind == PlantReadingKind.Activity && spec.Vessel(reading.vessel) is var lives && (lives < 0 || spec.vessels[lives].catalystKg <= 0))
            problems.Add(who + " reads how active " + reading.vessel + " is, and nothing lies in it (catalystKg)");
        if (reading.kind == PlantReadingKind.Washing && spec.batches.Count == 0)
            problems.Add(who + " reads whether the works must be washed between kinds of batch, and it makes one kind alone");
        // A step reading takes its range and its stages from the batch (PlantSpec.NameSteps).
        if (reading.kind == PlantReadingKind.Step) return;
        if (reading.most <= reading.least) problems.Add(who + " has no range for its history");
        if (!StageRule.Ordered(reading.stages.ConvertAll(stage => stage.from), reading.stages.ConvertAll(stage => stage.to))) problems.Add(who + " has stages that overlap or are out of order");
    }
}
