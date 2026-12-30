using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Identity;
using Phobos.Framework.Mail;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Somebody who has been at a home of the colony's and may write one day. Saved; the person is the game's own.</summary>
public sealed class MetPerson : IExposable
{
    public Pawn? pawn;
    /// <summary>Who was good to them.</summary>
    public Pawn? helper;
    /// <summary>What was between them: "healed", "freed" or "traded", as their letters' lines ask.</summary>
    public string how = "";
    public long nextAt;
    public int wrote, failed;
    /// <summary>The game was asked to keep them alive, and has to be told when that is over.</summary>
    public bool kept;

    public void ExposeData()
    {
        Scribe_References.Look(ref pawn, "PhobosMetPerson", saveDestroyedThings: Persons.SavesDead(pawn));
        Scribe_References.Look(ref helper, "PhobosMetHelper", saveDestroyedThings: Persons.SavesDead(helper));
        Scribe_Values.Look(ref how, "PhobosMetHow", "");
        Scribe_Values.Look(ref nextAt, "PhobosMetNextAt");
        Scribe_Values.Look(ref wrote, "PhobosMetWrote");
        Scribe_Values.Look(ref failed, "PhobosMetFailed");
        Scribe_Values.Look(ref kept, "PhobosMetKept");
    }
}

/// <summary>
/// People the colony has met (Radio 0.196.0; docs/development/radio-mail.md, ML30): a guest who was tended, a prisoner who was let go, a trader who was traded with. Some weeks later
/// they write, from a town of their own people. <b>It is the same person</b>: the game is asked to keep them, at most <see cref="Most"/> at a time, until they have written.
/// <para>Cost: one look at whoever walks off a home's map, and one at each kept person a game hour.</para>
/// </summary>
public static class PeopleMet
{
    const int Most = 12, MostLetters = 2, MostFailures = 12;
    /// <summary>How long after they have left they write, in days, and how often of those traded with any do [authored].</summary>
    static readonly FloatRange After = new(15f, 55f);
    const float TraderChance = 0.35f;

    static List<MetPerson> people = new();
    static long Now => Find.TickManager.TicksAbs;

    /// <summary>Everybody who is remembered (Radio 0.225.0), for whoever of the colony would like to write to somebody.</summary>
    internal static IReadOnlyList<MetPerson> People => people;

    public static void Clear() => people = new List<MetPerson>();

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref people, "PhobosRadioPeopleMet", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        people ??= new List<MetPerson>();
        people.RemoveAll(static met => met?.pawn == null);
    }

    // ---- They leave ----

    /// <summary>Somebody of another faction's is leaving a map: whether they will remember it, and why.</summary>
    internal static void Leaves(Pawn pawn, bool freed)
    {
        if (pawn is not { Dead: false, Faction: { IsPlayer: false, Hidden: false, temporary: false } } || pawn.MapHeld is not { IsPlayerHome: true } home || !pawn.RaceProps.Humanlike || pawn.DevelopmentalStage.Baby()
            || people.Any(met => met.pawn == pawn) || QuestUtility.IsReservedByQuestOrQuestBeingGenerated(pawn)) return;
        if (freed) Remember(pawn, "freed", Best(home, SkillDefOf.Social));
        else if (pawn.Faction.HostileTo(Faction.OfPlayer)) return;
        else if (pawn.mindState.timesGuestTendedToByPlayer > 0) Remember(pawn, "healed", pawn.needs?.mood?.thoughts?.memories?.GetFirstMemoryOfDef(ThoughtDefOf.RescuedMe)?.otherPawn ?? Best(home, SkillDefOf.Medicine));
        else if (pawn.TraderKind != null && Rand.Chance(TraderChance) && TradedWith(pawn) is { } negotiator) Remember(pawn, "traded", negotiator);
    }

    /// <summary>Who of the colony's has dealt with a trader, by the game's own tales.</summary>
    static Pawn? TradedWith(Pawn trader)
    {
        foreach (Tale tale in Find.TaleManager.AllTalesListForReading)
            if (tale.def == TaleDefOf.TradedWith && tale is Tale_DoublePawn pair && pair.secondPawnData?.pawn == trader) return pair.firstPawnData?.pawn;
        return null;
    }

    /// <summary>Whoever at a home does most of this. [Simplification: the game does not say who a guest's doctor was, or who a prisoner's warden.]</summary>
    static Pawn? Best(Map home, SkillDef skill) => home.mapPawns.FreeColonistsSpawned.Where(pawn => pawn.skills?.GetSkill(skill) is { TotallyDisabled: false }).MaxByWithFallback(pawn => pawn?.skills?.GetSkill(skill).Level ?? 0);

    static void Remember(Pawn pawn, string how, Pawn? helper)
    {
        if (people.Count >= Most)
        {
            // Who has written already, or was only traded with, makes room; with none of them, nobody does.
            if (people.Where(static met => met.wrote > 0 || met.how == "traded").OrderByDescending(static met => met.nextAt).FirstOrDefault() is not { } spare) return;
            Forget(spare);
        }
        people.Add(Met(pawn, how, helper));
        if (Seen.Wants("radio.world-person", pawn, how)) Seen.Note("radio.world-person", pawn, "helped by " + (helper?.LabelShort ?? "nobody"), how);
    }

    static MetPerson Met(Pawn pawn, string how, Pawn? helper) => new()
    {
        pawn = pawn, how = how, helper = helper is { IsColonist: true } ? helper : null, nextAt = Now + (long)(After.RandomInRange * GenDate.TicksPerDay), kept = Find.WorldPawns.ForcefullyKeptPawns.Add(pawn),
    };

    static void Forget(MetPerson met)
    {
        people.Remove(met);
        if (met is { kept: true, pawn: { } pawn }) Find.WorldPawns.ForcefullyKeptPawns.Remove(pawn);
    }

    /// <summary>Somebody lives in another body now: whoever was met is the same person there, and so is whoever was good to them.</summary>
    internal static void Follow(PersonMove move)
    {
        foreach (MetPerson met in people.ToList())
        {
            met.helper = Persons.After(move, met.helper);
            if (Persons.After(move, met.pawn) is not { } now)
            {
                Forget(met);
                continue;
            }
            if (now == met.pawn) continue;
            if (met is { kept: true, pawn: { } before })
            {
                Find.WorldPawns.ForcefullyKeptPawns.Remove(before);
                met.kept = Find.WorldPawns.ForcefullyKeptPawns.Add(now);
            }
            met.pawn = now;
        }
    }

    // ---- They write ----

    internal static void Hourly(Map home)
    {
        for (int i = people.Count - 1; i >= 0; i--)
        {
            MetPerson met = people[i];
            // Kept, they are nobody's to write to for now, and nobody is forgotten.
            if (met.pawn is { } body && Persons.Outlives(body)) continue;
            // Dead, come back, carried off or changed sides: whatever happened, they are no longer somebody out there who remembers.
            if (met.pawn is not { Dead: false, Destroyed: false, Faction: { IsPlayer: false, defeated: false } faction } pawn || PawnUtility.IsKidnappedPawn(pawn))
            {
                Forget(met);
                continue;
            }
            if (Now < met.nextAt || pawn.Spawned) continue;
            // Whoever would write waits for room, and has not failed to (Radio 0.582.0, RW28).
            if (!MailBudget.Room(home.Parent)) return;
            if (!FactionDoctors.Talks(faction) || !Writes(met, home, faction))
            {
                met.nextAt = Now + GenDate.TicksPerDay;
                if (++met.failed >= MostFailures) Forget(met);
                continue;
            }
            met.wrote++;
            met.nextAt = Now + (long)(After.RandomInRange * GenDate.TicksPerDay);
            // One letter an hour is enough.
            return;
        }
    }

    static bool Writes(MetPerson met, Map home, Faction faction)
    {
        List<WorldLetterDef> defs = DefDatabase<WorldLetterDef>.AllDefsListForReading.Where(static def => def.from == WorldWriter.Met && def.weight > 0f && def.Worker is not WorldLetterKin).ToList();
        while (defs.Count > 0)
        {
            WorldLetterDef def = defs.RandomElementByWeight(static def => def.weight);
            defs.Remove(def);
            if (WorldPost.WriteOf(def, home, faction, "", met, null)) return true;
        }
        return false;
    }

    /// <summary>What somebody wrote about is over: who has written as often as they will is let go.</summary>
    internal static void Over(WorldAffair affair)
    {
        if (affair.pawn is { } pawn && people.Find(met => met.pawn == pawn) is { } known && (known.wrote >= MostLetters || pawn.Faction is { IsPlayer: true })) Forget(known);
    }

    // ---- Testing ----

    /// <summary>For testing: somebody of a town's who might have been here, and never was: one of the game's own people, made if there is none.</summary>
    internal static MetPerson? Sample(Map home, Settlement town)
    {
        if (town.Faction is not { def.humanlikeFaction: true } faction) return null;
        Pawn? pawn = Find.WorldPawns.AllPawnsAlive.Where(pawn => pawn.Faction == faction && pawn.RaceProps.Humanlike && pawn.DevelopmentalStage.Adult() && !PawnUtility.IsFactionLeader(pawn) && !QuestUtility.IsReservedByQuestOrQuestBeingGenerated(pawn)).RandomElementWithFallback();
        if (pawn == null)
        {
            pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(faction.RandomPawnKind(), faction));
            Find.WorldPawns.PassToWorld(pawn);
        }
        if (people.Find(met => met.pawn == pawn) is { } known) return known;
        MetPerson met = Met(pawn, new[] { "healed", "freed", "traded" }.RandomElement(), Best(home, SkillDefOf.Medicine));
        met.wrote = MostLetters;
        people.Add(met);
        return met;
    }

    /// <summary>For testing: everybody who is remembered writes as soon as they can. How many there are.</summary>
    internal static int AllDue()
    {
        foreach (MetPerson met in people) met.nextAt = Now;
        return people.Count;
    }
}

/// <summary>
/// Notes who walks off a home's map and was tended, let go or traded with. The game calls this once for everybody of another faction's who leaves, and forgets straight after how often they
/// were tended: so this reads before it, and changes nothing.
/// </summary>
[HarmonyPatch(typeof(Faction), nameof(Faction.Notify_MemberExitedMap), new[] { typeof(Pawn), typeof(bool) })]
public static class PeopleMetPatch
{
    public static void Prefix(Pawn member, bool freed) => PeopleMet.Leaves(member, freed);
}

/// <summary>A town the colony writes with, as it was last seen: what is left of it when it is no more. Saved.</summary>
public sealed class PenTown : IExposable
{
    public Settlement? town;
    public string key = "", name = "?", faction = "?", writer = "?";
    public PlanetTile tile = PlanetTile.Invalid;
    public FactionDef? stamp;
    public Color colour = Color.grey;
    /// <summary>When it was seen to be gone; 0 while it stands.</summary>
    public long goneAt;

    public void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving && town is { Destroyed: true }) town = null;
        Scribe_References.Look(ref town, "PhobosPenTown");
        Scribe_Values.Look(ref key, "PhobosPenKey", "");
        Scribe_Values.Look(ref name, "PhobosPenName", "?");
        Scribe_Values.Look(ref faction, "PhobosPenFaction", "?");
        Scribe_Values.Look(ref writer, "PhobosPenWriter", "?");
        Scribe_Values.Look(ref tile, "PhobosPenTile", PlanetTile.Invalid);
        Scribe_Defs.Look(ref stamp, "PhobosPenStamp");
        Scribe_Values.Look(ref colour, "PhobosPenColour", Color.grey);
        Scribe_Values.Look(ref goneAt, "PhobosPenGoneAt");
    }
}

/// <summary>
/// The last letter (Radio 0.196.0; docs/development/radio-mail.md, ML35): a town the colony has written with is wiped out, and one more letter comes, written before, which somebody had carried to the next town.
/// <para>Cost: once a game hour a look at each such town, and once a day one walk over the settlements to find them.</para>
/// </summary>
public static class LastLetters
{
    const int MostTowns = 40, GiveUpDays = 12;

    static List<PenTown> towns = new();
    static int readTick = -99999;
    static long Now => Find.TickManager.TicksAbs;

    /// <summary>The towns whose people write to the colony.</summary>
    internal static IEnumerable<Settlement?> WrittenWith => towns.Select(static pen => pen.town);

    public static void Clear()
    {
        towns = new List<PenTown>();
        readTick = -99999;
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref towns, "PhobosRadioPenTowns", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) towns = towns?.Where(static town => town != null).ToList() ?? new List<PenTown>();
    }

    internal static void Hourly(Map home)
    {
        for (int i = towns.Count - 1; i >= 0; i--)
        {
            PenTown pen = towns[i];
            if (pen.goneAt == 0)
            {
                if (pen.town is { Destroyed: false, Faction: { } faction })
                {
                    // Whoever is at war with the colony has nothing more to write to it; an answer makes them friends again, and the next day finds them.
                    if (faction.HostileTo(Faction.OfPlayer)) towns.RemoveAt(i);
                    continue;
                }
                pen.goneAt = Now;
                continue;
            }
            if (Now - pen.goneAt < GenDate.TicksPerDay) continue;
            if (MailBudget.Room(home.Parent) && WorldPost.WriteOf(WorldDefOf.PhobosRadio_LastLetter, home, null, "", null, pen) || Now - pen.goneAt > GiveUpDays * GenDate.TicksPerDay) towns.RemoveAt(i);
        }
        int now = Find.TickManager.TicksGame;
        if (now - readTick < GenDate.TicksPerDay && now >= readTick) return;
        readTick = now;
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (towns.Count < MostTowns && town.Faction is { IsPlayer: false } && MailPlaces.Passes(town) && PhobosMail.SenderOf(PhobosMail.KeyOf(town)) is { known: true, blocked: false } && !towns.Any(pen => pen.town == town))
                towns.Add(For(town));
    }

    static PenTown For(Settlement town) => new()
    {
        town = town, key = PhobosMail.KeyOf(town), name = town.Label, faction = town.Faction.Name, writer = JointResearchers.Of(town).Name, tile = town.Tile, stamp = town.Faction.def, colour = town.Faction.Color,
    };

    /// <summary>Its letter's matter is the town that is gone, and not the one that hands it in.</summary>
    internal static void Tell(WorldAffair affair, PenTown gone)
    {
        (affair.writer, affair.sender) = (gone.writer, gone.key);
        (affair.say["town"], affair.say["faction"]) = (gone.name, gone.faction);
        // Written some hours before the end.
        affair.day = (gone.goneAt > 0 ? gone.goneAt : Now) - Rand.Range(3, 14) * GenDate.TicksPerHour;
        affair.gone = gone;
    }

    internal static void Dress(WorldAffair affair, PhobosMessage message)
    {
        if (affair.gone is not { } gone) return;
        (message.place, message.from) = (null, gone.name);
        message.fromWhere = gone.faction;
        (message.stamp, message.stampColour, message.signed) = (gone.stamp, gone.colour, gone.writer);
        message.marks.Add(new MailPostmark(gone.name.CapitalizeFirst(), gone.tile, affair.day));
    }

    /// <summary>For testing: as if a town that still stands were gone.</summary>
    internal static PenTown? Sample(Settlement? town) => town == null ? null : For(town);
}
