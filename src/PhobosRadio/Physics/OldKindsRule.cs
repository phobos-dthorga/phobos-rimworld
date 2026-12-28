using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>
/// What a save from before Radio 0.583.0 calls the kinds that are Defs since then (docs/development/research-letters-and-payback.md, slice rw-s2): a paper's stage and a round's way
/// were names from fixed lists, how a piece of mail went was three ticks, and which papers a project had was a number. Each answer is the name of a Def of ours. Loading
/// asks these once for each thing an older save holds; a save written since then never does.
/// </summary>
public static class OldKindsRule
{
    public const string Findings = "PhobosRadio_PaperFindings", Method = "PhobosRadio_PaperMethod", Results = "PhobosRadio_PaperResults";
    public const string Mail = "PhobosRadio_RoundByMail", Voice = "PhobosRadio_RoundByVoice", Road = "PhobosRadio_RoundByRoad";
    public const string Microwave = "PhobosRadio_RouteMicrowave", Steps = "PhobosRadio_RouteSteps", DataRadio = "PhobosRadio_RouteDataRadio", Satellite = "PhobosRadio_RouteSatellite";

    /// <summary>The first of each list was never written, as the game leaves out a value that is the usual one.</summary>
    public static string Paper(string? stage) => stage switch { "Method" => Method, "Results" => Results, _ => Findings };

    public static string Way(string? way) => way switch { "Voice" => Voice, "Road" => Road, _ => Mail };

    public static string Route(bool microwave, bool dataRadio, bool steps) => microwave ? Microwave : steps ? Steps : dataRadio ? DataRadio : Satellite;

    /// <summary>The papers a project has had, from the bits of the old number: 1, 2 and 4 for the three there were.</summary>
    public static IEnumerable<string> Had(int marks)
    {
        if ((marks & 1) != 0) yield return Findings;
        if ((marks & 2) != 0) yield return Method;
        if ((marks & 4) != 0) yield return Results;
    }

    /// <summary>How a paper a project has had is kept: the project and the kind, by their names in code.</summary>
    public static string Mark(string project, string kind) => project + "|" + kind;
}
