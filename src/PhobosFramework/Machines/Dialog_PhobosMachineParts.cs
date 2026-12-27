using System.Collections.Generic;
using Phobos.Framework.Debug;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// A machine's parts window (Framework 0.631.0, drawn afresh in 0.910.0; docs/development/computers-kit.md, CK9, and machine-systems.md's
/// building parts). Across the top, the machine as it will stand once every order is done: its picture, whether it would run, its dials and its
/// figures. Under them, its slots by role at the left, and the parts lying in the colony's stores at the right. Pointing at a part, or at the
/// button that takes one out, shows on the dials and figures what doing it would change. The window presents; the kit says what fits and why not;
/// the comp takes the order; a builder fits the part.
/// </summary>
public class Dialog_PhobosMachineParts : KitDialog
{
    // ---- Its measures [A] ----
    const float Gap = 12f, StageWidth = 190f, BannerHeight = 44f, LampsHeight = KitLamps.LineHeight, FiguresHeight = 152f, DialWidth = 124f;
    const float StoreWidth = 350f;
    const int SlotColumns = 3, TileColumns = 3;
    const float TallestTile = 58f;
    const float CardPicture = 50f, CardInset = 6f, FitWidth = 66f, FitHeight = 24f;
    /// <summary>How often the machine and the stores are read again, frames [A: about twice a second; the game stands still behind the window].</summary>
    const int RefreshFrames = 30;

    static readonly Color CardFill = new(1f, 1f, 1f, 0.045f);
    static readonly Color WellFill = new(0f, 0f, 0f, 0.32f);

    readonly CompPhobosMachine machine;
    readonly KitScroll slotsScroll = new(), storeScroll = new();
    readonly KitEase ease = new();
    /// <summary>A part of each role, for the faint shape in a free slot.</summary>
    readonly Dictionary<string, ThingDef> examples = new();

    int refreshed = -9999;
    /// <summary>The role whose parts alone the store list shows, or null for all.</summary>
    string? chosen;
    readonly Standing now = new(), would = new();
    readonly List<StoreGroup> store = new();
    readonly List<KitTile> tiles = new();
    /// <summary>What each kind of part adds, in words, asked once while the window is open.</summary>
    readonly Dictionary<ThingDef, string> adds = new();
    int storeKinds;

    /// <summary>What the pointer is on: a part to fit, or one to take out. Kept from the last frame drawn, as the top of the window is drawn first.</summary>
    (ThingDef Part, bool Out)? pointed, pointing;

    /// <summary>The machine with one set of parts: everything the top of the window shows.</summary>
    sealed class Standing
    {
        public List<ThingDef> Parts = new();
        public (KitLampState State, string Words)? Verdict;
        public readonly List<KitLamp> Checks = new();
        public readonly List<KitDial> Dials = new();
        public readonly List<(string label, string value)> Totals = new();

        public void Read(CompPhobosMachine machine, IMachinePartKit kit, List<ThingDef> parts)
        {
            Parts = parts;
            Checks.Clear();
            Dials.Clear();
            Totals.Clear();
            Verdict = kit.Verdict(machine, parts);
            kit.Checks(machine, parts, Checks);
            kit.Dials(machine, parts, Dials);
            kit.Totals(machine, parts, Totals);
        }
    }

    sealed class StoreGroup
    {
        public string Role = "";
        public readonly List<StoreItem> Items = new();
    }

    sealed class StoreItem
    {
        public ThingDef Def = null!;
        public int Count;
        public string Adds = "";
        public string? Refused;
    }

    public Dialog_PhobosMachineParts(CompPhobosMachine machine)
    {
        this.machine = machine;
        if (machine.PartKit is not { } kit) return;
        // The plainest of each role: the cheapest is what most machines start with.
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (kit.RoleOf(def) is not { } role || def.uiIcon == null) continue;
            if (!examples.TryGetValue(role, out ThingDef? had) || def.BaseMarketValue < had.BaseMarketValue) examples[role] = def;
        }
    }

    const float WindowWidth = 1100f, LeastHeight = 640f, MostHeight = 840f;
    const float HeroHeight = BannerHeight + 6f + LampsHeight + 6f + FiguresHeight;

    /// <summary>As tall as its slots need, within reason: a desktop's few leave no empty half under them.</summary>
    protected override Vector2 WantedSize
    {
        get
        {
            float slots = 0f;
            if (machine.PartKit is { } kit)
            {
                (List<int> counts, IReadOnlyList<BayPlace> places, int shelves) = Bays(kit);
                for (int shelf = 0; shelf < shelves; shelf++) slots += ShelfHeight(counts, places, shelf) + Gap;
            }
            return new Vector2(WindowWidth, Mathf.Clamp(2f * StandardMargin + KitText.TitleHeight + KitText.TitleGap + HeroHeight + Gap + slots, LeastHeight, MostHeight));
        }
    }

    (List<int> Counts, IReadOnlyList<BayPlace> Places, int Shelves) Bays(IMachinePartKit kit)
    {
        ThingDef building = machine.parent.def;
        var counts = new List<int>();
        foreach (string role in kit.Roles(building)) counts.Add(kit.SlotsFor(building, role));
        (IReadOnlyList<BayPlace> places, int shelves) = BayPackRule.Pack(counts, SlotColumns);
        return (counts, places, shelves);
    }

    static float BayHeight(int slots, BayPlace place) => KitRows.SectionHeight + 4f + KitTiles.HeightOf(slots, place.Columns, KitSlots.Height);

    static float ShelfHeight(List<int> counts, IReadOnlyList<BayPlace> places, int shelf)
    {
        float tallest = 0f;
        for (int i = 0; i < counts.Count; i++)
        {
            if (places[i].Shelf == shelf) tallest = Mathf.Max(tallest, BayHeight(counts[i], places[i]));
        }
        return tallest;
    }

    protected override string Title => "PhobosFramework_MachinePartsTitle".Translate(machine.parent.LabelShortCap.Named("MACHINE"));

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        if (!machine.parent.Spawned) Close();
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        if (machine.PartKit is not { } kit) return;
        if (Time.frameCount - refreshed >= RefreshFrames) Refresh(kit);
        if (Seen.Wants("machines.parts-window", machine.parent)) Seen.Note("machines.parts-window", machine.parent, machine.parent.def.defName);

        bool repaint = Event.current.type == EventType.Repaint;
        if (repaint) pointing = null;
        Hero(new Rect(body.x, body.y, body.width, HeroHeight));
        float top = body.y + HeroHeight + Gap;
        float storeWide = Mathf.Min(StoreWidth, body.width * 0.4f);
        Slots(kit, new Rect(body.x, top, body.width - storeWide - Gap, body.yMax - top));
        Store(kit, new Rect(body.xMax - storeWide, top, storeWide, body.yMax - top));
        if (repaint && pointing != pointed)
        {
            pointed = pointing;
            Preview(kit);
        }
    }

    // ---- What it shows, read a couple of times a second and whenever an order changes ----

    void Refresh(IMachinePartKit kit)
    {
        refreshed = Time.frameCount;
        now.Read(machine, kit, machine.PartsAfterOrders());
        ReadStore(kit);
        Preview(kit);
    }

    /// <summary>The machine with the part pointed at fitted or taken out as well.</summary>
    void Preview(IMachinePartKit kit)
    {
        if (pointed is not { } at) return;
        var parts = new List<ThingDef>(now.Parts);
        if (at.Out) parts.Remove(at.Part);
        else parts.Add(at.Part);
        would.Read(machine, kit, parts);
        string way = at.Out ? "out" : "in";
        if (Seen.Wants("machines.parts-preview", machine.parent, way)) Seen.Note("machines.parts-preview", machine.parent, at.Part.defName, way);
    }

    /// <summary>The kit's parts lying on the map where colonists may take them, by role, each with what it adds and why it may not be fitted.</summary>
    void ReadStore(IMachinePartKit kit)
    {
        store.Clear();
        storeKinds = 0;
        if (machine.parent.MapHeld is not { } map) return;
        var counts = new Dictionary<ThingDef, int>();
        foreach (Thing thing in map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver))
        {
            if (thing.IsForbidden(Faction.OfPlayer) || kit.RoleOf(thing.def) == null) continue;
            counts[thing.def] = (counts.TryGetValue(thing.def, out int had) ? had : 0) + thing.stackCount;
        }
        storeKinds = counts.Count;
        ThingDef building = machine.parent.def;
        foreach (string role in kit.Roles(building))
        {
            // A part this machine has no slots for at all is not one of its parts, whatever other machine takes it.
            if (kit.SlotsFor(building, role) <= 0) continue;
            var group = new StoreGroup { Role = role };
            foreach ((ThingDef def, int count) in counts)
            {
                if (kit.RoleOf(def) == role) group.Items.Add(new StoreItem { Def = def, Count = count, Adds = Adds(kit, def), Refused = machine.FitRefusal(def) });
            }
            if (group.Items.Count == 0) continue;
            group.Items.Sort((a, b) => a.Def.BaseMarketValue != b.Def.BaseMarketValue ? a.Def.BaseMarketValue.CompareTo(b.Def.BaseMarketValue) : string.CompareOrdinal(a.Def.label, b.Def.label));
            store.Add(group);
        }
    }

    // ---- The top: the machine as it will stand ----

    void Hero(Rect rect)
    {
        Standing shown = pointed != null ? would : now;

        // Its picture, as full as the parts shown make it.
        var stage = new Rect(rect.x, rect.y, StageWidth, rect.height);
        (Texture picture, Color tint) = MachineDials.PictureOf(machine, shown.Parts.Count);
        KitStage.Picture(stage, picture, tint, foot: 22f);
        KitText.Cut(new Rect(stage.x + 10f, stage.yMax - 26f, stage.width - 20f, 18f),
            "PhobosFramework_MachineSlotsFilled".Translate(shown.Parts.Count.Named("FILLED"), machine.SlotCount.Named("SLOTS")).Resolve(), GameFont.Tiny, KitColours.Quiet, TextAnchor.MiddleCenter);

        float x = stage.xMax + Gap, wide = rect.xMax - x, y = rect.y;
        if (shown.Verdict is { } verdict) KitBanner.Draw(new Rect(x, y, wide, BannerHeight), verdict.State, verdict.Words);
        y += BannerHeight + 6f;

        // What the figures are of: as ordered, or with the part pointed at.
        string of = pointed is { } at
            ? (at.Out ? "PhobosFramework_MachinePartsWithout".Translate(at.Part.label.Named("PART")) : "PhobosFramework_MachinePartsWith".Translate(at.Part.label.Named("PART"))).Resolve()
            : machine.PartOrders.Count > 0 ? "PhobosFramework_MachinePartsOnceDone".Translate(machine.PartOrders.Count.Named("COUNT")).Resolve()
            : "PhobosFramework_MachinePartsAsIs".Translate().Resolve();
        const float ofWidth = 270f;
        KitText.Cut(new Rect(rect.xMax - ofWidth, y, ofWidth, LampsHeight), of, GameFont.Tiny, pointed != null ? KitColours.Planned : KitColours.Quiet, TextAnchor.MiddleRight);
        KitLamps.Names(new Rect(x, y, wide - ofWidth - 8f, LampsHeight), shown.Checks);
        y += LampsHeight + 6f;

        var band = new Rect(x, y, wide, rect.yMax - y);
        KitStage.Board(band);
        float dials = 0f;
        for (int i = 0; i < now.Dials.Count; i++)
        {
            KitDial dial = now.Dials[i];
            if (pointed != null && i < would.Dials.Count && (would.Dials[i].Value != dial.Value || would.Dials[i].Note != dial.Note))
                dial = dial with { Next = would.Dials[i].Share, NextValue = would.Dials[i].Value };
            KitDials.Draw(new Rect(band.x + 8f + dials, band.y + 8f, DialWidth, band.height - 12f), dial, ease.To(dial.Label, dial.Share));
            dials += DialWidth + 4f;
        }
        float left = band.x + 16f + dials;
        Tiles(new Rect(left, band.y + 10f, band.xMax - 10f - left, band.height - 20f));
    }

    void Tiles(Rect at)
    {
        if (now.Totals.Count == 0 || at.width < 60f) return;
        tiles.Clear();
        for (int i = 0; i < now.Totals.Count; i++)
        {
            (string label, string value) = now.Totals[i];
            tiles.Add(new KitTile(label, value, Color.white) { Next = pointed != null && i < would.Totals.Count ? would.Totals[i].value : null });
        }
        int rows = (tiles.Count + TileColumns - 1) / TileColumns;
        float height = Mathf.Min(TallestTile, (at.height - KitTiles.Gap * (rows - 1)) / rows);
        // Few enough to leave room stand in the middle of the band.
        float used = KitTiles.HeightOf(tiles.Count, TileColumns, height);
        KitTiles.Grid(new Rect(at.x, at.y + (at.height - used) / 2f, at.width, used), tiles, TileColumns, height);
    }

    // ---- The slots, by role ----

    void Slots(IMachinePartKit kit, Rect rect)
    {
        IReadOnlyList<string> roles = kit.Roles(machine.parent.def);
        (List<int> counts, IReadOnlyList<BayPlace> places, int shelves) = Bays(kit);

        Rect view = slotsScroll.Begin(rect);
        const float gap = KitTiles.Gap;
        float column = (view.width - gap * (SlotColumns - 1)) / SlotColumns, y = 0f;
        for (int shelf = 0; shelf < shelves; shelf++)
        {
            for (int r = 0; r < roles.Count; r++)
            {
                BayPlace place = places[r];
                if (place.Shelf != shelf) continue;
                float height = BayHeight(counts[r], place);
                var bay = new Rect(place.Column * (column + gap), y, place.Columns * column + (place.Columns - 1) * gap, height);
                if (slotsScroll.InView(y, height)) Bay(kit, roles[r], counts[r], place.Columns, bay);
            }
            y += ShelfHeight(counts, places, shelf) + Gap;
        }
        slotsScroll.End(y);
    }

    void Bay(IMachinePartKit kit, string role, int slots, int columns, Rect rect)
    {
        int used = 0;
        foreach (ThingDef def in now.Parts)
        {
            if (kit.RoleOf(def) == role) used++;
        }
        KitRows.SectionBar(rect, null, kit.RoleLabel(role).CapitalizeFirst(), used + " / " + slots);
        // The bay whose parts the list shows, and the one a part pointed at in the list would go to.
        if (chosen == role || (pointed is { Out: false } at && kit.RoleOf(at.Part) == role))
            KitRows.Edge(new Rect(rect.x, rect.y, KitRows.EdgeWidth, KitRows.SectionHeight), KitColours.Planned);

        var area = new Rect(rect.x, rect.y + KitRows.SectionHeight + 4f, rect.width, 0f);
        int index = 0;
        IReadOnlyList<MachinePart> parts = machine.Parts;
        IReadOnlyList<MachinePartOrder> orders = machine.PartOrders;
        for (int i = 0; i < parts.Count && index < slots; i++)
        {
            if (parts[i].role == role && parts[i].def is { } def) PartSlot(kit, KitTiles.Cell(area, index++, columns, KitSlots.Height), i, def);
        }
        for (int o = 0; o < orders.Count && index < slots; o++)
        {
            if (orders[o].fit is { } def && orders[o].role == role) OrderSlot(kit, KitTiles.Cell(area, index++, columns, KitSlots.Height), o, def);
        }
        examples.TryGetValue(role, out ThingDef? example);
        while (index < slots)
        {
            var free = new KitSlot("PhobosFramework_MachinePartFree".Translate(), KitSlotState.Free)
            {
                Gives = "PhobosFramework_MachinePartFreeHow".Translate(),
                Picture = example?.uiIcon,
                Tip = "PhobosFramework_MachinePartFreeTip".Translate(kit.RoleLabel(role).Named("ROLE")).Resolve(),
            };
            if (KitSlots.Draw(KitTiles.Cell(area, index++, columns, KitSlots.Height), free) == KitSlotAct.Slot) Choose(chosen == role ? null : role);
        }
    }

    void PartSlot(IMachinePartKit kit, Rect cell, int index, ThingDef def)
    {
        MachinePart part = machine.Parts[index];
        int leaving = LeavingOrder(index);
        var slot = new KitSlot(def.LabelCap, leaving >= 0 ? KitSlotState.Leaving : part.working <= 0f ? KitSlotState.Failed : part.working < 1f ? KitSlotState.Worn : KitSlotState.Filled)
        {
            Gives = Adds(kit, def),
            Words = leaving >= 0 ? "PhobosFramework_MachinePartGoingOut".Translate().Resolve()
                : part.working < 1f ? "PhobosFramework_MachinePartGives".Translate(part.working.ToStringPercent().Named("WORKING")).Resolve()
                : "PhobosFramework_MachinePartWorn".Translate(part.wear.ToStringPercent().Named("WEAR")).Resolve(),
            Life = part.Health,
            Picture = def.uiIcon,
            Tint = def.uiIconColor,
            Button = (leaving >= 0 ? "PhobosFramework_MachinePartKeep".Translate() : "PhobosFramework_MachinePartTakeOut".Translate()).Resolve(),
            Tip = Mouse.IsOver(cell)
                ? Adds(kit, def) + "\n" + "PhobosFramework_MachinePartWear".Translate(part.wear.ToStringPercent().Named("WEAR"), part.working.ToStringPercent().Named("WORKING")).Resolve()
                    + "\n\n" + def.description
                : null,
        };
        if (KitSlots.Draw(cell, slot) == KitSlotAct.Button)
        {
            if (leaving >= 0) machine.CancelOrder(leaving);
            else machine.OrderTakeOut(index);
            Changed();
        }
        else if (leaving < 0) Point(KitSlots.ButtonOf(cell), def, takeOut: true);
    }

    void OrderSlot(IMachinePartKit kit, Rect cell, int order, ThingDef def)
    {
        var slot = new KitSlot(def.LabelCap, KitSlotState.Ordered)
        {
            Gives = Adds(kit, def),
            Words = (machine.PartOrders[order].brought ? "PhobosFramework_MachinePartBrought".Translate() : "PhobosFramework_MachinePartOrdered".Translate()).Resolve(),
            Picture = def.uiIcon,
            Tint = def.uiIconColor,
            Button = "PhobosFramework_MachinePartCancel".Translate(),
            Tip = Mouse.IsOver(cell) ? Adds(kit, def) + "\n\n" + def.description : null,
        };
        if (KitSlots.Draw(cell, slot) != KitSlotAct.Button) return;
        machine.CancelOrder(order);
        Changed();
    }

    /// <summary>
    /// The order that will take this part out, or -1. An order names a kind of part, and the most worn of that kind comes out first
    /// (<see cref="CompPhobosMachine.TakeOutPart"/>): so many orders mark the so many most worn, not every one of the kind.
    /// </summary>
    int LeavingOrder(int index)
    {
        IReadOnlyList<MachinePart> parts = machine.Parts;
        MachinePart part = parts[index];
        int before = 0;
        for (int i = 0; i < parts.Count; i++)
        {
            if (i != index && parts[i].def == part.def && parts[i].role == part.role && (parts[i].wear > part.wear || (parts[i].wear == part.wear && i < index))) before++;
        }
        IReadOnlyList<MachinePartOrder> orders = machine.PartOrders;
        for (int o = 0; o < orders.Count; o++)
        {
            if (orders[o].takeOut == part.def && orders[o].role == part.role && before-- == 0) return o;
        }
        return -1;
    }

    string Adds(IMachinePartKit kit, ThingDef def)
    {
        if (!adds.TryGetValue(def, out string? words)) adds[def] = words = kit.Adds(def);
        return words;
    }

    // ---- The parts in the stores ----

    void Store(IMachinePartKit kit, Rect rect)
    {
        KitRows.SectionBar(rect, null, "PhobosFramework_MachinePartsStore".Translate());
        float top = rect.y + KitRows.SectionHeight + 4f;
        if (chosen != null)
        {
            var line = new Rect(rect.x, top, rect.width, 24f);
            const float allWidth = 80f;
            KitText.Cut(new Rect(line.x + 6f, line.y, line.width - allWidth - 14f, line.height),
                "PhobosFramework_MachinePartsShowing".Translate(kit.RoleLabel(chosen).Named("ROLE")).Resolve(), GameFont.Small, KitColours.Planned);
            if (Widgets.ButtonText(new Rect(line.xMax - allWidth, line.y, allWidth, line.height), "PhobosFramework_MachinePartsShowAll".Translate()))
            {
                Choose(null);
                return;
            }
            top = line.yMax + 6f;
        }
        Rect view = storeScroll.Begin(new Rect(rect.x, top, rect.width, rect.yMax - top));
        float y = 0f;
        bool any = false;
        foreach (StoreGroup group in store)
        {
            if (chosen != null && group.Role != chosen) continue;
            any = true;
            if (chosen == null)
            {
                KitText.Cut(new Rect(4f, y, view.width - 8f, 20f), kit.RoleLabel(group.Role).CapitalizeFirst(), GameFont.Tiny, KitColours.Quiet);
                y += 21f;
            }
            foreach (StoreItem item in group.Items) y += Card(new Rect(0f, y, view.width, 0f), item) + KitTiles.Gap;
            y += 4f;
        }
        if (!any)
        {
            string words = chosen != null
                ? "PhobosFramework_MachinePartsStoreNone".Translate(kit.RoleLabel(chosen).Named("ROLE")).Resolve()
                : (storeKinds > 0 ? "PhobosFramework_MachinePartsStoreOthers".Translate() : "PhobosFramework_MachinePartsStoreEmpty".Translate()).Resolve();
            y += KitText.Quiet(new Rect(4f, y + 4f, view.width - 8f, 0f), words) + 8f;
        }
        storeScroll.End(y);
    }

    /// <summary>One kind of part in the stores: its picture, how many, what it adds, and the button to fit one or why not, all in full. Returns its height.</summary>
    float Card(Rect at, StoreItem item)
    {
        float x = at.x + CardInset + CardPicture + 8f, wide = at.xMax - x - CardInset;
        float wordsWide = wide - FitWidth - 8f, addsTall, reason = 0f;
        using (new TextBlock(GameFont.Tiny))
        {
            addsTall = Text.CalcHeight(item.Adds, wordsWide);
            if (item.Refused != null) reason = Text.CalcHeight(item.Refused, wordsWide);
        }
        float height = CardInset * 2f + Mathf.Max(CardPicture, 21f + addsTall + reason);
        var card = new Rect(at.x, at.y, at.width, height);
        if (!storeScroll.InView(card.y, height)) return height;

        bool refused = item.Refused != null;
        Widgets.DrawBoxSolid(card, CardFill);
        Widgets.DrawHighlightIfMouseover(card);
        var well = new Rect(card.x + CardInset, card.y + CardInset, CardPicture, CardPicture);
        Widgets.DrawBoxSolid(well, WellFill);
        Color ink = item.Def.uiIconColor;
        GUI.color = refused ? new Color(ink.r, ink.g, ink.b, ink.a * 0.5f) : ink;
        GUI.DrawTexture(well.ContractedBy(3f), KitIcons.Or(item.Def.uiIcon), ScaleMode.ScaleToFit);
        GUI.color = Color.white;

        string count = "x" + item.Count;
        float countWide;
        using (new TextBlock(GameFont.Small)) countWide = Text.CalcSize(count).x + 2f;
        KitText.Cut(new Rect(x, card.y + CardInset - 1f, wide - countWide - 6f, 22f), item.Def.LabelCap, GameFont.Small, refused ? KitColours.Quiet : Color.white, tip: false);
        KitText.Cut(new Rect(card.xMax - CardInset - countWide, card.y + CardInset - 1f, countWide, 22f), count, GameFont.Small, KitColours.Quiet, TextAnchor.MiddleRight, tip: false);
        KitText.Quiet(new Rect(x, card.y + CardInset + 21f, wordsWide, addsTall), item.Adds, GameFont.Tiny);
        if (item.Refused is { } why)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, KitColours.Caution)) Widgets.Label(new Rect(x, card.y + CardInset + 21f + addsTall, wordsWide, reason), why);
        }
        if (Mouse.IsOver(card)) TooltipHandler.TipRegion(card, "<b>" + item.Def.LabelCap + "</b>\n" + item.Adds + "\n\n" + item.Def.description);
        if (KitButtons.Act(new Rect(card.xMax - CardInset - FitWidth, card.yMax - CardInset - FitHeight, FitWidth, FitHeight), "PhobosFramework_MachinePartFit".Translate(), item.Refused))
        {
            machine.OrderFit(item.Def);
            Changed();
        }
        // One that may not be fitted has nothing to show but its reason.
        if (!refused) Point(card, item.Def, takeOut: false);
        return height;
    }

    // ---- What the player does ----

    void Point(Rect at, ThingDef part, bool takeOut)
    {
        if (Event.current.type == EventType.Repaint && Mouse.IsOver(at)) pointing = (part, takeOut);
    }

    void Choose(string? role)
    {
        chosen = role;
        storeScroll.ToTop();
    }

    /// <summary>An order was given or dropped: everything is read again at the next frame.</summary>
    void Changed() => refreshed = -9999;
}
