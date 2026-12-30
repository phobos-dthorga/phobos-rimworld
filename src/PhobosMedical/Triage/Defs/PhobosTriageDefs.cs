using System.Collections.Generic;
using Phobos.Framework.Defs;
using Phobos.Triage.Rules;
using RimWorld;
using Verse;

namespace Phobos.Triage.Defs;

/// <summary>
/// The starting values the design says to tune in play. One Def; the first loaded wins. Every figure is authored unless its
/// comment names a source. Player preferences (the defaults by group, the risk the doctors may take, messages) are mod settings.
/// </summary>
public class PhobosTriageRulesDef : PhobosRulesDef
{
    /// <summary>How often each map's patients are re-read and bills queued or withdrawn.</summary>
    public int recomputeIntervalTicks = 250;
    /// <summary>A vital capacity at or under this, pushed down by a lasting bad condition, is lethal: the game drops a pawn below 0.3 consciousness.</summary>
    public float lethalCapacityLevel = 0.3f;
    /// <summary>A capacity capped at or under this cripples (authored).</summary>
    public float cripplingCapacityLevel = 0.5f;
    /// <summary>A part efficiency or capacity offset at or under this cripples (authored).</summary>
    public float cripplingOffset = -0.5f;
    /// <summary>Dying within this many hours is immediate (authored).</summary>
    public float immediateHours = 6f;
    /// <summary>Dying within this many hours is urgent; past it still urgent, with a lower score (authored).</summary>
    public float urgentHours = 24f;
    /// <summary>A dying patient with a vital capacity at or under this is immediate whatever the clock (authored).</summary>
    public float immediateVitalLevel = 0.3f;
    /// <summary>Never queue past this many bills on one patient: the game's own list holds 15.</summary>
    public int maxBillsPerPatient = 15;
    /// <summary>A bill for a lethal condition goes to the top of the patient's list.</summary>
    public bool lethalBillsToTop = true;
    /// <summary>An ingredient that is not medicine and is worth at least this is a rare tool, kept for the player's own bills unless allowed (authored).</summary>
    public float rareToolMarketValue = 300f;
    /// <summary>Drug addictions and gene-driven chemical dependencies are left out of the pass entirely (owner's rule, 6 Nov 2026).</summary>
    public bool excludeChemicalDependencies = true;
    /// <summary>A replacement part at least this good against a natural one is prosthetic grade (authored: a simple prosthetic arm is 0.75).</summary>
    public float partGradeProsthetic = 0.75f;
    /// <summary>Bionic grade (authored: the game's bionics are 1.25).</summary>
    public float partGradeBionic = 1.25f;
    /// <summary>Archotech grade (authored: the game's archotech parts are 1.5).</summary>
    public float partGradeArchotech = 1.5f;
    /// <summary>Cures and upgrades (Medical 0.58.0): how many people one pass looks at, so a large colony's pass stays short (authored).</summary>
    public int betterPartsPatientsPerPass = 8;
    /// <summary>How long after everybody has been looked at, or with nothing in stock to fit, before the next look begins: an hour in game (authored).</summary>
    public int betterPartsRestTicks = 2500;
    /// <summary>The nearest goes (Medical 0.42.0): a far helper leaves a patient to someone at most this share of their own distance away (authored).</summary>
    public float nearHelpCloserShare = 0.5f;
    /// <summary>How long a patient may be left to someone nearer before anyone may come: half an hour in game (authored).</summary>
    public int nearHelpWaitTicks = 1250;
    /// <summary>For someone bleeding to death, at most this share of the time they have left (authored).</summary>
    public float nearHelpShareOfLife = 0.1f;
    /// <summary>A wait nobody has asked about for this long is over, and the next need starts a new one: three hours in game (authored).</summary>
    public int nearHelpForgetTicks = 7500;
    /// <summary>How long the nearest person found for a patient is kept before looking again.</summary>
    public int nearHelpLookTicks = 60;

    public ClassThresholds Thresholds => new(lethalCapacityLevel, cripplingCapacityLevel, cripplingOffset);
    public PartGradeThresholds PartGrades => new(partGradeProsthetic, partGradeBionic, partGradeArchotech);
    public TriageBands Bands => new(immediateHours, urgentHours, immediateVitalLevel);

    public static PhobosTriageRulesDef Current => Current<PhobosTriageRulesDef>();
}

/// <summary>
/// On a RecipeDef: the conditions it treats beyond its removesHediff (for a recipe whose worker does the removing in its own
/// way), or a refusal to ever be queued by the doctors on their own.
/// </summary>
public class PhobosTriageExtension : DefModExtension
{
    public List<HediffDef> treatsHediffs = new();
    public bool neverAutoQueue;
}

/// <summary>
/// On a RecipeDef: this operation fits an empty stack in a living person, which from then on keeps their mind (Medical 0.59.0). The doctors
/// queue it on their own for the people the player chose. Put it only on a recipe that takes an empty stack: one that takes a stack
/// holding a mind kills whoever it is fitted in.
/// </summary>
public class PhobosStackOperationExtension : DefModExtension
{
    /// <summary>The picture on each person's button: a texture path. Missing, the button shows a medicine.</summary>
    public string? buttonIcon;
    /// <summary>Beliefs whose holders are left out while beliefs are respected.</summary>
    public List<PreceptDef> objectedToBy = new();
    /// <summary>Beliefs whose holders are served first within their group.</summary>
    public List<PreceptDef> wishedForBy = new();
}
