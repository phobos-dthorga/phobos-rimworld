using System.Collections.Generic;
using Phobos.Framework.Rules;

namespace Phobos.VehicleSystems;

/// <summary>
/// A data link's figures, for an aircraft's sensor row of the kind NarrowLink or WideLink (Framework 0.941.0; JS14 in
/// docs/development/vehicle-f35b-signature-sensors.md): what one jet sees, the others in its net see too. Who reaches whom is D'thorga Signals and Society's to work out,
/// with the high ground and the horizon between; without it a link does nothing. Every figure of ours is [authored], in the bands and powers such links are
/// said to have.
/// </summary>
public class DataLinkSpec
{
    public float megahertz;
    public float watts;
    /// <summary>The antenna's gain toward the set it talks to, in dBi, and what it lets out to everybody else: a beam lets out little.</summary>
    public float gainDbi, asideDbi;
    public float bandwidthHz = 1000000f;
    public float noiseFigureDb = 5f;
    /// <summary>How far a signal must stand over the noise to be read, in dB.</summary>
    public float neededDb = 10f;
    /// <summary>How fast it carries what it knows home, in bits a second (read of a wide link).</summary>
    public float bitsPerSecond = 100000f;

    public DataLinkFigures Figures => new(watts, gainDbi, asideDbi, megahertz, bandwidthHz, noiseFigureDb, neededDb);

    public IEnumerable<string> ConfigErrors()
    {
        if (megahertz <= 0f || watts <= 0f) yield return "a data link needs its frequency (megahertz) and its power (watts)";
        if (bandwidthHz <= 0f || bitsPerSecond <= 0f) yield return "a data link's bandwidth and speed must be above 0";
        if (asideDbi > gainDbi) yield return "a data link lets out more to the side (asideDbi) than toward the set it talks to (gainDbi)";
    }
}
