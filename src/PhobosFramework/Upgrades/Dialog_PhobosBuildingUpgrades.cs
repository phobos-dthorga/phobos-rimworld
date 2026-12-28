using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Upgrades;

/// <summary>
/// A building's upgrades, in the game's own style (D'thorga Framework 0.210.0): each one it can take, what it does and costs, whether it is
/// fitted, under way or why it cannot be ordered, with the button that goes with it. Presentation only: every button is one call to
/// <see cref="BuildingUpgrades"/>, and a button that cannot be pressed says why.
/// <para>Since 0.353.1 (the owner's report of 27 Nov 2026: pressing Fit "feels like nothing has happened") an order shows at once: the game's
/// confirm tick, and the ordered upgrade's card highlighted, named as ordered, with what it waits for and its own Cancel button.</para>
/// </summary>
public class Dialog_PhobosBuildingUpgrades : KitDialog
{
    const float RowGap = 8f;
    const float ButtonWidth = 150f;
    const float ButtonHeight = 32f;

    readonly CompPhobosBuildingUpgrades comp;
    /// <summary>The most pixels a cell is drawn at in an upgrade's picture, and the tallest such a picture is (0.416.0, authored).</summary>
    const float MostPixelsACell = 44f, TallestPicture = 190f;
    /// <summary>How large an upgrade's own picture is drawn at the left of its card (0.972.0), and the gap after it: as large as a fitting's in the guide.</summary>
    const float IconSize = 48f, IconGap = 8f;
    /// <summary>How long a worked-out picture and note are kept, in seconds: another upgrade fitted shows soon after.</summary>
    const float KeptSeconds = 1f;
    /// <summary>The soil-like ground a picture stands on, so dark wires and pale masts both show.</summary>
    static readonly Color NoteColour = new(0.72f, 0.88f, 1f), PictureGround = new(0.33f, 0.29f, 0.23f);

    /// <summary>What a card shows besides its words: the building with the upgrade on it, where that looks different, and what it would do to this one.</summary>
    sealed record Shown(List<UpgradePiece>? Pieces, Rect Bounds, List<string> Notes, float Until);

    readonly Dictionary<PhobosBuildingUpgradeDef, Shown> shown = new();
    readonly KitScroll scroll = new();
    /// <summary>What is ordered, in order (0.884.0).</summary>
    readonly UpgradeQueueView queue;

    public Dialog_PhobosBuildingUpgrades(CompPhobosBuildingUpgrades comp)
    {
        this.comp = comp;
        queue = new UpgradeQueueView(comp.Queue);
        doCloseButton = true;
    }

    protected override Vector2 WantedSize => new(620f, 600f);

    protected override string Title => "PhobosUpgrade_WindowTitle".Translate(comp.parent.LabelCap.Named("BUILDING")).Resolve();

    protected override void DrawBody(Rect inRect, Rect whole)
    {
        if (!comp.parent.Spawned)
        {
            Close();
            return;
        }
        var outer = new Rect(inRect.x, inRect.y, inRect.width, inRect.height - CloseButSize.y - 8f);
        // The colony's list (0.888.0), beside the Close button.
        UpgradeQueues.ListButton(new Rect(inRect.xMax - 170f, inRect.yMax - CloseButSize.y + 4f, 170f, 30f));
        Rect view = scroll.Begin(outer);
        float rowY = queue.Draw(new Rect(0f, 0f, view.width, 0f));
        List<PhobosBuildingUpgradeDef> upgrades = comp.Available;
        for (int i = 0; i < upgrades.Count; i++) rowY += DrawRow(new Rect(0f, rowY, view.width, 0f), upgrades[i]) + RowGap;
        scroll.End(rowY);
        // Test row 1262: the window drawn, for which building and with which upgrades in it; 0.972.0: how many name a picture, and how many of those are there.
        if (Seen.Wants("framework.upgrade-window", comp.parent, comp.parent.def.defName))
            Seen.Note("framework.upgrade-window", comp.parent, string.Join(", ", upgrades.ConvertAll(static def => def.defName)), comp.parent.def.defName, new[]
            {
                new KeyValuePair<string, double>("named", upgrades.Count(static def => !def.iconPath.NullOrEmpty())),
                new KeyValuePair<string, double>("shown", upgrades.Count(static def => def.Icon != null)),
            });
    }

    /// <summary>One upgrade's card; returns the height it took.</summary>
    float DrawRow(Rect at, PhobosBuildingUpgradeDef def)
    {
        Texture2D? icon = def.Icon;
        float indent = icon == null ? 0f : IconSize + IconGap;
        float textWidth = at.width - ButtonWidth - 24f - indent;
        var said = new Rect(at.x + indent, at.y, at.width - indent, 0f);
        bool fitted = comp.Has(def);
        // 0.353.1: the upgrade under way, being fitted or taken off, and what it waits for.
        string? order = comp.Ordered == def ? BuildingUpgrades.OrderLine(comp) : null;
        // 0.884.0: its place in the queue, and what it waits for there.
        int place = order == null ? comp.Queue.PlaceOf(def.defName) : 0;
        if (place > 0) order = QueuedLine(def, place);
        Shown extras = ShownFor(def);
        float words = Mathf.Max(Words(said, def, textWidth, fitted, order, place, extras.Notes, draw: false) + 12f, ButtonHeight + 34f);
        float pixels = extras.Pieces == null ? 0f : Mathf.Min(MostPixelsACell, (at.width - 24f) / extras.Bounds.width, TallestPicture / extras.Bounds.height);
        float picture = extras.Pieces == null ? 0f : extras.Bounds.height * pixels + 18f;
        float height = words + picture;
        var card = new Rect(at.x, at.y, at.width, height);
        Widgets.DrawMenuSection(card);
        if (order != null && place == 0) Widgets.DrawHighlightSelected(card);
        if (icon != null) GUI.DrawTexture(new Rect(at.x + 8f, at.y + 8f, IconSize, IconSize), icon, ScaleMode.ScaleToFit);
        Words(said, def, textWidth, fitted, order, place, extras.Notes, draw: true);
        if (extras.Pieces != null)
        {
            var frame = new Rect(card.x + 6f, card.y + words, card.width - 12f, picture - 6f);
            Widgets.DrawBoxSolid(frame, PictureGround);
            UpgradePicture.Draw(frame, extras.Pieces, extras.Bounds, pixels);
            TooltipHandler.TipRegion(frame, "PhobosUpgrade_PictureTip".Translate(comp.parent.LabelShort.Named("BUILDING")).Resolve());
        }

        var button = new Rect(card.xMax - ButtonWidth - 8f, card.y + 8f, ButtonWidth, ButtonHeight);
        if (order != null)
        {
            if (KitButtons.Act(button, (place > 0 ? "PhobosUpgrade_TakeOutButton" : "PhobosUpgrade_CancelButton").Translate(), null,
                    (place > 0 ? "PhobosUpgrade_TakeOutTip" : "PhobosUpgrade_CancelTip").Translate()))
            {
                BuildingUpgrades.Cancel(comp, def);
                queue.Pressed();
            }
        }
        else if (fitted)
        {
            string? refused = BuildingUpgrades.RemoveRefusal(comp, def);
            if (KitButtons.Act(button, (BuildingUpgrades.WouldWait(comp, def, remove: true) ? "PhobosUpgrade_QueueRemoveButton" : "PhobosUpgrade_RemoveButton").Translate(), refused,
                    "PhobosUpgrade_RemoveTip".Translate(Mathf.RoundToInt(def.refundShare * 100f).Named("PERCENT")).Resolve()))
            {
                BuildingUpgrades.OrderRemoval(comp, def);
                queue.Pressed();
            }
            if (refused != null) KitButtons.Reason(new Rect(button.x, button.yMax + 2f, button.width, 16f), refused);
        }
        else
        {
            string? refused = BuildingUpgrades.Refusal(comp, def);
            bool waits = BuildingUpgrades.WouldWait(comp, def, remove: false);
            if (KitButtons.Act(button, (waits ? "PhobosUpgrade_QueueButton" : "PhobosUpgrade_FitButton").Translate(), refused,
                    (waits ? "PhobosUpgrade_QueueTip" : "PhobosUpgrade_FitTip").Translate(def.CostText.Named("COST")).Resolve()))
            {
                BuildingUpgrades.Order(comp, def);
                queue.Pressed();
            }
            if (refused != null) KitButtons.Reason(new Rect(button.x, button.yMax + 2f, button.width, 16f), refused);
        }
        return height;
    }

    /// <summary>A queued upgrade's place, and what it waits for.</summary>
    string QueuedLine(PhobosBuildingUpgradeDef def, int place)
    {
        string? waits = queue.Lines.Find(line => line.Id == def.defName) is { Waits: true } line ? line.Says : null;
        NamedArgument at = place.Named("PLACE");
        return waits == null ? "PhobosUpgrade_LineQueued".Translate(at).Resolve() : "PhobosUpgrade_LineQueuedWaits".Translate(at, waits.Named("REASON")).Resolve();
    }

    /// <summary>An upgrade's picture and notes, worked out about once a second while the window is open.</summary>
    Shown ShownFor(PhobosBuildingUpgradeDef def)
    {
        if (shown.TryGetValue(def, out Shown? held) && Time.realtimeSinceStartup < held.Until) return held;
        UpgradeView without = UpgradeView.Without(comp, def), with = UpgradeView.With(comp, def);
        List<UpgradePiece>? pieces = UpgradePicture.Of(comp.parent, with);
        if (pieces.SequenceEqual(UpgradePicture.Of(comp.parent, without))) pieces = null;
        List<string> notes = new();
        foreach (ThingComp part in comp.parent.AllComps) if (part is IPhobosUpgradeNote noted && noted.UpgradeNote(def, without, with) is { Length: > 0 } note) notes.Add(note);
        return shown[def] = new Shown(pieces, pieces == null ? default : UpgradePicture.Bounds(pieces), notes, Time.realtimeSinceStartup + KeptSeconds);
    }

    /// <summary>The card's words: measured only, or drawn. Returns their height.</summary>
    float Words(Rect at, PhobosBuildingUpgradeDef def, float width, bool fitted, string? order, int place, List<string> notes, bool draw)
    {
        float x = at.x + 8f;
        float y = at.y + 6f;
        NamedArgument label = def.label.CapitalizeFirst().Named("UPGRADE");
        string name = order != null
            ? (place > 0 ? (fitted ? "PhobosUpgrade_NameQueuedOff" : "PhobosUpgrade_NameQueued") : comp.Removing ? "PhobosUpgrade_NameRemoving" : "PhobosUpgrade_NameOrdered").Translate(label).Resolve()
            : fitted ? "PhobosUpgrade_NameFitted".Translate(label).Resolve() : def.label.CapitalizeFirst();
        y += Line(x, y, width, name, order != null ? PhobosWidgets.Caution : fitted ? PhobosWidgets.Good : Color.white, draw);
        if (order != null) y += Line(x, y, width, order, PhobosWidgets.Caution, draw);
        y += Line(x, y, width, def.description, new Color(1f, 1f, 1f, 0.85f), draw);
        foreach (string note in notes) y += Line(x, y, width, note, NoteColour, draw);
        y += Line(x, y, width, "PhobosUpgrade_Cost".Translate(def.CostText.Named("COST")), KitColours.Quiet, draw);
        if (def.prerequisite != null) y += Line(x, y, width, "PhobosUpgrade_BuildsOn".Translate(def.prerequisite.label.Named("FIRST")), KitColours.Quiet, draw);
        string rivals = DefDatabase<PhobosBuildingUpgradeDef>.AllDefsListForReading.Where(other => other.offered && def.Rival(other)).Select(other => other.label).ToCommaList(emptyIfNone: true);  // The game says "none" for an empty list otherwise.
        if (!rivals.NullOrEmpty()) y += Line(x, y, width, "PhobosUpgrade_InPlaceOf".Translate(rivals.Named("OTHER")), KitColours.Quiet, draw);
        if (def.researchPrerequisite != null)
        {
            y += Line(x, y, width, "PhobosUpgrade_Research".Translate(def.researchPrerequisite.label.Named("RESEARCH")),
                def.Researched ? KitColours.Quiet : PhobosWidgets.Caution, draw);
        }
        if (def.constructionSkill > 0) y += Line(x, y, width, "PhobosUpgrade_Skill".Translate(def.constructionSkill.Named("LEVEL")), KitColours.Quiet, draw);
        return y - at.y;
    }

    /// <summary>A wrapped line in the small font; returns the height it took.</summary>
    static float Line(float x, float y, float width, string text, Color colour, bool draw = true)
    {
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, colour))
        {
            float height = Text.CalcHeight(text, width);
            if (draw) Widgets.Label(new Rect(x, y, width, height), text);
            return height + 1f;
        }
    }
}
