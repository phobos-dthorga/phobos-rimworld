using System.Collections.Generic;
using Phobos.Framework.Identity;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Settling;

/// <summary>One memory waiting for its person to come out of a closed room: what, about whom, and when it happened.</summary>
public sealed class PhobosHeldMemory : IExposable
{
    public Pawn? pawn;
    public ThoughtDef? def;
    public Pawn? other;
    public int happenedAt;
    int person = PersonTable.Nobody;

    /// <summary>Whose it is, by number, whichever body they are in.</summary>
    public int Person => Persons.NumberOf(pawn, person);

    internal void Hold(Pawn whom) => (pawn, person) = (Persons.Home(whom), Persons.Of(whom));

    /// <summary>Somebody lives in another body from now on. Whoever was displaced waits with no body, and the one in their old one is not told in their place.</summary>
    internal void Follow(PersonMove move)
    {
        int number = Person;
        if (number >= 0 && number == move.Displaced) (pawn, person) = (null, number);
        if (number == move.Person) (pawn, person) = (move.To, number);
        if (other != null && other == move.From) other = move.To;
    }

    public void ExposeData()
    {
        Scribe_References.Look(ref pawn, "PhobosCrew_Pawn");
        Persons.LookNumber(ref person, pawn, "PhobosCrew_Person");
        Scribe_Defs.Look(ref def, "PhobosCrew_Thought");
        Scribe_References.Look(ref other, "PhobosCrew_Other");
        Scribe_Values.Look(ref happenedAt, "PhobosCrew_HappenedAt");
    }
}

/// <summary>
/// Memories with dates (Framework 0.835.0; PE24 of docs/development/strategic-submarine-people.md, slice sub-pe-s3). Someone held in a closed room
/// does not tick, so a memory given to them there would wait in their mind unaged. Anything of ours that gives a memory calls
/// <see cref="Give"/>: to someone on a map or off one it is given now, as the game would; to someone held it is kept here with the hour it
/// happened, and given at opening with that age, so one whose days are past is not given and one half-spent has half its days left
/// (<see cref="SettlingLineRule.MemoryAgeHours"/>). Saved: the list, each with the person by reference. Cost: nothing until a memory comes.
/// </summary>
public class GameComponent_PhobosHeldMemories : GameComponent
{
    List<PhobosHeldMemory> waiting = new();

    public GameComponent_PhobosHeldMemories(Game game)
    {
    }

    public static GameComponent_PhobosHeldMemories? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosHeldMemories>();

    /// <summary>How many memories wait now, for a dev line.</summary>
    public int Count => waiting.Count;

    internal void Hold(Pawn pawn, ThoughtDef def, Pawn? other, int at)
    {
        var held = new PhobosHeldMemory { def = def, other = other, happenedAt = at };
        held.Hold(pawn);
        waiting.Add(held);
    }

    /// <summary>Gives a person the memories held for them, each with its real age; those past their days are dropped. The number given.</summary>
    internal int GiveHeld(Pawn pawn, int now)
    {
        int given = 0;
        for (int i = waiting.Count - 1; i >= 0; i--)
        {
            PhobosHeldMemory held = waiting[i];
            if (!Persons.Is(pawn, held.Person)) continue;
            waiting.RemoveAt(i);
            if (held.def == null) continue;
            double age = SettlingLineRule.MemoryAgeHours(held.happenedAt / (double)ElapsedRule.TicksPerHour, now / (double)ElapsedRule.TicksPerHour,
                held.def.durationDays);
            if (age < 0) continue;
            if (HeldMemories.GainNow(pawn, held.def, held.other, (int)(age * ElapsedRule.TicksPerHour))) given++;
        }
        return given;
    }

    /// <summary>Somebody lives in another body from now on: what they have yet to be told of is told there (SV89).</summary>
    internal void Follow(PersonMove move)
    {
        foreach (PhobosHeldMemory held in waiting) held.Follow(move);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref waiting, "PhobosCrew_HeldMemories", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        waiting ??= new List<PhobosHeldMemory>();
        // A person gone from the game (dead and discarded, their mod removed) takes their waiting memories with them.
        waiting.RemoveAll(static held => held?.def == null || held.pawn == null && held.Person < 0);
    }
}

/// <summary>The one door for a memory of ours (PE24): now for anyone who ticks, kept with its date for anyone held in a closed room.</summary>
public static class HeldMemories
{
    /// <summary>Whether this person is held in a closed room now, and so does not tick.</summary>
    public static bool Held(Pawn pawn) => pawn.ParentHolder is IPhobosHeldRoom { Closed: true };

    /// <summary>Gives a memory now, or keeps it for the person's room opening. False when the person has no mind for it.</summary>
    public static bool Give(Pawn pawn, ThoughtDef def, Pawn? other = null)
    {
        if (pawn.Dead || pawn.needs?.mood == null) return false;
        if (Held(pawn) && GameComponent_PhobosHeldMemories.Current is { } store)
        {
            store.Hold(pawn, def, other, GameNow.Ticks());
            return true;
        }
        return GainNow(pawn, def, other, 0);
    }

    internal static bool GainNow(Pawn pawn, ThoughtDef def, Pawn? other, int ageTicks)
    {
        if (pawn.needs?.mood?.thoughts?.memories is not { } memories) return false;
        if (ThoughtMaker.MakeThought(def) is not Thought_Memory memory) return false;
        memory.age = ageTicks;
        memories.TryGainMemory(memory, other);
        return true;
    }
}
