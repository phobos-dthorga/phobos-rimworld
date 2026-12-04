using System;
using System.Collections.Generic;
using System.Text;
using Phobos.Radio.Physics;
using RimWorld;
using Verse;
using Verse.Grammar;

namespace Phobos.Radio.Services;

/// <summary>How it is with somebody, the worst first: the order they stand in a list. Read by name in the letters' words and the texts.</summary>
public enum CareState { Broken, Coma, Low, Well }

/// <summary>What weighs on somebody most, by its sort. Which memory is which is for the rules Def to say.</summary>
public enum CareSort { None, Loss, Pain, Quarrel, Other }

/// <summary>
/// What somebody wrote of themself, kept with the piece of mail: how it was with them and what weighed most on them then, so that an answer never speaks of what came after. With it, once
/// it is decided, what the answer comes as.
/// </summary>
public sealed record CareWritten(TherapyForm Form, CareState State, CareSort Sort, string Worst)
{
    internal static CareWritten Now(Pawn patient)
    {
        Thought_Memory? worst = MindCare.WorstMemory(patient);
        return new CareWritten(TherapyForm.Letter, CareLetters.StateOf(patient), worst == null ? CareSort.None : CareRulesDef.Current.SortOf(worst.def), worst?.LabelCap ?? "");
    }

    public override string ToString() => Form + "|" + State + "|" + Sort + "|" + Worst;

    internal static CareWritten Parse(string text)
    {
        string[] parts = text.Split('|', 4);
        return parts.Length == 4 && Enum.TryParse(parts[0], out TherapyForm form) && Enum.TryParse(parts[1], out CareState state) && Enum.TryParse(parts[2], out CareSort sort)
            ? new CareWritten(form, state, sort, parts[3]) : new CareWritten(TherapyForm.Letter, CareState.Well, CareSort.None, "");
    }
}

/// <summary>What a counsellor's letter is told.</summary>
internal sealed record CareFacts(string Patient, string Counsellor, string Place, CareWritten Written, int Stage, bool Again, int Skill, bool ForBadDay);

/// <summary>
/// A counsellor's words (Radio 0.222.0; docs/development/radio-care-mail.md, CL25), put together by the game's grammar from a pack in XML and fed what is so: what weighs most on that
/// patient, in the words of their own memory, how it was with them, how long the two have written, and how skilled the writer is. A line comes back only when every other that fits has
/// been used as often.
/// </summary>
public static class CareLetters
{
    /// <summary>Social from which a counsellor writes as one who knows the work.</summary>
    const int Skilled = 10;

    /// <summary>How often each line has been used in this session.</summary>
    static readonly Dictionary<int, int> said = new();
    static readonly HashSet<string> facts = new() { "patient", "counsellor", "place", "worst" };

    public static CareState StateOf(Pawn pawn) => MindCare.BrokenDown(pawn) ? CareState.Broken : MindCare.Coma(pawn) != null ? CareState.Coma : MindCare.Low(pawn) ? CareState.Low : CareState.Well;

    internal static string Write(CareFacts of)
    {
        GrammarRequest request = default;
        request.Includes.Add(CareDefOf.PhobosRadio_CounselWords);
        request.Rules.Add(new Rule_String("patient", of.Patient));
        request.Rules.Add(new Rule_String("counsellor", of.Counsellor));
        request.Rules.Add(new Rule_String("place", of.Place));
        request.Rules.Add(new Rule_String("worst", of.Written.Worst));
        request.Constants["state"] = of.Written.State.ToString();
        request.Constants["sort"] = of.Written.Sort.ToString();
        request.Constants["trust"] = Math.Min(of.Stage, 2).ToString();
        request.Constants["again"] = of.Again ? "true" : "false";
        request.Constants["skilled"] = of.Skill >= Skilled ? "true" : "false";
        request.Constants["spoken"] = of.Written.Form == TherapyForm.Letter ? "false" : "true";
        request.customizer = new JointLetters.Least(said, facts);
        return GrammarResolver.Resolve(of.ForBadDay ? "r_badday" : "r_counsel", request, "PhobosRadio counsel").Trim();
    }

    /// <summary>For testing: a letter in every state, to somebody new and to somebody well known.</summary>
    internal static string Samples()
    {
        var text = new StringBuilder();
        foreach (CareState state in Enum.GetValues(typeof(CareState)))
            foreach (CareSort sort in Enum.GetValues(typeof(CareSort)))
                foreach (int stage in new[] { 0, 2 })
                {
                    var written = new CareWritten(stage == 0 ? TherapyForm.Letter : TherapyForm.Voice, state, sort, sort == CareSort.None ? "" : "My friend died");
                    text.AppendLine("--- " + state + ", " + sort + (stage == 0 ? ", first letter" : ", deep trust, spoken")).AppendLine(Write(new CareFacts("Omega", "Ada", "Saltmarsh", written, stage, stage > 0, stage == 0 ? 6 : 14, false))).AppendLine();
                }
        for (int i = 0; i < 4; i++)
            text.AppendLine("--- for a bad day").AppendLine(Write(new CareFacts("Omega", "Ada", "Saltmarsh", new CareWritten(TherapyForm.Voice, CareState.Well, CareSort.None, ""), i % 3, i > 0, 4 + 4 * i, true))).AppendLine();
        return text.ToString();
    }
}
