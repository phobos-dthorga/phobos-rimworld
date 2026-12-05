using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>One thing a home counts in its reports (Radio 0.189.0; docs/development/radio-mail.md, ML18), and the least it would like to have: so many, and so many more a head.</summary>
public sealed class StoresWatched
{
    public ThingDef? thing;
    public int least;
    public float eachPerson;

    public int Floor(int people) => least + (int)System.Math.Ceiling(eachPerson * people);
}

/// <summary>
/// What a manner of writing adds to what its letter's words know (Radio 0.227.0): something to say, as [name], and something a line may ask, as name==value. What the letter knows already stays.
/// </summary>
public sealed class LetterTold(System.Action<string, string?> fact, System.Action<string, string> asked)
{
    /// <summary>Words for [name]. With none, nothing is told, and a line that uses it must ask first.</summary>
    public void Fact(string name, string? words) => fact(name, words);
    public void Asked(string name, string value) => asked(name, value);
    public void Asked(string name, bool is_) => asked(name, is_ ? "true" : "false");
}

/// <summary>
/// How somebody away writes home (Radio 0.189.0; ML20): their opening, what they dwell on and how they close, for those with one of its traits; one with none is for anybody.
/// A modder adds a manner in XML. Since Radio 0.227.0 one that goes by something other than traits, or has something of its own to tell, is a class of theirs that inherits this one.
/// </summary>
public class LetterMannerDef : Def
{
    public List<TraitRequirement> traits = new();
    /// <summary>Their own words, included with the letter's shared pack: greeting, mind and closing.</summary>
    public RulePackDef? words;
    public float commonality = 1f;

    /// <summary>How well it fits somebody: one for a trait of theirs goes before one for anybody.</summary>
    public virtual float WeightFor(Pawn writer) => traits.Count == 0 ? commonality * 0.01f : traits.Exists(trait => trait.HasTrait(writer)) ? commonality : 0f;

    /// <summary>What its own words may use or ask beside what every letter knows. <paramref name="reader"/> is null where it is to everybody.</summary>
    public virtual void Tell(Pawn writer, Pawn? reader, LetterTold told) { }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (words == null) yield return "a manner of writing needs its words";
    }
}

[DefOf]
public static class RoadDefOf
{
    /// <summary>What carries anything our own people write, as a piece of mail.</summary>
    public static SatelliteMailDef PhobosRadio_OwnPost = null!;
    /// <summary>Somebody overdue, or heard again; a convoy's report; a place's; another home's; a letter in somebody's own hand; advice on a patient.</summary>
    public static Phobos.Framework.Mail.PhobosMailKindDef PhobosRadio_Overdue = null!;
    public static Phobos.Framework.Mail.PhobosMailKindDef PhobosRadio_RoadReport = null!;
    public static Phobos.Framework.Mail.PhobosMailKindDef PhobosRadio_PlaceReport = null!;
    public static Phobos.Framework.Mail.PhobosMailKindDef PhobosRadio_HomeReport = null!;
    public static Phobos.Framework.Mail.PhobosMailKindDef PhobosRadio_LetterHome = null!;
    public static Phobos.Framework.Mail.PhobosMailKindDef PhobosRadio_DoctorsAdvice = null!;
    /// <summary>The shared half of a letter's words.</summary>
    public static RulePackDef PhobosRadio_OwnLetter = null!;
    public static ThoughtDef PhobosRadio_LetterFromAway = null!;

    static RoadDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RoadDefOf));
}
