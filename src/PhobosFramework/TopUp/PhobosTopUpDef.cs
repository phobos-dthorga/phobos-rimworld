using System;
using System.Collections.Generic;
using System.Reflection;
using Verse;

namespace Phobos.Framework.TopUp;

/// <summary>
/// Names a kind of machine that holds a material and wants more of it, so haulers keep it topped up by themselves (and, since 0.135.0,
/// a mechanitor the colony's mechanoids that carry one) (Framework 0.134.0;
/// docs/development/top-up-design.md; owner, 18 Nov 2026: colonists never refilled the drone bays' steel, "genericize this where
/// possible"). In XML only: the comp that holds the store, by its class's full name, and where on that comp to read how much more it
/// wants and of what. Every building (and mechanoid, and vehicle) whose Def carries that comp is then topped up; nothing is patched and no other mod's assembly is
/// referenced. A Def for another mod's comp belongs in that mod's IfModActive folder, so the names are read only while the mod is there.
///
/// The member paths are read by name at start-up and checked then: a wrong name is reported once, with the Def's name, and that Def
/// stands down. They are names in another author's code, so an update of theirs can break them; the report says so when it does.
/// </summary>
public class PhobosTopUpDef : Def
{
    /// <summary>What it holds is ammunition, so the same work is offered as rearming too (Framework 0.879.0: <see cref="WorkGiver_PhobosRearm"/>).</summary>
    public bool ammunition;
    /// <summary>The comp's class, by its full name ("Fortified.CompMechPlatform"); a subclass counts.</summary>
    public string compClass = "";
    /// <summary>On the comp: how much more it wants now, a whole number (a property or field; dots walk into members, "Props.count").</summary>
    public string wantedMember = "";
    /// <summary>On the comp: the material it wants, a ThingDef ("Props.fixedIngredient").</summary>
    public string ingredientMember = "";
    /// <summary>The least it must want before a hauler walks for it (authored per machine). An order by hand ignores it.</summary>
    public int leastLoad = 1;
    /// <summary>On the comp: the least load, read from the machine itself where it has a natural one (a drone's cost); wins over
    /// <see cref="leastLoad"/> when given.</summary>
    public string? leastLoadMember;
    /// <summary>On the comp: how much it can hold, a whole number ("Props.maxIngredientCount"). With <see cref="heldMember"/>, lets the
    /// player's fill level ask for more than the machine's own (Framework 0.136.0); without them the machine's own level is used.</summary>
    public string? capacityMember;
    /// <summary>On the comp: how much it holds now, a whole number ("IngredientCount").</summary>
    public string? heldMember;
    /// <summary>Buildings with the comp are topped up by haulers.</summary>
    public bool buildings = true;
    /// <summary>Mechanoids with the comp are topped up by a mechanitor, as the game's mech repair is (Framework 0.135.0).</summary>
    public bool mechanoids = true;
    /// <summary>Vehicle Framework's vehicles with the comp are topped up by haulers, as buildings are (Framework 0.180.0: an aircraft's
    /// chaff and flare magazine). Read by the vehicle's class name, so the core references no Vehicle Framework assembly.</summary>
    public bool vehicles = true;
    /// <summary>Its comp wants several different things at once, or takes time to stow them, and says so itself (Framework 0.929.0:
    /// <see cref="ITopUpMany"/>, a comp of our own or of a mod built on us). The members above are then left out.</summary>
    public bool many;

    [Unsaved] Type? type;
    [Unsaved] MemberPath? wanted;
    [Unsaved] MemberPath? ingredient;
    [Unsaved] MemberPath? least;
    [Unsaved] MemberPath? capacity;
    [Unsaved] MemberPath? held;
    [Unsaved] bool resolved;

    /// <summary>Why this Def stands down, in words, or null while it works.</summary>
    [Unsaved] public string? problem;

    /// <summary>The comp's type once found, or null.</summary>
    public Type? CompType
    {
        get
        {
            Resolve();
            return problem == null ? type : null;
        }
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (compClass.NullOrEmpty()) yield return "compClass is empty";
        if (many)
        {
            if (!wantedMember.NullOrEmpty() || !ingredientMember.NullOrEmpty()) yield return "many: the comp says what it wants itself, so leave out wantedMember and ingredientMember";
            yield break;
        }
        if (wantedMember.NullOrEmpty()) yield return "wantedMember is empty";
        if (ingredientMember.NullOrEmpty()) yield return "ingredientMember is empty";
        if (leastLoad < 1) yield return "leastLoad must be 1 or more";
        if (capacityMember.NullOrEmpty() != heldMember.NullOrEmpty()) yield return "give capacityMember and heldMember together, or neither";
    }

    void Resolve()
    {
        if (resolved) return;
        resolved = true;
        type = OptionalMods.TypeNamed(compClass);
        if (type == null) { problem = "no class named " + compClass; return; }
        if (!typeof(ThingComp).IsAssignableFrom(type)) { problem = compClass + " is not a comp"; return; }
        if (many)
        {
            if (!typeof(ITopUpMany).IsAssignableFrom(type)) problem = compClass + " does not say what it wants itself (it is not an ITopUpMany)";
            return;
        }
        // The job puts the material straight into the comp's own store (Framework 0.135.0), so the comp must keep one.
        if (!typeof(IThingHolder).IsAssignableFrom(type)) { problem = compClass + " keeps no store of its own (it is not an IThingHolder)"; return; }
        wanted = MemberPath.On(type, wantedMember, out problem);
        if (wanted == null) return;
        if (wanted.ValueType != typeof(int)) { problem = wantedMember + " is not a whole number"; return; }
        ingredient = MemberPath.On(type, ingredientMember, out problem);
        if (ingredient == null) return;
        if (!typeof(ThingDef).IsAssignableFrom(ingredient.ValueType)) { problem = ingredientMember + " is not a ThingDef"; return; }
        if (!leastLoadMember.NullOrEmpty())
        {
            least = WholeNumber(leastLoadMember!);
            if (problem != null) return;
        }
        if (capacityMember.NullOrEmpty() || heldMember.NullOrEmpty()) return;
        capacity = WholeNumber(capacityMember!);
        if (problem != null) return;
        held = WholeNumber(heldMember!);
    }

    MemberPath? WholeNumber(string path)
    {
        MemberPath? found = MemberPath.On(type!, path, out problem);
        if (found != null && found.ValueType != typeof(int)) problem = path + " is not a whole number";
        return problem == null ? found : null;
    }

    /// <summary>The material a comp of this kind holds, wanted or not (Framework 0.240.0, for wrecks taken home); null if unread.</summary>
    public ThingDef? MaterialIn(ThingComp comp)
    {
        Resolve();
        if (problem != null || many) return null;
        try
        {
            return ingredient!.Read(comp) as ThingDef;
        }
        catch (Exception error)
        {
            problem = "reading " + compClass + " failed: " + error.GetBaseException().Message;
            TopUps.ReportProblem(this);
            return null;
        }
    }

    /// <summary>How much more a comp of this kind can hold (Framework 0.240.0): its capacity less what it holds, or -1 where the Def names
    /// no capacity (the store then takes whatever it is given).</summary>
    public int RoomIn(ThingComp comp)
    {
        Resolve();
        if (problem != null || capacity == null || held == null) return -1;
        try
        {
            int cap = capacity.Read(comp) is int c ? c : 0;
            int holds = held.Read(comp) is int h ? h : 0;
            return cap > 0 ? System.Math.Max(0, cap - holds) : -1;
        }
        catch (Exception error)
        {
            problem = "reading " + compClass + " failed: " + error.GetBaseException().Message;
            TopUps.ReportProblem(this);
            return -1;
        }
    }

    /// <summary>Adds what a comp of this kind wants now: one thing for most, each of them for one that wants several (Framework 0.929.0).</summary>
    public void ReadAll(ThingComp comp, List<TopUpWant> into)
    {
        if (many)
        {
            Resolve();
            if (problem == null) ((ITopUpMany)comp).TopUpWants(into);
        }
        else if (Read(comp) is { } want) into.Add(want);
    }

    /// <summary>What a comp of this kind wants now; null when it wants nothing, names no material, or could not be read.</summary>
    TopUpWant? Read(ThingComp comp)
    {
        Resolve();
        if (problem != null) return null;
        try
        {
            int ownWanted = wanted!.Read(comp) is int own ? own : 0;
            int cap = capacity?.Read(comp) is int c ? c : 0;
            int holds = held?.Read(comp) is int h ? h : 0;
            int amount = Rules.TopUpRule.Wanted(ownWanted, holds, cap, FrameworkMod.Settings.topUpLevel);
            if (amount <= 0) return null;
            if (ingredient!.Read(comp) is not ThingDef material) return null;
            int floor = least?.Read(comp) is int perLoad && perLoad > 0 ? perLoad : leastLoad;
            return new TopUpWant(material, amount, floor);
        }
        catch (Exception error)
        {
            // Another author's code threw while being read: stand down for the session instead of asking again at every look.
            problem = "reading " + compClass + " failed: " + error.GetBaseException().Message;
            TopUps.ReportProblem(this);
            return null;
        }
    }
}

/// <summary>
/// A comp that does something with what topping up has just put into its store (Framework 0.879.0): a gun turns it into rounds. A comp whose
/// store is simply full needs none.
/// </summary>
public interface ITopUpReceiver
{
    /// <summary>A load has just gone into the store.</summary>
    void ToppedUp();
}

/// <summary>
/// A comp that wants several different things at once and puts each where it belongs (Framework 0.929.0, first for the stores under an aircraft's
/// wings: docs/development/vehicle-f35b-stores.md, JW8). Its <see cref="PhobosTopUpDef"/> says <see cref="PhobosTopUpDef.many"/>. Several people
/// may bring to it together: what each carries is counted against what it wants of that thing.
/// </summary>
public interface ITopUpMany
{
    /// <summary>Adds each thing it wants now and how many, in the order it would like them; nothing while it wants none.</summary>
    void TopUpWants(List<TopUpWant> into);

    /// <summary>How long putting so many of this thing in place takes, ticks; 0 for no time at all.</summary>
    int TicksToStow(ThingDef material, int count);

    /// <summary>Takes what it still wants of the thing someone has brought, out of their hands. Returns how many it took; the rest is set down.</summary>
    int TakeIn(ThingOwner hands, Thing brought, Pawn by);
}

/// <summary>What one machine wants: the material, how much more, and the least worth a walk.</summary>
public readonly struct TopUpWant
{
    public readonly ThingDef Material;
    public readonly int Amount;
    public readonly int LeastLoad;

    public TopUpWant(ThingDef material, int amount, int leastLoad)
    {
        Material = material;
        Amount = amount;
        LeastLoad = leastLoad;
    }
}

/// <summary>A dotted path of properties and fields on a type, found once and read many times.</summary>
sealed class MemberPath
{
    const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.FlattenHierarchy;

    readonly List<MemberInfo> steps = new();

    public Type ValueType { get; private set; } = typeof(object);

    /// <summary>The path on <paramref name="owner"/>, or null with <paramref name="problem"/> saying which name was not found.</summary>
    public static MemberPath? On(Type owner, string path, out string? problem)
    {
        problem = null;
        var found = new MemberPath();
        Type at = owner;
        foreach (string name in path.Split('.'))
        {
            MemberInfo? member = Find(at, name);
            if (member == null)
            {
                problem = at.FullName + " has no property or field named " + name;
                return null;
            }
            found.steps.Add(member);
            at = member is PropertyInfo property ? property.PropertyType : ((FieldInfo)member).FieldType;
        }
        found.ValueType = at;
        return found;
    }

    static MemberInfo? Find(Type type, string name)
    {
        // Private members are not inherited through reflection: walk up the base types.
        for (Type? at = type; at != null; at = at.BaseType)
        {
            PropertyInfo? property = at.GetProperty(name, Members);
            if (property != null && property.GetIndexParameters().Length == 0 && property.CanRead) return property;
            FieldInfo? field = at.GetField(name, Members);
            if (field != null) return field;
        }
        return null;
    }

    public object? Read(object from)
    {
        object? value = from;
        foreach (MemberInfo step in steps)
        {
            if (value == null) return null;
            value = step is PropertyInfo property ? property.GetValue(value) : ((FieldInfo)step).GetValue(value);
        }
        return value;
    }
}
