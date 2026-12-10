using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Verse;

namespace Phobos.Framework.Space;

/// <summary>
/// One place that uses a thing in orbit now (D'thorga Framework 0.604.0, the satellite kit's register of users; the owner's card of
/// 10 Dec 2026). A mod derives from it to carry what is its own, as the Radio's does with the link it holds.
/// </summary>
public class SpaceUser
{
    /// <summary>The place, as a player reads it.</summary>
    public readonly string Label;
    /// <summary>Whether it is one of the player's homes.</summary>
    public readonly bool Home;
    /// <summary>How well it is served, larger better; each source's own measure (the Radio's: its link's margin, in dB). Users are listed by it.</summary>
    public readonly double Strength;

    public SpaceUser(string label, bool home, double strength)
    {
        Label = label;
        Home = home;
        Strength = strength;
    }
}

/// <summary>
/// Who uses each thing in orbit (D'thorga Framework 0.604.0; the Radio's own register since Radio 0.139.0, moved to the satellite kit on the
/// owner's card of 10 Dec 2026). A mod registers a source once, at start-up; <see cref="Of"/> gathers every source's users for a thing, the
/// strongest first.
/// <para>Cost: nothing unless asked (a selected satellite's panel asks). Then once a look (<see cref="WorldObject_PhobosSpaceThing.LookTicks"/>)
/// for each thing asked about, whatever its sources cost.</para>
/// </summary>
public static class SpaceUsers
{
    static readonly List<Func<WorldObject_PhobosSpaceThing, IEnumerable<SpaceUser>>> sources = new();
    static readonly TickCache<WorldObject_PhobosSpaceThing, IReadOnlyList<SpaceUser>> kept = new(WorldObject_PhobosSpaceThing.LookTicks, 32);

    /// <summary>Adds a source of users: given a thing in orbit, the places of its kind that use it now. Registering one twice adds it once.</summary>
    public static void Register(Func<WorldObject_PhobosSpaceThing, IEnumerable<SpaceUser>> source)
    {
        if (!sources.Contains(source)) sources.Add(source);
    }

    /// <summary>Every place using this thing now, from every source, the strongest first; kept a look.</summary>
    public static IReadOnlyList<SpaceUser> Of(WorldObject_PhobosSpaceThing thing) => kept.Get(thing, static one =>
    {
        var users = new List<SpaceUser>();
        foreach (Func<WorldObject_PhobosSpaceThing, IEnumerable<SpaceUser>> source in sources) users.AddRange(source(one));
        // The strongest first, by a stable sort, so equal users keep their sources' order.
        return users.OrderByDescending(static user => user.Strength).ToList();
    });
}
