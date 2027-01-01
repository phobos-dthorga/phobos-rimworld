using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.Health;
using Phobos.Framework.Identity;
using Phobos.Medical.BroughtBack.Rules;
using Phobos.Medical.Care;
using RimWorld;
using Verse;

namespace Phobos.Medical.BroughtBack;

/// <summary>
/// What is kept of somebody at the moment they die (SV168), under the person's own number: who they were, what was to be done for them, and the life the game clears, which is
/// handed back when they wake. Then how far their return has come. Every saved name begins with PhobosBack: never rename one.
/// </summary>
public sealed class ReturnNote : IExposable
{
    static readonly AccessTools.FieldRef<Pawn_WorkSettings, DefMap<WorkTypeDef, int>> Priorities = AccessTools.FieldRefAccess<Pawn_WorkSettings, DefMap<WorkTypeDef, int>>("priorities");

    public int Person = -1;
    public string Name = "";
    public int DiedAt;
    /// <summary>How they died, in the game's own words; "" where it gave none.</summary>
    public string Cause = "";
    public CareStanding Standing;
    public int Group = -1;
    public ReturnAnswer Answer;
    /// <summary>The player has not said yet, and is asked.</summary>
    public bool Asking;
    public bool Asked;
    /// <summary>Their own mind is lost, and this is the number of a copy of it that is left: that is what is asked about.</summary>
    public int Copy = -1;

    public ThingDef? Race;
    public PawnKindDef? Kind;
    public Gender Sex;
    public float Years;
    public XenotypeDef? Xenotype;
    public bool Objects, SameSexOnly, SameXenotypeOnly, SameRaceOnly;

    public Dictionary<WorkTypeDef, int> Work = new();
    public Building_Bed? Bed;
    public List<Thought_Memory> Memories = new();

    // How far it has come.
    public Corpse? Body;
    /// <summary>Since when the body has lain here waiting for a doctor, or -1.</summary>
    public int WaitsSince = -1;
    public bool Allowed;
    /// <summary>Their own body is not to be tried again: it was lost in the gestator.</summary>
    public bool BodyLost;
    public BodyChoice Choice;
    public Building? Gestator;
    /// <summary>The number of the body the gestator is at work on.</summary>
    public int BodyNumber = -1;
    public Pawn? Sleeve;
    public int Bill = -1;
    public int NotBefore;
    public int LostSince = -1;

    // What the page says, and where they are: read again on each look.
    [Unsaved] public CareLook Look;
    [Unsaved] public Map? Map;
    [Unsaved] public Thing? Where;

    /// <summary>Whether the colony means to bring them back, or may yet.</summary>
    public bool Wanted => Asking || Answer == ReturnAnswer.Yes;

    public ReturnNote() { }

    /// <summary>Read off somebody who is about to die, while the game still knows all of it.</summary>
    public ReturnNote(Pawn dying, CareStanding standing, ReturnAnswer answer)
    {
        PhobosReturnRulesDef rules = PhobosReturnRulesDef.Current;
        Person = Persons.SettledOf(dying);
        Name = dying.LabelShortCap;
        DiedAt = Find.TickManager.TicksGame;
        Standing = standing;
        Group = CareSheet.PutIn(dying)?.Number ?? -1;
        Answer = answer;
        Asking = answer == ReturnAnswer.AskMe;
        Race = dying.def;
        Kind = dying.kindDef;
        Sex = dying.gender;
        Years = dying.ageTracker.AgeBiologicalYearsFloat;
        Xenotype = dying.genes?.Xenotype;
        Objects = Holds(dying, rules.neverBack);
        SameSexOnly = Holds(dying, rules.sameSexOnly);
        SameXenotypeOnly = Holds(dying, rules.sameXenotypeOnly);
        SameRaceOnly = Holds(dying, rules.sameRaceOnly);
        Bed = dying.ownership?.OwnedBed;
        if (dying.workSettings is { EverWork: true } work)
        {
            DefMap<WorkTypeDef, int> set = Priorities(work);
            foreach (WorkTypeDef type in DefDatabase<WorkTypeDef>.AllDefsListForReading) Work[type] = set[type];
        }
        if (dying.needs?.mood?.thoughts.memories.Memories is { } memories) Memories.AddRange(memories);
    }

    static bool Holds(Pawn pawn, List<PreceptDef> beliefs)
    {
        if (!ModsConfig.IdeologyActive || beliefs.Count == 0 || pawn.Ideo is not { } ideo) return false;
        for (int i = 0; i < beliefs.Count; i++)
        {
            if (ideo.HasPrecept(beliefs[i])) return true;
        }
        return false;
    }

    /// <summary>Gives back what the game cleared (SV175). Says how many kinds of work, whether the bed, and how many memories: what was read back off them, never what was meant.</summary>
    public (int Work, bool Bed, int Memories) HandBack(Pawn home)
    {
        int work = 0, memories = 0;
        bool bed = false;
        if (Work.Count > 0 && home.Faction == Faction.OfPlayer && home.workSettings != null)
        {
            home.workSettings.EnableAndInitializeIfNotAlreadyInitialized();
            foreach ((WorkTypeDef type, int priority) in Work)
            {
                if (type == null || home.WorkTypeIsDisabled(type)) continue;
                home.workSettings.SetPriority(type, priority);
                if (Priorities(home.workSettings)[type] == priority) work++;
            }
        }
        if (Bed is { Spawned: true } theirs && home.ownership is { } ownership && ownership.OwnedBed != theirs && theirs.AnyUnownedSleepingSlot && !theirs.Medical && theirs.ForPrisoners == home.IsPrisoner)
            bed = ownership.ClaimBedIfNonMedical(theirs);
        int dead = Find.TickManager.TicksGame - DiedAt;
        if (home.needs?.mood?.thoughts.memories is { } mind)
        {
            foreach (Thought_Memory memory in Memories)
            {
                if (memory?.def == null || memory is Thought_MemorySocial && memory.otherPawn == null || mind.Memories.Contains(memory)) continue;
                if (ReturnRule.AgeOnWaking(memory.age, dead, memory.DurationTicks, memory.permanent) is not { } age) continue;
                // One the mind itself brought back is theirs already.
                if (mind.Memories.Exists(has => has.def == memory.def && has.otherPawn == memory.otherPawn)) continue;
                memory.age = age;
                mind.TryGainMemory(memory, memory.otherPawn);
                if (mind.Memories.Contains(memory)) memories++;
            }
        }
        return (work, bed, memories);
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref Person, "PhobosBackPerson", -1);
        Scribe_Values.Look(ref Name, "PhobosBackName", "");
        Scribe_Values.Look(ref DiedAt, "PhobosBackDiedAt");
        Scribe_Values.Look(ref Cause, "PhobosBackCause", "");
        Scribe_Values.Look(ref Standing, "PhobosBackStanding");
        Scribe_Values.Look(ref Group, "PhobosBackGroup", -1);
        Scribe_Values.Look(ref Answer, "PhobosBackAnswer");
        Scribe_Values.Look(ref Asking, "PhobosBackAsking");
        Scribe_Values.Look(ref Asked, "PhobosBackAsked");
        Scribe_Values.Look(ref Copy, "PhobosBackCopy", -1);
        Scribe_Defs.Look(ref Race, "PhobosBackRace");
        Scribe_Defs.Look(ref Kind, "PhobosBackKind");
        Scribe_Values.Look(ref Sex, "PhobosBackSex");
        Scribe_Values.Look(ref Years, "PhobosBackYears");
        Scribe_Defs.Look(ref Xenotype, "PhobosBackXenotype");
        Scribe_Values.Look(ref Objects, "PhobosBackObjects");
        Scribe_Values.Look(ref SameSexOnly, "PhobosBackSameSex");
        Scribe_Values.Look(ref SameXenotypeOnly, "PhobosBackSameXenotype");
        Scribe_Values.Look(ref SameRaceOnly, "PhobosBackSameRace");
        Scribe_Collections.Look(ref Work, "PhobosBackWork", LookMode.Def, LookMode.Value);
        Scribe_References.Look(ref Bed, "PhobosBackBed");
        Scribe_Collections.Look(ref Memories, "PhobosBackMemories", LookMode.Deep);
        Scribe_References.Look(ref Body, "PhobosBackBody");
        Scribe_Values.Look(ref WaitsSince, "PhobosBackWaitsSince", -1);
        Scribe_Values.Look(ref Allowed, "PhobosBackAllowed");
        Scribe_Values.Look(ref BodyLost, "PhobosBackBodyLost");
        Scribe_Values.Look(ref Choice, "PhobosBackChoice");
        Scribe_References.Look(ref Gestator, "PhobosBackGestator");
        Scribe_Values.Look(ref BodyNumber, "PhobosBackBodyNumber", -1);
        Scribe_References.Look(ref Sleeve, "PhobosBackSleeve");
        Scribe_Values.Look(ref Bill, "PhobosBackBill", -1);
        Scribe_Values.Look(ref NotBefore, "PhobosBackNotBefore");
        Scribe_Values.Look(ref LostSince, "PhobosBackLostSince", -1);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        Name ??= "";
        Cause ??= "";
        Work ??= new Dictionary<WorkTypeDef, int>();
        Memories ??= new List<Thought_Memory>();
        Memories.RemoveAll(static memory => memory?.def == null);
    }
}
