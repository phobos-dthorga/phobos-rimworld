using System.Collections.Generic;
using Phobos.Framework.Kit;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// A machine's parts window (Framework 0.631.0; docs/development/computers-kit.md, CK9, and machine-systems.md's building parts): the
/// machine's totals with its parts as they will be once every order is done, its slots by role as tiles (a part fitted, one ordered in, or
/// free), and the parts lying in the colony's stores, each with what it adds and a button to fit it, its refusal beside the button. The
/// window presents; the kit says what fits and why not; the comp takes the order; a builder fits the part.
/// </summary>
public class Dialog_PhobosMachineParts : KitDialog
{
    const float RowHeight = 28f, TileHeight = 54f, ButtonWidth = 90f;
    const int Columns = 4;
    /// <summary>The height of the machine's picture beside its totals, where it has one [A].</summary>
    const float PictureHeight = 150f;
    /// <summary>How often the list of parts in the stores is read again, frames [A: about two seconds at sixty a second].</summary>
    const int StoreRefreshFrames = 120;

    readonly CompPhobosMachine machine;
    Vector2 scroll;
    float lastHeight = 400f;
    List<(ThingDef def, int count)> store = new();
    int storeFrame = -9999;

    public Dialog_PhobosMachineParts(CompPhobosMachine machine) => this.machine = machine;

    protected override Vector2 WantedSize => new(760f, 680f);

    protected override string Title => "PhobosFramework_MachinePartsTitle".Translate(machine.parent.LabelShortCap.Named("MACHINE"));

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        if (!machine.parent.Spawned) Close();
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        if (machine.PartKit is not { } kit) return;
        ThingDef building = machine.parent.def;
        List<ThingDef> after = machine.PartsAfterOrders();
        var view = new Rect(0f, 0f, body.width - 16f, lastHeight);
        Widgets.BeginScrollView(body, ref scroll, view);
        float y = 0f;

        // A machine drawn by how full it is shows, beside its totals, the picture its parts will make once every order is done
        // (Framework 0.633.0: the player sees the picture before the parts go in).
        float left = 0f, pictureHeight = 0f;
        if (machine.FillPicture(machine.FillStep(after.Count)) is { } picture)
        {
            pictureHeight = PictureHeight;
            float pictureWidth = pictureHeight * picture.size.x / Mathf.Max(0.01f, picture.size.y);
            Widgets.DrawTextureFitted(new Rect(0f, y, pictureWidth, pictureHeight), picture.material.mainTexture, 1f);
            left = pictureWidth + 10f;
        }
        var totals = new List<(string label, string value)>();
        kit.Totals(machine, after, totals);
        float totalsHeight = 0f;
        if (totals.Count > 0)
        {
            var tiles = new List<KitTile>();
            foreach ((string label, string value) in totals) tiles.Add(new KitTile(label, value, KitColours.Quiet));
            totalsHeight = KitTiles.Grid(new Rect(left, y, view.width - left, 0f), tiles, left > 0f ? Columns - 1 : Columns);
        }
        if (totalsHeight > 0f || pictureHeight > 0f) y += Mathf.Max(totalsHeight, pictureHeight) + 10f;

        foreach (string role in kit.Roles(building))
        {
            int slots = kit.SlotsFor(building, role);
            if (slots <= 0) continue;
            int used = 0;
            foreach (ThingDef def in after)
            {
                if (kit.RoleOf(def) == role) used++;
            }
            y = KitRows.SectionBar(y, view.width, null, kit.RoleLabel(role).CapitalizeFirst(), used + " / " + slots);
            y += SlotTiles(kit, role, slots, view.width, y) + 8f;
        }

        y = KitRows.SectionBar(y, view.width, null, "PhobosFramework_MachinePartsStore".Translate());
        RefreshStore(kit);
        if (store.Count == 0) y += KitText.Quiet(new Rect(0f, y, view.width, RowHeight), "PhobosFramework_MachinePartsStoreEmpty".Translate());
        for (int i = 0; i < store.Count; i++)
        {
            (ThingDef def, int count) = store[i];
            var row = new Rect(0f, y, view.width, RowHeight);
            KitRows.Row(row, i);
            Widgets.DefIcon(new Rect(row.x + 4f, row.y + 2f, RowHeight - 4f, RowHeight - 4f), def);
            float wordsWidth = view.width * 0.5f;
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
            {
                Widgets.Label(new Rect(row.x + RowHeight + 6f, row.y, wordsWidth, RowHeight),
                    (def.LabelCap + " x" + count + ": " + kit.Adds(def)).Truncate(wordsWidth));
            }
            var act = new Rect(row.x + RowHeight + 12f + wordsWidth, row.y + 2f, view.width - wordsWidth - RowHeight - 16f, RowHeight - 4f);
            if (KitButtons.ActInRow(act, ButtonWidth, "PhobosFramework_MachinePartFit".Translate(), machine.FitRefusal(def), def.description)) machine.OrderFit(def);
            y += RowHeight;
        }
        Widgets.EndScrollView();
        lastHeight = Mathf.Max(y + 10f, 40f);
    }

    /// <summary>The role's slots as tiles: each fitted part (take out), each part ordered in (cancel), then the free slots. Returns the height.</summary>
    float SlotTiles(IMachinePartKit kit, string role, int slots, float width, float y)
    {
        var area = new Rect(0f, y, width, 0f);
        int index = 0;
        IReadOnlyList<MachinePart> parts = machine.Parts;
        for (int i = 0; i < parts.Count && index < slots; i++)
        {
            if (parts[i].role != role || parts[i].def is not { } def) continue;
            Rect cell = KitTiles.Cell(area, index++, Columns, TileHeight);
            bool goingOut = TakingOut(def, role);
            string value = goingOut
                ? "PhobosFramework_MachinePartGoingOut".Translate().Resolve()
                : "PhobosFramework_MachinePartWear".Translate(parts[i].wear.ToStringPercent().Named("WEAR"), parts[i].working.ToStringPercent().Named("WORKING")).Resolve();
            KitRows.Tile(cell, def.LabelCap, value, parts[i].working < 1f ? KitColours.Caution : KitColours.Quiet, kit.Adds(def));
            if (!goingOut && Widgets.ButtonText(new Rect(cell.xMax - 74f, cell.y + 2f, 72f, 20f), "PhobosFramework_MachinePartTakeOut".Translate(), drawBackground: true))
                machine.OrderTakeOut(i);
        }
        IReadOnlyList<MachinePartOrder> orders = machine.PartOrders;
        for (int o = 0; o < orders.Count && index < slots; o++)
        {
            if (orders[o].fit is not { } def || orders[o].role != role) continue;
            Rect cell = KitTiles.Cell(area, index++, Columns, TileHeight);
            string state = orders[o].brought ? "PhobosFramework_MachinePartBrought".Translate().Resolve() : "PhobosFramework_MachinePartOrdered".Translate().Resolve();
            KitRows.Tile(cell, def.LabelCap, state, KitColours.Dim, kit.Adds(def));
            if (Widgets.ButtonText(new Rect(cell.xMax - 74f, cell.y + 2f, 72f, 20f), "PhobosFramework_MachinePartCancel".Translate())) machine.CancelOrder(o);
        }
        while (index < slots)
        {
            KitRows.Tile(KitTiles.Cell(area, index++, Columns, TileHeight), "PhobosFramework_MachinePartFree".Translate(), "", KitColours.Dim);
        }
        return KitTiles.HeightOf(slots, Columns, TileHeight);
    }

    bool TakingOut(ThingDef def, string role)
    {
        foreach (MachinePartOrder order in machine.PartOrders)
        {
            if (order.takeOut == def && order.role == role) return true;
        }
        return false;
    }

    /// <summary>The kit's parts lying on the map where colonists may take them, by kind, read again every couple of seconds.</summary>
    void RefreshStore(IMachinePartKit kit)
    {
        if (Time.frameCount - storeFrame < StoreRefreshFrames || machine.parent.MapHeld is not { } map) return;
        storeFrame = Time.frameCount;
        var counts = new Dictionary<ThingDef, int>();
        foreach (Thing thing in map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver))
        {
            if (thing.IsForbidden(Faction.OfPlayer) || kit.RoleOf(thing.def) == null) continue;
            counts[thing.def] = (counts.TryGetValue(thing.def, out int had) ? had : 0) + thing.stackCount;
        }
        store = new List<(ThingDef, int)>();
        foreach (KeyValuePair<ThingDef, int> pair in counts) store.Add((pair.Key, pair.Value));
        store.Sort((a, b) => string.CompareOrdinal(a.def.label, b.def.label));
    }
}
