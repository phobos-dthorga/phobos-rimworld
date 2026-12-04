using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Correspondence;
using Phobos.Framework.Mail;
using Phobos.Radio.Physics;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>Something worth writing about: its name, which its words ask for as <c>topic==</c>, and the game's own tales that are it. By name, so one that is not there is no error.</summary>
public class PenPalTopic
{
    [NoTranslate] public string name = "";
    [NoTranslate] public List<string> tales = new();
}

/// <summary>
/// What friends by letter go by (Radio 0.225.0; docs/development/radio-care-mail.md, CL36): on the Def of a kind of correspondence whose worker is <see cref="Services.PenPalWorker"/>, ours or
/// another mod's. Every figure is authored, for the owner's review.
/// </summary>
public class PenPalExtension : DefModExtension
{
    /// <summary>The letters' words, by the names its own comment in XML gives.</summary>
    public RulePackDef? words;
    /// <summary>What its letters are in the mail; its folder is where they go.</summary>
    public PhobosMailKindDef? mail;
    /// <summary>What a letter leaves whoever reads it with: one stage for each stage of friendship, and one more for sweethearts. What a comfort after a loss leaves besides.</summary>
    public ThoughtDef? letterThought, comfortThought;
    /// <summary>What each thinks of the other for it: one of the game's thoughts that add up, for both.</summary>
    public ThoughtDef? opinionThought;
    /// <summary>A letter that hurt, then one that ends it; and what the two think of each other for the first.</summary>
    public ThoughtDef? quarrelThought, quarrelOpinion;
    /// <summary>They have met: unasked, then as somebody expected.</summary>
    public ThoughtDef? metThought;
    /// <summary>The other has died: a friend, then a sweetheart.</summary>
    public ThoughtDef? lostThought;
    /// <summary>What a letter weighs in kilobytes, and how many hours it takes to write.</summary>
    public float kilobytes = 2f, writeHours = 0.5f;
    /// <summary>Days until a letter is answered, on each side.</summary>
    public FloatRange answerDays = new(2f, 4f);
    /// <summary>Hours a friend who visits stays, and days from their letter until they come; days an invitation stands.</summary>
    public int visitHours = 30;
    public FloatRange visitDays = new(1f, 3f);
    public float invitedDays = 15f;
    /// <summary>Days there are to answer somebody who asks to come and live here, and until they come.</summary>
    public float askedDays = 15f;
    public FloatRange joinDays = new(2f, 4f);
    /// <summary>What a friend may send with a letter.</summary>
    public List<ThingDefCountRangeClass> gifts = new();
    /// <summary>What people write about, by the game's own tales of them, for as many days after.</summary>
    public List<PenPalTopic> topics = new();
    public float topicDays = 20f;
    /// <summary>Whether people find somebody they have never met; whether two may be more than friends; whether anybody asks to come and live here.</summary>
    public bool strangers = true, love = true, joins = true;

    /// <summary>What two who part may become instead, when they cannot leave it at that (Radio 0.226.0); null where it simply ends.</summary>
    public PhobosCorrespondenceDef? fallsTo;

    [Unsaved] Dictionary<string, string>? byTale;

    /// <summary>What a tale is to write about; null for nothing.</summary>
    public string? TopicOf(TaleDef tale) => (byTale ??= topics.SelectMany(static topic => topic.tales.Select(name => (name, topic.name))).GroupBy(static pair => pair.Item1).ToDictionary(static pairs => pairs.Key, static pairs => pairs.First().Item2))
        .GetValueOrDefault(tale.defName);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (words == null || mail == null) yield return "friends by letter need words and a kind of mail";
        if (kilobytes <= 0f || writeHours <= 0f || answerDays.min <= 0f) yield return "a letter weighs something, and takes time to write and to answer";
    }
}

[DefOf]
public static class PenDefOf
{
    public static PhobosCorrespondenceDef PhobosRadio_PenPals = null!;
    public static PhobosCorrespondenceDef PhobosRadio_Frenemies = null!;
    /// <summary>A letter from one of the colony's on its way to somebody out in the world.</summary>
    public static SatelliteMailDef PhobosRadio_PenLetter = null!;
    public static JobDef PhobosRadio_WriteToFriend = null!;

    static PenDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(PenDefOf));
}

/// <summary>What frenemies go by, besides what friends by letter do (Radio 0.226.0). Every figure is authored, for the owner's review.</summary>
public class FrenemyExtension : PenPalExtension
{
    /// <summary>Days between two notes at one home.</summary>
    public FloatRange noteDays = new(2f, 4f);
    /// <summary>What the social log has of a note that was left.</summary>
    public InteractionDef? interaction;
    /// <summary>What two who have become friends go on as, where they are apart.</summary>
    public PhobosCorrespondenceDef? friends;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (letterThought != null && letterThought.stages.Count != Enum.GetValues(typeof(FrenemyNote)).Length) yield return "the mood of a note needs a stage for each sort: " + string.Join(", ", Enum.GetNames(typeof(FrenemyNote)));
    }
}
