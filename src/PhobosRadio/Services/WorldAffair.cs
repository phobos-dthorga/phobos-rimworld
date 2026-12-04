using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Something the world has written to the colony about (Radio 0.196.0; docs/development/radio-mail.md, slice 5), until it is over: who wrote, what for, what was answered, and
/// what is still to come of it. Saved.
/// </summary>
public sealed class WorldAffair : IExposable
{
    public int id;
    public WorldLetterDef? def;
    public MapParent? home;
    /// <summary>Where it is written, and where the colony's answer goes; for a stranger, the town that took their letter in.</summary>
    public Settlement? town;
    public string townName = "?";
    /// <summary>Another town it is about.</summary>
    public Settlement? other;
    /// <summary>Who wrote, when it is one of the game's people; and whoever of the colony's it is to or about.</summary>
    public Pawn? pawn, dear;
    public string writer = "?";
    /// <summary>Whose letters these are in the mail.</summary>
    public string sender = "";
    /// <summary>What its words know of it, by the name they know it by.</summary>
    public Dictionary<string, string> say = new();
    /// <summary>What it is about, where one kind has several things to write of; and how it ended, "" until it has.</summary>
    public string topic = "", outcome = "";
    public ThingDef? thing;
    public int count, silver, paid;
    /// <summary>Whether it is all true. Settled when it is written, and told to nobody.</summary>
    public bool honest;
    /// <summary>Where it asks somebody to be (Radio 0.197.0).</summary>
    public PlanetTile tile = PlanetTile.Invalid;
    /// <summary>Who really wrote it, for a false one, and what is wrong with it besides its postmark: stamp, signature, season or seal.</summary>
    public Faction? forger;
    public string clue = "";
    /// <summary>Somebody here has looked at it closely; the colony knows it for a false one; it has been told that its caravan is there.</summary>
    public bool looked, seen, told;
    /// <summary>It is for testing, and goes on whatever the settings say.</summary>
    public bool forced;
    /// <summary>Whether the town it claims to be from has been asked.</summary>
    public MeetingAsked asked;
    /// <summary>How many letters of it there have been: only the last can be answered.</summary>
    public int letters;
    /// <summary>Whether its last letter has come; until then nobody here knows of it.</summary>
    public bool came;
    /// <summary>What was answered, while the answer is under way and after; "" for nothing yet.</summary>
    public string answer = "";
    /// <summary>Whether the answer is there.</summary>
    public bool answerSent;
    /// <summary>When its last letter was written; when something comes of it; how long an answer is waited for (0 for not at all); and a day it names.</summary>
    public long wroteAt, dueAt, until, day;

    /// <summary>The town that is no more, while its last letter is being written: never saved, as there is only the one.</summary>
    internal PenTown? gone;

    public Map? HomeMap => home is { HasMap: true } && home.Map.IsPlayerHome ? home.Map : null;
    /// <summary>Whether the player can still answer.</summary>
    public bool Open => came && answer.Length == 0 && def!.Worker.Asks(this);

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosAffairId");
        Scribe_Defs.Look(ref def, "PhobosAffairKind");
        Scribe_References.Look(ref home, "PhobosAffairHome");
        Scribe_References.Look(ref town, "PhobosAffairTown");
        Scribe_Values.Look(ref townName, "PhobosAffairTownName", "?");
        Scribe_References.Look(ref other, "PhobosAffairOther");
        Scribe_References.Look(ref pawn, "PhobosAffairPawn");
        Scribe_References.Look(ref dear, "PhobosAffairDear");
        Scribe_Values.Look(ref writer, "PhobosAffairWriter", "?");
        Scribe_Values.Look(ref sender, "PhobosAffairSender", "");
        Scribe_Collections.Look(ref say, "PhobosAffairSays", LookMode.Value, LookMode.Value);
        Scribe_Values.Look(ref topic, "PhobosAffairTopic", "");
        Scribe_Values.Look(ref outcome, "PhobosAffairOutcome", "");
        Scribe_Defs.Look(ref thing, "PhobosAffairThing");
        Scribe_Values.Look(ref count, "PhobosAffairCount");
        Scribe_Values.Look(ref silver, "PhobosAffairSilver");
        Scribe_Values.Look(ref paid, "PhobosAffairPaid");
        Scribe_Values.Look(ref honest, "PhobosAffairHonest");
        Scribe_Values.Look(ref letters, "PhobosAffairLetters");
        Scribe_Values.Look(ref came, "PhobosAffairCame");
        Scribe_Values.Look(ref answer, "PhobosAffairAnswer", "");
        Scribe_Values.Look(ref answerSent, "PhobosAffairAnswerSent");
        Scribe_Values.Look(ref wroteAt, "PhobosAffairWroteAt");
        Scribe_Values.Look(ref dueAt, "PhobosAffairDueAt");
        Scribe_Values.Look(ref until, "PhobosAffairUntil");
        Scribe_Values.Look(ref day, "PhobosAffairDay");
        Scribe_Values.Look(ref tile, "PhobosAffairTile", PlanetTile.Invalid);
        Scribe_References.Look(ref forger, "PhobosAffairForger");
        Scribe_Values.Look(ref clue, "PhobosAffairClue", "");
        Scribe_Values.Look(ref looked, "PhobosAffairLooked");
        Scribe_Values.Look(ref seen, "PhobosAffairSeenThrough");
        Scribe_Values.Look(ref told, "PhobosAffairToldHere");
        Scribe_Values.Look(ref forced, "PhobosAffairForced");
        Scribe_Values.Look(ref asked, "PhobosAffairAsked");
        say ??= new Dictionary<string, string>();
    }
}

/// <summary>Something that has happened, which somebody will write about in a day or two. Saved.</summary>
public sealed class WorldOccasion : IExposable
{
    public WorldLetterDef? def;
    public MapParent? home;
    public Faction? faction;
    public string word = "";
    public long at;

    public void ExposeData()
    {
        Scribe_Defs.Look(ref def, "PhobosOccasionKind");
        Scribe_References.Look(ref home, "PhobosOccasionHome");
        Scribe_References.Look(ref faction, "PhobosOccasionFaction");
        Scribe_Values.Look(ref word, "PhobosOccasionWord", "");
        Scribe_Values.Look(ref at, "PhobosOccasionAt");
    }
}
