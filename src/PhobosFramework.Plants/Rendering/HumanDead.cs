using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Plants;

[DefOf]
public static class HumanDeadDefOf
{
    public static ThoughtDef PhobosFramework_SawDeadUsed = null!, PhobosFramework_LoadedDead = null!, PhobosFramework_KnewDeadUsed = null!;
    public static HistoryEventDef PhobosFramework_DeadUsed = null!;
    public static JobDef PhobosFramework_LoadTheDead = null!;

    static HumanDeadDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(HumanDeadDefOf));
}

/// <summary>
/// A works that takes the human dead (Framework 0.1072.0). The bone works was the first; the fermenter is the second, and follows the same rules to the letter. The bill's tick,
/// the order on one body and the job that carries it all go by this, so the rules are written once and no works of ours keeps a copy of them.
/// </summary>
public interface IPhobosTakesTheDead
{
    /// <summary>The building itself.</summary>
    ThingWithComps Parent { get; }

    /// <summary>Whether it has room for another now.</summary>
    bool AllowsBills { get; }

    /// <summary>The body goes in, and is gone.</summary>
    void LoadBody(Pawn loader, Corpse corpse);
}

/// <summary>A recipe that loads the human dead into such a works: the bill's extra tick is given to every recipe whose worker is one of these.</summary>
public interface IPhobosDeadRecipe
{
}

/// <summary>A dead person about to go into a bone works: read while the body is still there, since the game may let go of them once it is gone.</summary>
public sealed class DeadPerson
{
    public readonly string Name;
    public readonly Faction? Side;
    readonly HashSet<Pawn> knew;

    public DeadPerson(Pawn dead, Map map)
    {
        Name = dead.LabelShort;
        Side = dead.Faction;
        knew = map.mapPawns.AllPawnsSpawned.Where(one => one != dead && one.RaceProps.Humanlike && one.relations != null
            && DeadUseRule.Knew(one.GetMostImportantRelation(dead) != null, one.relations.OpinionOf(dead))).ToHashSet();
    }

    public bool KnownBy(Pawn pawn) => knew.Contains(pawn);
}

/// <summary>
/// The human dead in a bone works (Framework 0.1047.0; docs/development/machines-and-chemistry/works-grim-side.md, HM481 to HM484): whose they were, who saw them go in, what
/// each made of it, and who carried it home. No dice: a side learns of it when somebody who saw it has left the map alive and free. A witness who dies, or joins the colony,
/// tells nobody. The meal bears no mark.
/// <para>Saved in the part store's record, so a save never names this class. Cost: nothing until somebody of another side has seen it; then a look at those few once an hour.</para>
/// </summary>
public static class HumanDead
{
    const string Key = "PhobosFramework.HumanDead";

    static PartRecord? Record => GameComponent_PhobosPartStore.Record(Key);

    /// <summary>Whether a bone works may take them at all: the setting.</summary>
    public static bool Allowed => FrameworkMod.Settings.boneWorksTakesHumanDead;

    internal static void Register() => GameComponent_PhobosPartStore.Every(GenDate.TicksPerHour, "Those who saw the dead used", Hour);

    public static bool IsPerson(Corpse corpse) => corpse is not UnnaturalCorpse && corpse.InnerPawn is { RaceProps.Humanlike: true };

    public static DeadSide SideOf(Pawn dead) => DeadUseRule.Side(dead.Faction is { IsPlayer: true }, dead.HostFaction is { IsPlayer: true } && !dead.IsPrisoner, dead.Faction != null,
        dead.Faction is { IsPlayer: false } side && side.HostileTo(Faction.OfPlayer));

    /// <summary>They went in: everybody who saw it feels it, and those of other sides will carry it home.</summary>
    public static void WentIn(Pawn loader, Thing works, DeadPerson dead)
    {
        int saw = 0, knew = 0, others = 0;
        Room? room = loader.GetRoom();
        if (room is { PsychologicallyOutdoors: true }) room = null;
        foreach (Pawn pawn in works.Map.mapPawns.AllPawnsSpawned.ToList())
        {
            if (!pawn.RaceProps.Humanlike || pawn.Dead) continue;
            bool loads = pawn == loader, near = room != null && pawn.GetRoom() == room;
            float cells = pawn.Position.DistanceTo(works.Position);
            if (!loads && !DeadUseRule.Sees(pawn.Awake() && !pawn.Downed, pawn.health.capacities.CapableOf(PawnCapacityDefOf.Sight), near, cells,
                cells <= DeadUseRule.SightCells && GenSight.LineOfSight(pawn.Position, loader.Position, works.Map))) continue;
            bool known = dead.KnownBy(pawn);
            saw++;
            if (known) knew++;
            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(DeadUseRule.Felt(loads, known) switch
            {
                DeadUseFelt.Knew => HumanDeadDefOf.PhobosFramework_KnewDeadUsed,
                DeadUseFelt.Loaded => HumanDeadDefOf.PhobosFramework_LoadedDead,
                _ => HumanDeadDefOf.PhobosFramework_SawDeadUsed,
            });
            if (pawn.Faction is not { IsPlayer: false }) continue;
            others++;
            Remember(pawn, dead.Side);
        }
        if (Seen.Wants("chemistry.human-dead", works, others > 0 ? "seen by others" : "seen"))
            Seen.Note("chemistry.human-dead", works, dead.Name, others > 0 ? "seen by others" : "seen",
                new KeyValuePair<string, double>[] { new("saw", saw), new("knew", knew), new("others", others) });
    }

    // Three lists side by side: who saw it, whose dead (a faction's number, or -1), and nothing more is needed.
    static void Remember(Pawn witness, Faction? dead)
    {
        if (Record is not { } record) return;
        List<int> who = record.Ints("witness"), whose = record.Ints("dead");
        int side = dead?.loadID ?? -1, person = Persons.Of(witness);
        for (int i = 0; i < who.Count; i++)
            if (who[i] == person && whose[i] == side) return;
        who.Add(person);
        whose.Add(side);
    }

    static void Hour()
    {
        if (Record is not { } record || record.Ints("witness") is not { Count: > 0 } who) return;
        List<int> whose = record.Ints("dead");
        List<Pawn> alive = PawnsFinder.AllMapsWorldAndTemporary_Alive.Where(pawn => who.Contains(Persons.Of(pawn))).ToList();
        for (int i = who.Count - 1; i >= 0; i--)
        {
            // Dead, or one of ours now: it is told to nobody.
            Pawn? witness = Persons.Among(alive, who[i]);
            bool there = witness != null;
            // No body for now, and the mind kept somewhere: they may yet tell.
            if (!there && Persons.Kept(who[i])) continue;
            if (there && witness!.Faction is { IsPlayer: false } && !(witness.IsWorldPawn() && !witness.IsPrisoner && !witness.IsCaravanMember())) continue;
            if (there && witness!.Faction is { IsPlayer: false } side) Tell(record, witness, side, whose[i]);
            else if (Seen.Wants("chemistry.human-dead", null, "untold")) Seen.Note("chemistry.human-dead", null, there ? witness!.LabelShort : "somebody", "untold");
            who.RemoveAt(i);
            whose.RemoveAt(i);
        }
    }

    static void Tell(PartRecord record, Pawn witness, Faction side, int whose)
    {
        List<int> told = record.Ints("told"), about = record.Ints("about"), when = record.Ints("when");
        int now = Find.TickManager.TicksGame;
        for (int i = told.Count - 1; i >= 0; i--)
        {
            if (now - when[i] <= DeadUseRule.ToldForDays * GenDate.TicksPerDay) continue;
            told.RemoveAt(i);
            about.RemoveAt(i);
            when.RemoveAt(i);
        }
        for (int i = 0; i < told.Count; i++)
            if (told[i] == side.loadID && about[i] == whose) return;
        told.Add(side.loadID);
        about.Add(whose);
        when.Add(now);
        if (side.defeated || !side.def.humanlikeFaction) return;

        Faction? dead = Find.FactionManager.AllFactions.FirstOrDefault(one => one.loadID == whose);
        bool own = dead == side;
        if (!side.HostileTo(Faction.OfPlayer))
            side.TryAffectGoodwillWith(Faction.OfPlayer, DeadUseRule.Goodwill(own), canSendMessage: true, canSendHostilityLetter: true, HumanDeadDefOf.PhobosFramework_DeadUsed);
        NamedArgument who = witness.LabelShort.Named("WITNESS"), them = side.NameColored.Named("FACTION");
        Find.LetterStack.ReceiveLetter("PhobosHumanDead_WordTitle".Translate(),
            (own ? "PhobosHumanDead_WordOwn" : "PhobosHumanDead_WordOther").Translate(who, them), LetterDefOf.NegativeEvent, LookTargets.Invalid, side);
        DeadUse.Tell(new DeadUseWord(side, dead, witness.LabelShort, own));
        if (Seen.Wants("chemistry.human-dead", null, own ? "told of their own" : "told"))
            Seen.Note("chemistry.human-dead", null, witness.LabelShort + ", " + side.Name, own ? "told of their own" : "told");
    }
}
