using System.Collections.Generic;
using System.Xml;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using Verse;

// Framework 0.625.0 (docs/development/machine-systems.md, MS1 and MS2): the specs of the one systems model, moved into the core from D'thorga
// Framework's vehicles. They keep their namespace and names, so every Def, patch and other mod's XML or code that names them reads as before.
namespace Phobos.VehicleSystems;

/// <summary>
/// Named figures in XML as plain elements, &lt;batteryAmpHours&gt;45&lt;/batteryAmpHours&gt;, the way the game reads stat lists. A system
/// declares its parameters with their defaults; a loadout overrides some of them for its vehicles.
/// </summary>
public class ParameterSet
{
    public readonly Dictionary<string, float> values = new();

    public void LoadDataFromXmlCustom(XmlNode xmlRoot)
    {
        foreach (XmlNode child in xmlRoot.ChildNodes)
        {
            if (child is not XmlElement element) continue;
            values[element.Name] = ParseHelper.FromString<float>(element.InnerText);
        }
    }

    public IEnumerable<KeyValuePair<string, double>> AsDoubles()
    {
        foreach (KeyValuePair<string, float> pair in values) yield return new KeyValuePair<string, double>(pair.Key, pair.Value);
    }
}

/// <summary>Where a quantity starts on a vehicle that has never run the system.</summary>
public enum QuantityStart
{
    Ambient,
    Full,
    Empty,
    Value,
}

/// <summary>How a quantity is shown. The unit changes only the words around the number, never the number.</summary>
public enum QuantityUnit
{
    Plain,
    Celsius,
    Fraction,
    Hours,
    /// <summary>Degrees above (or below) something, such as a limit: shown as a temperature difference (Framework 0.92.1).</summary>
    CelsiusOffset,
    /// <summary>A switch that is 0 or 1: shown as off or on.</summary>
    OnOff,
    /// <summary>Power in watts (Framework 0.631.0: a computer's draw).</summary>
    Watts,
}

/// <summary>A range of a quantity with a name and what happens while the quantity is in it.</summary>
public class StageSpec
{
    public float from = float.NaN;
    public float to = float.NaN;
    [MustTranslate] public string label = "";
    /// <summary>What the stage is called while the engine is off, where its usual word would mislead (Framework 0.114.0; owner, 16 Nov
    /// 2026: a parked helicopter read "hydraulic pressure 0%, control boost 100% (boosted)"). The inspect line then gives this word alone,
    /// without the figure. Empty: the usual label.</summary>
    [MustTranslate] public string? labelEngineOff;
    /// <summary>Whether Plain mode names this stage on the inspect line (a normal stage stays quiet there).</summary>
    public bool notable;
    /// <summary>
    /// Whether entering this stage is kept in the vehicle's event log and noted as seen in play, with no inspect line, lamp, chime or report
    /// tone (Framework 0.290.0; the owner's choice by card, 25 Nov 2026, "logged only, no lamps", so a test row can be evidenced from saves
    /// without the stage looking like a warning). The log is what the graphs mark, so it still marks them. A notable stage is always
    /// logged as well.
    /// </summary>
    public bool logged;

    /// <summary>Whether entering this stage is kept in the event log and noted as seen in play: notable or logged.</summary>
    public bool Recorded => notable || logged;
    public List<MachineEffect> effects = new();

    /// <summary>Whether the stage stops the machine or harms it (a refusal, damage, an explosion, a forced stop): a red lamp on the dashboard, and
    /// the warning chime when a lamp lights. One rule for both, read by the presentation and the sounds alike; each effect says whether it is
    /// one (<see cref="MachineEffect.Severe"/>, Framework 0.625.0).</summary>
    public bool Severe
    {
        get
        {
            foreach (MachineEffect effect in effects)
            {
                if (effect.Severe) return true;
            }
            return false;
        }
    }
}

/// <summary>One state variable of a system: a temperature, a charge, a level, a count of hours.</summary>
/// <summary>Which way a reading moves as its part wears from use, if it does (Framework 0.627.0; <see cref="QuantitySpec.wears"/>).</summary>
public enum QuantityWear
{
    None,
    Rises,
    Fades,
}

public class QuantitySpec
{
    public string name = "";
    /// <summary>The dashboard picture for this quantity's warnings: one white shape the dashboard tints. Without a picture the warning shows in words.</summary>
    public string? telltale;
    [MustTranslate] public string label = "";
    /// <summary>What the Systems tab and a report call the reading, where its label only reads well in front of a stage ("turbine
    /// temperature: over its continuous limit"); the label when empty (Framework 0.92.1).</summary>
    [MustTranslate] public string? detailLabel;
    /// <summary>What the reading is and what moves it, in a sentence or two: its tooltip on the Systems tab and the Dashboard (Framework
    /// 0.96.0; owner, 11 Nov 2026: context, not the figure again). In the game world: no mod, setting or signal is named.</summary>
    [MustTranslate] public string? description;
    public QuantityUnit unit = QuantityUnit.Plain;
    public float min;
    public float max = 1f;
    public QuantityStart startsAt = QuantityStart.Full;
    public float startValue;
    /// <summary>When set, the quantity is not integrated: each interval it is the product of these inputs.</summary>
    public List<MachineInput>? derivedFrom;
    /// <summary>Hidden quantities work as usual but never appear on the inspect line.</summary>
    public bool hidden;
    /// <summary>Whether a building's inspect line shows it (Framework 0.631.0): off, it shows on the building's Machine tab only, so a machine
    /// with many readings keeps its inspect pane short. Vehicles have their own panes and do not read it.</summary>
    public bool inspectLine = true;
    /// <summary>A hidden quantity whose day is kept and saved all the same (Framework 0.346.0; the owner's yes of 27 Nov 2026), so a
    /// save check can read what a test row depends on: engine load, a body fire, the engine's condition. Engineer mode graphs it.
    /// Shown quantities always keep theirs.</summary>
    public bool keepHistory;
    /// <summary>A reading that means nothing on an aircraft (fording a river): its tabs and the diagnosis leave it out there (Framework
    /// 0.136.1; the owner's screenshot of 18 Nov 2026 showed "Fording: off" on a Harrier). It still works as usual.</summary>
    public bool groundOnly;
    /// <summary>Shown as a gauge on the vehicle's Dashboard tab.</summary>
    public bool showOnDashboard;
    /// <summary>A slow reading that only rises between services (tread, brakes, hours since service): kept hourly for fifteen days and
    /// projected to its next stage worth a look on the Health tab (Framework 0.86.0).</summary>
    public bool wearTrend;
    /// <summary>Whether this reading is wear from use, and which way it moves as it wears (Framework 0.627.0): tread wear rises, a house
    /// battery's capacity fades. Its flows and effects that spend it follow "Parts of working machines wear" and "How fast they wear";
    /// a hit or a repair that moves it does not.</summary>
    public QuantityWear wears;
    /// <summary>For a quantity that counts what is used up (tread wear): the label for what is left ("tread"). The tabs' gauges then
    /// show what is left, full when new, as the battery and oil gauges do; the inspect line keeps the quantity's own label.</summary>
    [MustTranslate] public string? remainingLabel;
    public List<StageSpec> stages = new();
    /// <summary>Each part of a role keeps its own figure of this quantity (Framework 0.248.0; per-engine realism round two, the owner's card of
    /// 23 Nov 2026). Null: the vehicle keeps one figure, as every quantity did before.</summary>
    public PerPartSpec? perPart;

    public bool Derived => derivedFrom != null;
}

/// <summary>
/// A quantity kept per part (Framework 0.248.0, PartFigures): the system still works out one figure; what it gains each update is shared
/// among the parts, and the figure then reads the most worn part, so its stages, warnings and dashboard follow the part that needs it. A
/// restore sees to the most worn part first (or its whole axle), and a breakdown marked <c>mostWornOf</c> hits that part. Kept only where the
/// vehicle has two or more such parts. Saved with the vehicle.
/// </summary>
public class PerPartSpec
{
    /// <summary>Each engine of the powertrain, wearing by the work each does (Engine1, Engine2 and so on).</summary>
    public bool engines;
    /// <summary>Otherwise every part bound to this role.</summary>
    public string? role;
    /// <summary>For parts that sit at the wheels: how much the front axle's parts wear against the others' 1 (AUTHORED per system).</summary>
    public float frontAxleWeight = 1f;
    /// <summary>A restore does the most worn part's whole axle, as brake pads are changed an axle at a time.</summary>
    public bool restoreByAxle;
}

/// <summary>A rate rule that moves one quantity: in, out, or toward a target.</summary>
public class FlowSpec
{
    public string name = "";
    public string quantity = "";
    public FlowKind kind = FlowKind.Into;
    /// <summary>For a Toward flow, what the quantity moves toward (the air, another quantity).</summary>
    public MachineInput? target;
    /// <summary>Multiplied together, then by the factor.</summary>
    public List<MachineInput> inputs = new();
    public float factor = 1f;
    public string? factorParameter;
    public string? divideByParameter;
    public float openAbove = float.NaN;
    public string? openAboveParameter;
    public float openBelow = float.NaN;
    public string? openBelowParameter;
    public float band;
    /// <summary>The flow runs only while this holds.</summary>
    public MachineCondition? when;
}
