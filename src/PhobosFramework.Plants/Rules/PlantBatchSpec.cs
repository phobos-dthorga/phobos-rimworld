using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>A test of one of the plant's own readings, in the unit it is shown in (Framework 0.1022.0): at least so much, at most so much, or both.</summary>
public class ReadingTest
{
    /// <summary>The reading's key.</summary>
    public string reading = "";
    public double atLeast = double.NaN, atMost = double.NaN;

    public bool Holds(double value) => !(value < atLeast) && !(value > atMost);
}

/// <summary>What a batch cannot go on without, and the words said while it waits.</summary>
public class PlantStepNeed : ReadingTest
{
    /// <summary>What it says while this does not hold: "It waits for borate ore."</summary>
    public string waits = "";
}

/// <summary>
/// One step of a works' batch (Framework 0.1022.0; docs/development/machines-and-chemistry/chemistry-fine-chemicals.md, FC66). It is a stage of the step
/// reading, so the window, the Machine tab, the log and a stage's effects show and do it as they do any stage. While it runs, its changes are laid on the
/// works' own devices and vessels, in the words a control's option uses.
/// </summary>
public class PlantStepSpec : ReadingStage
{
    /// <summary>The least time it takes, in hours; with none it ends as soon as <see cref="until"/> holds.</summary>
    public double hours;
    /// <summary>What ends it once its time is done, all of them together; none: its time alone.</summary>
    public List<ReadingTest> until = new();
    /// <summary>What it cannot go on without. While one does not hold the step stands still, and the works says that one thing.</summary>
    public List<PlantStepNeed> needs = new();
    /// <summary>What it changes while it runs: after the controls, before the fitted upgrades.</summary>
    public List<PlantChange> changes = new();
    /// <summary>
    /// The parts, by key, that a vessel hotter than their <see cref="WearSpec.hardAbove"/> does not harm during it (Framework 0.1067.0): what the step makes stands between them
    /// and the heat, as carbide's crust does for a hearth's lining. Their wear by work and by starting is as ever.
    /// </summary>
    public List<string> spares = new();
}

/// <summary>
/// Work a works does in batches, one step after another: fill, press, filter, let down. A batch begins by itself once everything it needs is there, and the
/// next begins after it, unless a control stands at an option that is off or asks for no more (<see cref="ControlOption.lastBatch"/>).
/// </summary>
public class PlantBatchSpec
{
    /// <summary>
    /// Its name where a works can make more than one kind (Framework 0.1067.0; <see cref="PlantSpec.batches"/>), and what a player calls it: "calcium carbide". A works' one and
    /// only batch needs neither. Never changed once shipped; the steps' own keys are what a save holds.
    /// </summary>
    public string key = "", label = "";
    /// <summary>What must be there before a batch begins.</summary>
    public List<PlantStepNeed> needs = new();
    public List<PlantStepSpec> steps = new();
    /// <summary>Somebody must begin each batch (Framework 0.1069.0): with everything there, it waits to be started (<see cref="PlantBatch.Begin"/>).</summary>
    public bool byHand;
}
