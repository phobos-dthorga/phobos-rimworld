using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Health;
using Phobos.Framework.Identity;
using Phobos.Framework.Persistence;
using Verse;

namespace Phobos.Framework.AlteredCarbon;

/// <summary>
/// Says whose mind is kept though no body of theirs lives (Framework 0.1065.0, SV88): in a stack that is somewhere in the game, or still in the neck of a body that
/// lies dead and whole enough to give it up.
/// <para>Cost: asked as somebody dies, and once a game hour for whoever is waited for. The list is made again when a stack was made, moved into somebody or lost, and
/// never more than once in 250 ticks otherwise.</para>
/// </summary>
sealed class StackAnswerer : IPersonAnswerer
{
    const int KeptFor = 250;

    static readonly Dictionary<int, Thing> inStacks = new();
    static readonly List<(int Person, Pawn Body, bool Archotech)> inTheDead = new();
    static readonly PerGame perGame = new(Stale);
    static int madeAt = -1;

    /// <summary>Something happened to a stack: the list is made again when it is next asked.</summary>
    internal static void Stale() => madeAt = -1;

    public bool Holds(int person, Pawn? leaving = null)
    {
        Make();
        if (inStacks.ContainsKey(person)) return true;
        foreach ((int dead, Pawn body, bool archotech) in inTheDead)
            // An archotech stack comes out by itself as the body goes; any other is lost with it.
            if (dead == person && (archotech || body != leaving) && body.Corpse is { Destroyed: false }) return true;
        return false;
    }

    public Thing? StackOf(int person)
    {
        Make();
        if (inStacks.TryGetValue(person, out Thing? stack)) return stack.Destroyed ? null : stack;
        foreach ((int dead, Pawn body, bool _) in inTheDead)
            if (dead == person && body.Corpse is { Destroyed: false } corpse) return corpse;
        return null;
    }

    public int? CopyOf(int person)
    {
        Make();
        if (Duplicates.SetKept(person) is not { } set) return null;
        foreach ((int other, Thing stack) in inStacks)
            if (other != person && !stack.Destroyed && Duplicates.SetKept(other) == set) return other;
        return null;
    }

    static void Make()
    {
        perGame.Check();
        int now = Find.TickManager.TicksGame;
        if (madeAt >= 0 && now - madeAt < KeptFor) return;
        madeAt = now;
        inStacks.Clear();
        inTheDead.Clear();
        foreach (Thing stack in Minds.Stacks())
            if (Theirs.MindIn(stack) is { } mind && Theirs.Says(mind)) inStacks[Minds.Of(mind).Person] = stack;
        foreach (Pawn body in Theirs.BodiesWithStacks)
            if (body is { Dead: true, Corpse.Destroyed: false } && !Persons.LeftBehind(body) && NeuralStacks.In(body) is { } stack && NeuralStacks.Sound(stack))
                inTheDead.Add((Persons.SettledOf(body), body, stack.def.defName == "AC_ArchotechStack"));
        if (inStacks.Count == 0 && inTheDead.Count == 0) return;
        var kept = new HashSet<int>(inStacks.Keys.Concat(inTheDead.Select(static each => each.Person)));
        Persons.WithoutTheLiving(kept);
        foreach (int living in inStacks.Keys.Where(person => !kept.Contains(person)).ToList()) inStacks.Remove(living);
        inTheDead.RemoveAll(each => !kept.Contains(each.Person));
        // Making it may have marked a mind, which says the list is stale.
        madeAt = now;
    }

    public void Loaded()
    {
        Stale();
        foreach (Pawn sleeve in Theirs.EmptySleeves.Where(static each => each != null).ToList()) Persons.Leave(sleeve);
        var far = new HashSet<int>();
        foreach (Pawn body in RimWorld.PawnsFinder.AllMapsWorldAndTemporary_Alive.ToList())
            if (Theirs.CastInto(body) is { } cast)
            {
                MarkOldCast(body, cast);
                SayCast(body, cast);
                far.Add(body.thingIDNumber);
            }
        Persons.OnlyBorrowed(far);
    }

    /// <summary>A cast begun before this part was there: its two minds name the far body by now, so they are marked from what is still known of each.</summary>
    static void MarkOldCast(Pawn far, Hediff cast)
    {
        int own = Persons.SettledOf(far);
        if (Theirs.SetAside(cast) is { } setAside && Minds.Known(setAside) == null) Minds.Put(setAside, new Mark(own, Persons.TextOf(own, far)));
        if (Theirs.WasSleeve(cast)) Persons.Leave(far);
        if (Theirs.CastFromNeck(cast) is { pawn: { } caster } neck && Theirs.MindIn(neck) is { } mind && Minds.Known(mind) == null)
            Minds.Put(mind, new Mark(Persons.SettledOf(caster), Persons.TextOf(Persons.SettledOf(caster), caster)));
    }

    /// <summary>Somebody is awake in this far body, and where they live.</summary>
    internal static void SayCast(Pawn far, Hediff cast)
    {
        if (Theirs.CastFromNeck(cast) is { pawn: { } caster })
        {
            int person = Persons.SettledOf(caster);
            Persons.Borrow(far, person, Persons.TextOf(person, caster), caster);
        }
        else if (Theirs.CastFromStack(cast) is { } stack && Theirs.MindIn(stack) is { } mind)
        {
            Mark who = MarkOfCaster(mind, stack);
            Persons.Borrow(far, who.Person, who.Text, null);
        }
    }

    static Mark MarkOfCaster(object mind, Thing stack)
    {
        if (Minds.Known(mind) is { } mark) return mark;
        int body = Theirs.TakenFrom(stack);
        // Their list does not name a copy's stack, and nor does the mind any more: a person of their own, of whoever it is a copy of we cannot say.
        return body > 0 ? Minds.Put(mind, new Mark(Persons.PersonOfBody(body), Persons.TextOfBody(body, (Theirs.Race(mind)?.defName ?? "Human") + body))) : Minds.Of(mind);
    }
}
