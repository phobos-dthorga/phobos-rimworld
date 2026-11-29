using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>Who calls ahead of an incident (Radio 0.82.0; docs/development/radio-life-on-the-air.md, RN28 and RN29).</summary>
public enum ForewarningFrom
{
    /// <summary>A neighbour whose town the colony's stations reach, not hostile: more of them, sooner.</summary>
    Neighbours,
    /// <summary>A neighbour in reach, or failing one, the colony's own HF station hearing a bulletin (the space weather bulletin).</summary>
    NeighboursOrHf,
    /// <summary>The stranger the incident brings, calling for themselves.</summary>
    Stranger,
}

/// <summary>
/// Incidents heard first on the radio (Radio 0.82.0, RN28 and RN29): when the storyteller fires one of <see cref="incidents"/> on a colony
/// with a working station and someone on watch, the radio's storyteller hook holds it and queues it again <see cref="firstHours"/> later
/// (and <see cref="perMoreHours"/> more for each further neighbour who warns, at most <see cref="mostHours"/>), with a letter. Other modders
/// add an incident to a Def, or a Def of their own, in XML. The letter's words take {WHO}, {WHAT} (the incident's own label), {TIME} and
/// {COLONY}.
/// </summary>
public class RadioForewarningDef : Def
{
    public List<IncidentDef> incidents = new();
    public ForewarningFrom from;
    public float firstHours = 2f;
    public float perMoreHours = 1f;
    public float mostHours = 6f;
    public LetterDef? letter;
    [MustTranslate] public string letterLabel = "";
    [MustTranslate] public string letterText = "";

    private static Dictionary<IncidentDef, RadioForewarningDef>? byIncident;

    /// <summary>The Def that calls ahead of this incident, or null; looked up once.</summary>
    public static RadioForewarningDef? For(IncidentDef incident)
    {
        if (byIncident == null)
        {
            byIncident = new Dictionary<IncidentDef, RadioForewarningDef>();
            foreach (RadioForewarningDef def in DefDatabase<RadioForewarningDef>.AllDefsListForReading)
                foreach (IncidentDef one in def.incidents)
                    if (one != null && !byIncident.ContainsKey(one)) byIncident[one] = def;
        }
        return byIncident.TryGetValue(incident, out RadioForewarningDef? found) ? found : null;
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (incidents.Count == 0) yield return "lists no incidents";
        if (letterLabel.NullOrEmpty() || letterText.NullOrEmpty()) yield return "has no letter";
    }
}
