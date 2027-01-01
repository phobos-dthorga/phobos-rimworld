using System;
using System.Collections.Generic;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>Who writes a letter of the world's: a town, somebody the colony has met, or a stranger.</summary>
public enum WorldWriter { Town, Met, Stranger }

/// <summary>A kind of town, by what is so of it now (Radio 0.582.0, RW35): every condition given must hold (<see cref="Physics.StrangerRule"/>).</summary>
public class TownTrait
{
    public TownSize leastSize = TownSize.Village, mostSize = TownSize.City;
    public TownTimes times = TownTimes.Any;
    /// <summary>How near the home written to it must lie, in world tiles; nought for any distance.</summary>
    public float withinTiles;
    /// <summary>The least Medical skill of the best doctor there; nought for no matter.</summary>
    public int doctor;

    public bool Of(TownFacts town) => StrangerRule.Is(town, (int)leastSize, (int)mostSize, times, withinTiles, doctor);
}

/// <summary>
/// A letter the world writes to the colony of its own accord (Radio 0.196.0; docs/development/radio-mail.md, slice 5). Its words are a rule pack of its own; what it means, and
/// what can be answered, is its <see cref="workerClass"/>. A modder adds one in XML with a shipped worker and new words, or with a worker of their own.
/// </summary>
public class WorldLetterDef : Def
{
    public Type workerClass = typeof(WorldLetterWorker);
    public WorldWriter from;
    /// <summary>How likely it is to be the one written, among its writers' letters; nought for one that is written only when something has happened.</summary>
    public float weight = 1f;
    /// <summary>The fewest days between two of it.</summary>
    public float everyDays = 10f;
    public PhobosMailKindDef? kind;
    public MailGrade grade;
    /// <summary>What is reckoned for it before it is written, in kilobytes; written, it weighs its words.</summary>
    public float kilobytes = 2f;
    /// <summary>What goes with its words, in kilobytes (Radio 0.635.0; docs/development/mail-and-data/files-and-sizes.md, DF5): a picture, or papers under seal.</summary>
    public float attachedKilobytes;
    /// <summary>Its words: r_subject and r_letter, and whatever else its worker writes later.</summary>
    public RulePackDef? words;
    /// <summary>What its worker tells the words, beside what every letter knows (writer, home, town, faction, weather): only these may stand in them.</summary>
    public List<string> facts = new();
    /// <summary>How long an answer is waited for once it has come, in days; nought for one that asks nothing.</summary>
    public float answerDays;
    /// <summary>How long after an answer something comes of it, in days.</summary>
    public FloatRange thenDays = new(1f, 3f);
    /// <summary>Goodwill with whoever wrote, for a friendly answer.</summary>
    public int goodwill;
    /// <summary>The silver it asks for.</summary>
    public IntRange silver;
    /// <summary>
    /// The kinds of town where what it says is so (Radio 0.582.0, RW35): it is true when it was handed in at one of them, and nowhere else, so the postmark tells. It reads the same either way.
    /// </summary>
    public List<TownTrait> trueFrom = new();
    /// <summary>
    /// How often it is all true, for a letter that names no kinds of town in <see cref="trueFrom"/>: then nothing in the game says whether its writer is honest, and only a chance can. None of ours uses it.
    /// </summary>
    public float trueChance = 1f;
    /// <summary>For one that turns out true: how many times over the silver comes back.</summary>
    public float returns = 5f;
    /// <summary>What it asks for or brings, one of these.</summary>
    public List<ThingDefCountRangeClass> things = new();
    /// <summary>What comes instead when it is true.</summary>
    public List<ThingDefCountRangeClass> trueThings = new();
    /// <summary>What it may be about: one is drawn, and its lines ask for it.</summary>
    public List<string> topics = new();
    /// <summary>How its people take it when it ends well, and when it does not.</summary>
    public ThoughtDef? gladThought, sorryThought;
    /// <summary>
    /// What it waits for once nothing more comes of it by itself (Radio 0.588.0, RW39): nothing is written until that is so, however long it takes, and some never come true. What is written then is
    /// <see cref="thenWrites"/>, or with none its own words again, from r_latersubject and r_later. At most 24 wait at once for one home.
    /// </summary>
    public WorldFactDef? waitsFor;
    /// <summary>The letter that is written when what it waits for has come true, by whoever writes such letters.</summary>
    public WorldLetterDef? thenWrites;
    /// <summary>The quests one of which a map is, where the game has none of its own that traders pass on.</summary>
    public List<QuestScriptDef> leads = new();

    [Unsaved] WorldLetterWorker? worker;

    public WorldLetterWorker Worker => DefWorkers.Made(ref worker, workerClass, typeof(WorldLetterWorker), this, static (w, d) => w.Def = d);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<WorldLetterWorker>(workerClass) is { } workerProblem) yield return workerProblem;
        if (words == null) yield return "it has no words";
        if (kind == null) yield return "it has no kind of message";
        if (trueChance is < 0f or > 1f) yield return "trueChance is a share from 0 to 1";
        if (thenWrites != null && waitsFor == null) yield return "thenWrites is read only beside waitsFor: say what it waits for, or leave it out";
        if (trueFrom.Count > 0 && trueChance < 1f) yield return "trueChance is not read beside trueFrom: leave one of the two out";
        foreach (TownTrait trait in trueFrom)
            if (trait.leastSize > trait.mostSize) yield return "a kind of town in trueFrom has a leastSize above its mostSize, so no town is ever one";
    }
}
