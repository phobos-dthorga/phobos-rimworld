using System;
using System.Collections.Generic;
using Phobos.Framework.Interface;
using Phobos.Framework.Persistence;
using RimWorld;
using Verse;

namespace Phobos.Framework.Tapes;

/// <summary>Something that can be done with the tapes ticked in the tapes window: a button, or why it cannot be pressed now.</summary>
/// <param name="Refusal">Why not; null where it can be done.</param>
public sealed record TapeAction(string Label, string? Refusal, Action Do, string? Tip = null);

/// <summary>
/// What other mods add to tapes (Framework 0.466.0; docs/modding/mail-and-data.md): buttons in the tapes window, and lines in a tape's right-click menu. The Framework itself only keeps
/// and files tapes; playing them is whoever's that brings something to play them on. Add at start-up, once.
/// <para>A giver that throws is named once in the log and not asked again, and the rest go on.</para>
/// </summary>
public static class PhobosTapes
{
    static readonly List<Func<Map, IReadOnlyList<TapePlace>, IEnumerable<TapeAction>>> actions = new();
    static readonly List<Func<PhobosTape, Pawn, IEnumerable<FloatMenuOption>>> menus = new();

    /// <summary>Adds buttons to the tapes window: asked with the home and the tapes ticked there, each time what is ticked changes.</summary>
    public static void AddActions(Func<Map, IReadOnlyList<TapePlace>, IEnumerable<TapeAction>> give) => actions.Add(give);

    /// <summary>Adds lines to a tape's right-click menu for a colonist.</summary>
    public static void AddMenu(Func<PhobosTape, Pawn, IEnumerable<FloatMenuOption>> give) => menus.Add(give);

    internal static List<TapeAction> ActionsFor(Map home, IReadOnlyList<TapePlace> ticked)
    {
        var all = new List<TapeAction>();
        for (int i = actions.Count - 1; i >= 0; i--)
            try { all.AddRange(actions[i](home, ticked)); }
            catch (Exception e)
            {
                Phobos.Radio.RadioMod.Logger.Error("Tapes: a mod's buttons for the tapes window failed and are left out from now on (" + actions[i].Method.DeclaringType?.FullName + "): " + e);
                actions.RemoveAt(i);
            }
        return all;
    }

    public static IEnumerable<FloatMenuOption> MenuFor(PhobosTape tape, Pawn pawn)
    {
        var all = new List<FloatMenuOption>();
        for (int i = menus.Count - 1; i >= 0; i--)
            try { all.AddRange(menus[i](tape, pawn)); }
            catch (Exception e)
            {
                Phobos.Radio.RadioMod.Logger.Error("Tapes: a mod's menu lines for a tape failed and are left out from now on (" + menus[i].Method.DeclaringType?.FullName + "): " + e);
                menus.RemoveAt(i);
            }
        return all;
    }

    /// <summary>The button that opens a home's tapes: on a tape, a wallet, a shelf with either and anything that plays tapes. Null away from a home.</summary>
    public static Gizmo? Gizmo(Map? map, PhobosTapeWallet? from = null) => map is not { IsPlayerHome: true } ? null : new Command_Action
    {
        defaultLabel = "PhobosTapes_Gizmo".Translate(),
        defaultDesc = "PhobosTapes_GizmoDesc".Translate(),
        icon = TapeDefOf.Phobos_Tape.uiIcon,
        defaultIconColor = TapeDefOf.Phobos_Tape.uiIconColor,
        action = () => Window_PhobosTapes.Open(map, from),
    };
}

/// <summary>What a thing that plays tapes can do.</summary>
public class CompProperties_PhobosTapePlayer : CompProperties
{
    /// <summary>Whether a tape can be recorded at it, and whether one can be played on it.</summary>
    public bool records = true, plays = true;

    public CompProperties_PhobosTapePlayer() => compClass = typeof(CompPhobosTapePlayer);
}

/// <summary>
/// Something that plays tapes, records them, or both (Framework 0.466.0; docs/development/radio-care-mail.md, CL18): a radio station today, the recorder and the broadcast station later.
/// It gives the button that opens the home's tapes, and is how a tape finds something to be played on.
/// <para>Cost: nothing on a tick. A list entry when it is placed and when it is taken away.</para>
/// </summary>
public class CompPhobosTapePlayer : ThingComp
{
    public CompProperties_PhobosTapePlayer Props => (CompProperties_PhobosTapePlayer)props;

    /// <summary>Whether it could play or record now, as far as the Framework can tell: placed, with power if it takes any, and not broken down.</summary>
    public bool Works => parent.Spawned && parent.TryGetComp<CompPowerTrader>() is not { PowerOn: false } && !parent.IsBrokenDown();

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        TapePlayers.Add(this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        TapePlayers.Remove(this);
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (parent.Faction is { IsPlayer: true } && TapeRegistry.Count > 0 && PhobosTapes.Gizmo(parent.Map) is { } tapes) yield return tapes;
    }
}

/// <summary>Everything placed that plays or records tapes, kept as each is placed and taken away, so nothing ever searches a map for them. Never saved.</summary>
public static class TapePlayers
{
    static readonly List<CompPhobosTapePlayer> placed = new();
    static readonly PerGame game = new(static () => placed.Clear());

    internal static void Add(CompPhobosTapePlayer player)
    {
        game.Check();
        if (!placed.Contains(player)) placed.Add(player);
    }

    internal static void Remove(CompPhobosTapePlayer player) => placed.Remove(player);

    /// <summary>Those on one map.</summary>
    public static IEnumerable<CompPhobosTapePlayer> On(Map map)
    {
        game.Check();
        foreach (CompPhobosTapePlayer player in placed)
            if (player.parent.Map == map) yield return player;
    }
}

/// <summary>Puts the tapes button on a bookcase that holds a tape or a wallet. Saves nothing and never ticks.</summary>
public class CompPhobosTapeShelf : ThingComp
{
    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (TapeRegistry.Count == 0 || parent is not Building_Bookcase { Faction.IsPlayer: true } shelf) yield break;
        foreach (Book book in shelf.HeldBooks)
        {
            if (book is not IPhobosNotRead) continue;
            if (PhobosTapes.Gizmo(shelf.Map, book as PhobosTapeWallet) is { } gizmo) yield return gizmo;
            yield break;
        }
    }
}

/// <summary>Gives every kind of bookcase the tapes button, the game's and other mods' alike, by its class.</summary>
[StaticConstructorOnStartup]
public static class TapeShelfStartup
{
    static TapeShelfStartup()
    {
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def.thingClass == null || !typeof(Building_Bookcase).IsAssignableFrom(def.thingClass) || def.comps.Exists(comp => comp.compClass == typeof(CompPhobosTapeShelf))) continue;
            var button = new CompProperties { compClass = typeof(CompPhobosTapeShelf) };
            def.comps.Add(button);
            button.ResolveReferences(def);
        }
    }
}
