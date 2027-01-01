using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Phobos.Framework.Identity;
using Phobos.Framework.Persistence;
using Verse;

namespace Phobos.Framework.AlteredCarbon;

/// <summary>Who a mind is, kept beside Altered Carbon's own record of it and saved with it (SV85): our number for the person, and their text in the saves.</summary>
sealed class Mark
{
    internal int Person = -1;
    internal string Text = "";

    internal Mark() { }

    internal Mark(int person, string text)
    {
        Person = person;
        Text = text;
    }
}

/// <summary>
/// Which person each mind is, and the list of stacks we have met (Framework 0.1065.0; docs/development/other-mods/altered-carbon-plans.md, SV85, SV87 and SV91). A mark is
/// put on a mind when it is read off a body, copied or saved.
/// <para>Cost: one look in a table as a mind is read, which is every 30 ticks for somebody who is cast, and nothing otherwise.</para>
/// </summary>
static class Minds
{
    static readonly ConditionalWeakTable<object, Mark> marks = new();
    static readonly List<System.WeakReference<Thing>> stacks = new();
    static readonly ConditionalWeakTable<Thing, object> known = new();
    static readonly PerGame perGame = new(static () =>
    {
        stacks.Clear();
        known.Clear();
    });

    /// <summary>A stack with a mind in it, met for the first time in this game.</summary>
    internal static void Met(Thing? stack)
    {
        if (stack == null) return;
        perGame.Check();
        if (known.TryGetValue(stack, out _)) return;
        known.Add(stack, new object());
        stacks.Add(new System.WeakReference<Thing>(stack));
        StackAnswerer.Stale();
    }

    /// <summary>Every stack met that still is somewhere.</summary>
    internal static IEnumerable<Thing> Stacks()
    {
        perGame.Check();
        stacks.RemoveAll(static each => !each.TryGetTarget(out Thing? gone) || gone.Destroyed);
        foreach (System.WeakReference<Thing> each in stacks.ToArray())
            if (each.TryGetTarget(out Thing? stack) && (stack.Spawned || stack.ParentHolder != null)) yield return stack;
    }

    internal static Mark? Known(object mind) => marks.TryGetValue(mind, out Mark? mark) ? mark : null;

    internal static Mark Put(object mind, Mark mark)
    {
        marks.AddOrUpdate(mind, mark);
        StackAnswerer.Stale();
        return mark;
    }

    /// <summary>
    /// Who this mind is. One with no mark is from before this part: it is whoever is in the body it is in, else whoever its last body was (SV91), and a copy that is
    /// in no body is a person of their own from now on (SV87).
    /// </summary>
    internal static Mark Of(object mind)
    {
        if (Known(mind) is { } mark) return mark;
        if (Theirs.HostPawn(mind) is { } body && !Theirs.StandIn(body)) return Put(mind, new Mark(Persons.SettledOf(body), TextOf(Persons.SettledOf(body), body)));
        int last = Theirs.StackOf(mind) is { } stack && Theirs.TakenFrom(stack) is var from and > 0 ? from : Theirs.LastBody(mind);
        var was = new Mark(Persons.PersonOfBody(last), Persons.TextOfBody(last, Race(mind) + last));
        return Put(mind, Theirs.Copied(mind) ? NewCopy(was, mind) : was);
    }

    /// <summary>A mind was read off this body. A made-up body that shows a stored mind says nothing new, and the mind it shows is this one.</summary>
    internal static void ReadFrom(object mind, Pawn body)
    {
        if (Theirs.StandIn(body))
        {
            Of(mind);
            return;
        }
        int person = Persons.Of(body);
        if (Known(mind) is { } mark && mark.Person == person) return;
        Put(mind, new Mark(person, Persons.TextOf(body)));
    }

    /// <summary>One mind was copied into another record: the same person, or a new one where the stack itself was duplicated.</summary>
    internal static void Copied(object mind, object from, bool duplicated)
    {
        Mark was = Of(from);
        Put(mind, duplicated ? NewCopy(was, mind) : new Mark(was.Person, was.Text));
    }

    /// <summary>A person of a number of their own who remembers what this one did: a number of the game's own, which no thing will ever have.</summary>
    internal static Mark NewCopy(Mark of, object mind)
    {
        int number = Find.UniqueIDsManager.GetNextThingID();
        var copy = new Mark(number, Race(mind) + number);
        Duplicates.CopyMind(of.Person, of.Text, copy.Person, copy.Text);
        bool held = copy.Person != of.Person;
        if (Seen.WantsResult("framework.mind-copied", held)) Seen.Result("framework.mind-copied", held, null, of.Text + " copied as " + copy.Text);
        return copy;
    }

    static string TextOf(int person, Pawn body) => Persons.TextOf(person, body);

    static string Race(object mind) => (Theirs.Race(mind) ?? RimWorld.ThingDefOf.Human).defName;

    /// <summary>The mark's part of their record of a mind: three short words beside theirs, which they pass over where this part is gone.</summary>
    internal static void Expose(object mind)
    {
        Mark mark = Known(mind) ?? new Mark();
        if (Scribe.mode is not (LoadSaveMode.Saving or LoadSaveMode.LoadingVars)) return;
        if (Scribe.mode == LoadSaveMode.Saving && mark.Person < 0) return;
        Scribe_Values.Look(ref mark.Person, "PhobosPerson", -1);
        Scribe_Values.Look(ref mark.Text, "PhobosPersonText", "");
        if (Scribe.mode == LoadSaveMode.LoadingVars && mark.Person >= 0) Put(mind, mark);
    }
}
