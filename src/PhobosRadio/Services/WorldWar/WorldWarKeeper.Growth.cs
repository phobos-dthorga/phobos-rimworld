using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A World War to come (Radio 0.428.0; WW4, WW9): the two factions whose war is growing, when it begins, and the colony's answer: 0 none yet, 1 or 2
/// the side it joins, -1 out. Saved.
/// </summary>
public sealed class WarPrelude : IExposable
{
    public Faction? a, b;
    public int ends = -1;
    public int colony;

    public void ExposeData()
    {
        Scribe_References.Look(ref a, "a");
        Scribe_References.Look(ref b, "b");
        Scribe_Values.Look(ref ends, "ends", -1);
        Scribe_Values.Look(ref colony, "colony");
    }
}

/// <summary>How a World War of ours begins (Radio 0.428.0; WW4, WW9, WW11, WW12).</summary>
public static partial class WorldWarKeeper
{
    /// <summary>The World War to come, in its prelude, or null.</summary>
    public static WarPrelude? Prelude => StandsDown ? null : GameComponent_PhobosWarEngine.Current?.prelude;

    /// <summary>
    /// Whether two factions could ever make peace (the owner's card of 13 Dec 2026, "Hostile neighbours"): neither is a permanent enemy by its kind,
    /// nor beaten, hidden or without goodwill; the game's own test of whether their goodwill can move.
    /// </summary>
    static bool MayMakePeace(Faction a, Faction b) => !a.defeated && !b.defeated && !a.Hidden && !b.Hidden && a.HasGoodwill && b.HasGoodwill
        && a.CanChangeGoodwillFor(b, -1);

    /// <summary>Whether a faction may be a war's own side as it grows: never the colony (it is asked, WW9) nor one of its clients (they follow it, WW10).</summary>
    static bool MayLead(Faction faction) => !faction.IsPlayer && !faction.defeated && !faction.Hidden && faction.def.humanlikeFaction && ClientStates.Of(faction) == null;

    /// <summary>
    /// The wars a World War may grow from (WW4): those on our list, and, until the wars slice gives us wars of their own (the owner's card of 13 Dec
    /// 2026), every pair of hostile neighbours: hostile, able to make peace, not at truce, with towns within a front's reach of each other.
    /// </summary>
    static List<(Faction A, Faction B)> Wars(GameComponent_PhobosWars store, int now)
    {
        var wars = new List<(Faction, Faction)>();
        foreach (PhobosWar war in store.Wars)
            if (war is { Fought: true, a: { } a, b: { } b } && MayLead(a) && MayLead(b)) wars.Add((a, b));
        var towns = new Dictionary<Faction, List<PlanetTile>>();
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (TownHolders.Of(town) is { } holder && MayLead(holder))
            {
                if (!towns.TryGetValue(holder, out List<PlanetTile>? tiles)) towns[holder] = tiles = new List<PlanetTile>();
                tiles.Add(town.Tile);
            }
        List<Faction> leaders = towns.Keys.OrderBy(static f => f.loadID).ToList();
        for (int i = 0; i < leaders.Count; i++)
        for (int j = i + 1; j < leaders.Count; j++)
        {
            Faction a = leaders[i], b = leaders[j];
            if (!a.HostileTo(b) || !MayMakePeace(a, b) || store.InTruce(a, b, now) || wars.Contains((a, b))) continue;
            if (towns[a].Any(x => towns[b].Any(y => WorldPlaces.TilesApart(x, y) < F.frontTiles))) wars.Add((a, b));
        }
        return wars;
    }

    /// <summary>The world's towns, not counting the colony's own homes, and how many of them two sides drawn round a war hold.</summary>
    static (int Drawn, int All) TownsDrawn(Faction a, Faction b)
    {
        (PhobosBloc first, PhobosBloc second) = DrawBlocs(a, b, "", "", colonySide: 0);
        int drawn = 0, all = 0;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction is not { IsPlayer: false }) continue;
            all++;
            if (TownHolders.Of(town) is { } holder && (first.Has(holder) || second.Has(holder))) drawn++;
        }
        return (drawn, all);
    }

    /// <summary>
    /// Once a quadrum with no World War of ours (WW4): of the wars a World War may grow from, the one whose sides, drawn in, hold most of the world's
    /// towns past two in five, begins its prelude. The setting "World wars may begin" says whether any may (WW12).
    /// <para>Cost: once a quadrum, one pass over every pair of the factions with towns, their towns' distances, and the blocs drawn for each war.</para>
    /// </summary>
    internal static void Grow(GameComponent_PhobosWarEngine engine, bool anyTime = false)
    {
        if (!RadioMod.Settings.worldWarsMayBegin && !anyTime)
        {
            if (Seen.Wants("radio.war-growth-off")) Seen.Note("radio.war-growth-off", null, "World wars may begin is off: no war looked for");
            return;
        }
        if (Store is not { } store || store.WorldWar != null || engine.prelude != null) return;
        int now = Find.TickManager.TicksGame;
        (Faction A, Faction B)? best = null;
        double most = 0;
        foreach ((Faction a, Faction b) in Wars(store, now))
        {
            (int drawn, int all) = TownsDrawn(a, b);
            if (!WorldWarRule.Grows(drawn, all, F)) continue;
            double share = (double)drawn / all;
            if (share > most) (best, most) = ((a, b), share);
        }
        if (best is not { } war) return;
        engine.prelude = new WarPrelude { a = war.A, b = war.B, ends = now + F.preludeDays * GenDate.TicksPerDay };
        var letter = (ChoiceLetter_PhobosWarPrelude)LetterMaker.MakeLetter(WorldWarDefOf.PhobosRadio_WorldWarPrelude);
        letter.Set("PhobosRadioWar_PreludeLabel".Translate(), "PhobosRadioWar_PreludeText".Translate(war.A.Name.Named("FIRST"), war.B.Name.Named("SECOND"),
            ((float)most).ToStringPercent().Named("SHARE"), F.preludeDays.Named("DAYS")).Resolve(), engine.prelude.ends);
        Find.LetterStack.ReceiveLetter(letter);
        RadioLog.Add(RadioLogKind.World, "PhobosRadioWar_PreludeLabel".Translate() + ": " + war.A.Name + ", " + war.B.Name);
        Gazette.War(WarStage.Prelude, war.A.Name, war.B.Name);
        if (Seen.Wants("radio.war-prelude"))
            Seen.Note("radio.war-prelude", null, war.A.Name + " and " + war.B.Name, null, new[] { new KeyValuePair<string, double>("share", most) });
    }

    /// <summary>Why the colony cannot join a side of the war to come, or null (WW9): a leader hostile to the colony would not have it.</summary>
    public static string? JoinRefusal(int side) => Prelude is not { } prelude ? "PhobosRadioWar_NoPrelude".Translate().Resolve()
        : (side == 1 ? prelude.a : prelude.b) is not { } leader ? "PhobosRadioWar_NoPrelude".Translate().Resolve()
        : leader.HostileTo(Faction.OfPlayer) ? "PhobosRadioWar_JoinHostile".Translate(leader.Name.Named("LEADER")).Resolve()
        : null;

    /// <summary>The colony's answer to the war to come (WW9): 1 or 2 joins that side, -1 stays out.</summary>
    public static bool Answer(int side)
    {
        if (Prelude is not { } prelude || side is 1 or 2 && JoinRefusal(side) != null) return false;
        prelude.colony = side is 1 or 2 ? side : -1;
        string text = prelude.colony < 0 ? "PhobosRadioWar_StayOut".Translate().Resolve()
            : "PhobosRadioWar_Joined".Translate((side == 1 ? prelude.a : prelude.b)!.Name.Named("LEADER")).Resolve();
        Messages.Message(text, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("radio.war-answer", null, prelude.colony < 0 ? "out" : "joined")) Seen.Note("radio.war-answer", null, text, prelude.colony < 0 ? "out" : "joined");
        return true;
    }

    /// <summary>
    /// The prelude ends (WW4): if the two are still at war and able to make peace, the World War begins, its blocs drawn as they stand now and the
    /// colony placed by its answer (no answer is staying out [A]); otherwise the quarrel has cooled.
    /// </summary>
    internal static void PreludeEnds(GameComponent_PhobosWarEngine engine)
    {
        WarPrelude? prelude = engine.prelude;
        engine.prelude = null;
        if (prelude is not { a: { } a, b: { } b } || Store is not { } store || store.WorldWar != null) return;
        if (!MayLead(a) || !MayLead(b) || !(a.HostileTo(b) || store.AtWar(a, b)))
        {
            Phobos.Framework.Notices.PhobosNotices.Send(WorldWarDefOf.PhobosRadio_WorldWarNews, "PhobosRadioWar_CooledLabel".Translate(),
                words: "PhobosRadioWar_CooledText".Translate(a.Name.Named("FIRST"), b.Name.Named("SECOND")).Resolve());
            RadioLog.Add(RadioLogKind.World, "PhobosRadioWar_CooledLabel".Translate() + ": " + a.Name + ", " + b.Name);
            Gazette.War(WarStage.Cooled, a.Name, b.Name);
            return;
        }
        (PhobosBloc first, PhobosBloc second) = DrawBlocs(a, b, BlocName(a), BlocName(b), colonySide: prelude.colony is 1 or 2 ? prelude.colony : 0);
        if (Begin(first, second, "grew") is not { } war) return;
        PhobosBloc? colony = Faction.OfPlayerSilentFail is { } player ? war.BlocOf(player) : null;
        string text = "PhobosRadioWar_BeganText".Translate(war.first.name.Named("FIRST"), war.first.members.Count.Named("FIRSTCOUNT"), war.second.name.Named("SECOND"),
            war.second.members.Count.Named("SECONDCOUNT")).Resolve() + "\n\n" + (colony != null
            ? "PhobosRadioWar_BeganJoined".Translate(colony.name.Named("SIDE")).Resolve()
            : "PhobosRadioWar_BeganOut".Translate().Resolve());
        Phobos.Framework.Notices.PhobosNotices.Send(WorldWarDefOf.PhobosRadio_WorldWarNews, "PhobosRadioWar_BeganLabel".Translate(), words: text);
        RadioLog.Add(RadioLogKind.World, "PhobosRadioWar_BeganLabel".Translate() + ": " + war.first.name + ", " + war.second.name);
        Gazette.War(WarStage.Began, war.first.name, war.second.name);
        if (Seen.Wants("radio.war-began", null, colony != null ? "joined" : "out"))
            Seen.Note("radio.war-began", null, war.first.name + " against " + war.second.name, colony != null ? "joined" : "out",
                new[] { new KeyValuePair<string, double>("factions", war.first.members.Count + war.second.members.Count) });
    }

    /// <summary>A bloc's name as players read it, after its leader.</summary>
    static string BlocName(Faction leader) => "PhobosRadioWar_BlocName".Translate(leader.Name.Named("LEADER")).Resolve();

    // ---- For testing ----

    /// <summary>The quadrum's growth now, whatever the setting (the dev action's). Whether a prelude began.</summary>
    public static bool GrowNow()
    {
        if (GameComponent_PhobosWarEngine.Current is not { } engine) return false;
        Grow(engine, anyTime: true);
        return engine.prelude != null;
    }

    /// <summary>The prelude's end now (the dev action's). Whether there was one.</summary>
    public static bool EndPreludeNow()
    {
        if (GameComponent_PhobosWarEngine.Current is not { prelude: not null } engine) return false;
        PreludeEnds(engine);
        return true;
    }
}

/// <summary>
/// The war to come (WW9): join one side, join the other, or stay out, until the prelude ends; an unanswered question is staying out. Presentation
/// only: the work is <see cref="WorldWarKeeper.Answer"/>.
/// </summary>
public class ChoiceLetter_PhobosWarPrelude : ChoiceLetter_PhobosOffer
{
    public void Set(string label, string text, int ends)
    {
        Label = label;
        Text = text;
        EndsAt(ends);
    }

    protected override bool StillOpen => WorldWarKeeper.Prelude is { colony: 0 };

    protected override IEnumerable<DiaOption> Answers
    {
        get
        {
            if (WorldWarKeeper.Prelude is not { a: { } a, b: { } b }) yield break;
            yield return Answer("PhobosRadioWar_JoinSide".Translate(a.Name.Named("LEADER")), () => WorldWarKeeper.Answer(1), WorldWarKeeper.JoinRefusal(1));
            yield return Answer("PhobosRadioWar_JoinSide".Translate(b.Name.Named("LEADER")), () => WorldWarKeeper.Answer(2), WorldWarKeeper.JoinRefusal(2));
            yield return Answer("PhobosRadioWar_StayOutAnswer".Translate(), () => WorldWarKeeper.Answer(-1));
        }
    }
}
