using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Upgrades;

/// <summary>The key that opens the colony's list of upgrade queues.</summary>
[DefOf]
public static class UpgradeQueueDefOf
{
    public static KeyBindingDef PhobosUpgradeQueue_Open = null!;

    static UpgradeQueueDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(UpgradeQueueDefOf));
}

/// <summary>Every upgrade queue the player has (Framework 0.888.0; docs/development/upgrade-queues.md, UQ14). Asked only while a window shows it.</summary>
public static class UpgradeQueues
{
    /// <summary>Queues of things on no map, such as vehicles on the road: each part of the Framework that has such things adds how to find them.</summary>
    public static readonly List<Func<IEnumerable<IUpgradeWork>>> Away = new();

    /// <summary>Every thing of the player's with something in its queue: map by map, then those away.</summary>
    public static List<IUpgradeWork> All()
    {
        var found = new List<IUpgradeWork>();
        foreach (Map map in Find.Maps)
        {
            IReadOnlyList<IUpgradeWork> here = MapRegistry<IUpgradeWork>.On(map);
            for (int i = 0; i < here.Count; i++)
                if (here[i].Any && BuildingWorks.OwnerOf(here[i].Thing) == Faction.OfPlayer) found.Add(here[i]);
        }
        foreach (Func<IEnumerable<IUpgradeWork>> away in Away) found.AddRange(away().Where(work => work.Any));
        return found;
    }

    /// <summary>Tells the player that a job joined a queue, and that it will not start where the queue is held (0.1017.0): a hold is saved with the game, so it may be
    /// days old, and an upgrade added to it looked ordered while nothing ever came of it (the owner's C-27J, 30 Dec 2026).</summary>
    public static void TellAdded(IUpgradeWork work, string says)
    {
        if (work.Held)
        {
            says += " " + "PhobosUpgradeQueue_AddedHeld".Translate().Resolve();
            if (Seen.Wants("framework.upgrade-queue.added-held", work.Thing)) Seen.Note("framework.upgrade-queue.added-held", work.Thing);
        }
        Messages.Message(says, work.Thing, work.Held ? MessageTypeDefOf.CautionInput : MessageTypeDefOf.SilentInput, historical: false);
    }

    public static void OpenList() => KitWindow.Open(new Dialog_PhobosColonyQueues());

    /// <summary>The button that opens the colony's list, for a window of one thing's queue.</summary>
    public static void ListButton(Rect at)
    {
        if (KitButtons.Act(at, "PhobosUpgradeQueue_ListButton".Translate(), null, "PhobosUpgradeQueue_ListTip".Translate(KeyWords.Named("KEY")).Resolve())) OpenList();
    }

    /// <summary>The key as bound, in words.</summary>
    static string KeyWords => UpgradeQueueDefOf.PhobosUpgradeQueue_Open.MainKey == KeyCode.None ? "PhobosUpgradeQueue_NoKey".Translate().Resolve()
        : UpgradeQueueDefOf.PhobosUpgradeQueue_Open.MainKeyLabel;
}

/// <summary>Listens for the list's key while a game is running. Saves nothing.</summary>
public sealed class GameComponent_PhobosUpgradeQueues : GameComponent
{
    public GameComponent_PhobosUpgradeQueues(Game game)
    {
    }

    public override void GameComponentOnGUI()
    {
        if (Event.current.type != EventType.KeyDown || !UpgradeQueueDefOf.PhobosUpgradeQueue_Open.KeyDownEvent) return;
        Event.current.Use();
        if (!Find.WindowStack.TryRemove(typeof(Dialog_PhobosColonyQueues))) UpgradeQueues.OpenList();
    }
}

/// <summary>
/// Every upgrade queue in the colony (Framework 0.888.0; docs/development/upgrade-queues.md, UQ14; the owner's card of 24 Dec 2026, "Each thing, plus one list"):
/// the materials still needed with how many of each lie at home, then each thing with its own queue, held, ordered and emptied from here as from its own
/// window. It stays open while the game runs. Presentation only: every button is one call.
/// </summary>
public class Dialog_PhobosColonyQueues : KitPanel
{
    /// <summary>How often the things are looked for again, in seconds.</summary>
    const float RefreshSeconds = 1f;
    const float Row = 26f, ButtonWidth = 110f, Gap = 10f;

    readonly KitScroll scroll = new();
    readonly Dictionary<IUpgradeWork, UpgradeQueueView> views = new();
    List<IUpgradeWork> shown = new();
    List<(ThingDef what, int count, int here)> needs = new();
    float until;

    protected override Vector2 WantedSize => new(660f, 620f);

    protected override string Title => "PhobosUpgradeQueue_ListTitle".Translate().Resolve();

    void Refresh()
    {
        if (Time.realtimeSinceStartup < until) return;
        until = Time.realtimeSinceStartup + RefreshSeconds;
        shown = UpgradeQueues.All();
        views.RemoveAll(pair => !shown.Contains(pair.Key));
        foreach (IUpgradeWork work in shown) if (!views.ContainsKey(work)) views[work] = new UpgradeQueueView(work);
        needs = UpgradeQueueView.Total(shown.SelectMany(work => views[work].Lines))
            .ConvertAll(need => (need.what, need.count, Find.Maps.Where(map => map.IsPlayerHome).Sum(map => UpgradeMeans.Loose(map, need.what))));
        if (shown.Count > 1 && Seen.Wants("framework.upgrade-queue.list", shown[0].Thing))
            Seen.Note("framework.upgrade-queue.list", shown[0].Thing, shown.Count + " things, " + needs.Count + " materials");
    }

    protected override void DrawBody(Rect inRect, Rect whole)
    {
        Refresh();
        Rect view = scroll.Begin(inRect);
        float y = 0f;
        if (shown.Count == 0) y += KitText.Empty(view, "PhobosUpgradeQueue_ListEmpty".Translate());
        else y += DrawNeeds(view);
        // The list may change as a button in it is pressed.
        foreach (IUpgradeWork work in shown) if (work.Any) y += DrawThing(new Rect(0f, y, view.width, 0f), work) + Gap;
        scroll.End(y);
    }

    float DrawNeeds(Rect view)
    {
        float y = 0f;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(new Rect(0f, y, view.width, Row), "PhobosUpgradeQueue_NeedsHeading".Translate());
        y += Row;
        if (needs.Count == 0) y += KitText.Quiet(new Rect(0f, y, view.width, 0f), "PhobosUpgradeQueue_NeedsNothing".Translate());
        foreach ((ThingDef what, int count, int here) in needs)
        {
            var row = new Rect(0f, y, view.width, 24f);
            Widgets.DefIcon(new Rect(row.x, row.y + 1f, 22f, 22f), what);
            string says = (here >= count ? "PhobosUpgradeQueue_NeedEnough" : "PhobosUpgradeQueue_NeedShort")
                .Translate(what.LabelCap.Named("MATERIAL"), count.Named("COUNT"), here.Named("HERE"), (count - here).Named("SHORT")).Resolve();
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, here >= count ? KitColours.Quiet : KitColours.Caution)) Widgets.Label(new Rect(row.x + 28f, row.y, row.width - 28f, row.height), says);
            y += row.height;
        }
        return y + Gap;
    }

    float DrawThing(Rect at, IUpgradeWork work)
    {
        ThingWithComps thing = work.Thing;
        Widgets.DrawLineHorizontal(at.x, at.y, at.width);
        float y = at.y + 4f;
        var open = new Rect(at.xMax - ButtonWidth, y, ButtonWidth, Row);
        var go = new Rect(open.x - ButtonWidth - 6f, y, ButtonWidth, Row);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
        {
            string label = thing.MapHeld?.Parent is { } place && Find.Maps.Count > 1
                ? "PhobosUpgradeQueue_ThingAt".Translate(thing.LabelCap.Named("THING"), place.LabelCap.Named("PLACE")).Resolve() : thing.LabelCap;
            var where = new Rect(at.x, y, go.x - at.x - 6f, Row);
            string cut = label.Truncate(where.width);
            Widgets.Label(where, cut);
            if (cut != label) TooltipHandler.TipRegion(where, label);
        }
        string? nowhere = CameraJumper.CanJump(thing) ? null : "PhobosUpgradeQueue_CannotGo".Translate().Resolve();
        if (KitButtons.Act(go, "PhobosUpgradeQueue_GoTo".Translate(), nowhere)) CameraJumper.TryJumpAndSelect(thing);
        if (KitButtons.Act(open, "PhobosUpgradeQueue_OpenThing".Translate(), null, "PhobosUpgradeQueue_OpenThingTip".Translate())) work.Open();
        y += Row + 2f;
        y += views[work].Draw(new Rect(at.x + 10f, y, at.width - 10f, 0f));
        return y - at.y;
    }
}
