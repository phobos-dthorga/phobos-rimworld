using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The towns the colony holds when a World War ends (Radio 0.425.0; WW7, the owner's card of 12 Dec 2026: "Victor keeps; you choose yours"). Each is
/// handed to the colony's nearest client, to the nearest ally of its bloc, or given back to its owner; never made a home of the colony's. Presentation
/// only: each button is one call of <see cref="WorldWarKeeper.Settle"/>. What each row names is worked out when the list changes, not every frame.
/// </summary>
public class Dialog_PhobosWarTowns : KitDialog
{
    const float RowHeight = 30f, ButtonWidth = 150f, Gap = 6f;

    readonly KitScroll scroll = new();
    List<(Settlement Town, string Owner, string? Client, string? Ally)> rows = new();

    protected override Vector2 WantedSize => new(820f, 640f);

    protected override string? Title => "PhobosRadioWar_TownsTitle".Translate();

    public Dialog_PhobosWarTowns() => Rebuild();

    void Rebuild() => rows = WorldWarKeeper.Waiting().Select(static town => (town, town.Faction?.Name ?? "", ClientStates.NearestClient(town)?.Name,
        WorldWarKeeper.NearestAlly(town)?.Name)).ToList();

    protected override void DrawBody(Rect body, Rect whole)
    {
        float y = body.y;
        using (new TextBlock(GameFont.Tiny, KitColours.Quiet))
            Widgets.Label(new Rect(body.x, y, body.width, 40f), "PhobosRadioWar_TownsIntro".Translate(rows.Count.Named("COUNT")));
        y += 42f;
        // The same word for every town at once.
        float x = body.x;
        foreach (WarTownChoice choice in new[] { WarTownChoice.Client, WarTownChoice.Ally, WarTownChoice.Back })
        {
            string? refused = rows.Count == 0 ? "PhobosRadioWar_NoneWaiting".Translate().Resolve() : null;
            if (KitButtons.Act(new Rect(x, y, 200f, RowHeight), AllLabel(choice), refused))
            {
                int settled = WorldWarKeeper.SettleAll(choice);
                Messages.Message("PhobosRadioWar_AllSettled".Translate(settled.Named("COUNT")), MessageTypeDefOf.NeutralEvent, historical: false);
                Rebuild();
            }
            x += 200f + Gap;
        }
        y += RowHeight + 10f;
        Rect view = scroll.Begin(new Rect(body.x, y, body.width, body.yMax - y));
        float rowY = 0f;
        for (int i = 0; i < rows.Count; i++, rowY += RowHeight + 2f)
        {
            if (!scroll.InView(rowY, RowHeight)) continue;
            var (town, owner, client, ally) = rows[i];
            var row = new Rect(0f, rowY, view.width, RowHeight);
            KitRows.Row(row, i);
            float buttons = 3 * (ButtonWidth + Gap);
            using (new TextBlock(TextAnchor.MiddleLeft))
                Widgets.Label(new Rect(row.x + 6f, row.y, row.width - buttons - 12f, row.height),
                    "PhobosRadioWar_TownRow".Translate(town.LabelCap.Named("TOWN"), owner.Named("OWNER")).Resolve().Truncate(row.width - buttons - 12f));
            float bx = row.xMax - buttons;
            if (Choice(new Rect(bx, row.y + 2f, ButtonWidth, RowHeight - 4f), town, WarTownChoice.Client,
                    client == null ? "PhobosRadioWar_ToClientNone".Translate() : "PhobosRadioWar_ToClient".Translate(client.Named("TO")))) break;
            bx += ButtonWidth + Gap;
            if (Choice(new Rect(bx, row.y + 2f, ButtonWidth, RowHeight - 4f), town, WarTownChoice.Ally,
                    ally == null ? "PhobosRadioWar_ToAllyNone".Translate() : "PhobosRadioWar_ToAlly".Translate(ally.Named("TO")))) break;
            bx += ButtonWidth + Gap;
            if (Choice(new Rect(bx, row.y + 2f, ButtonWidth, RowHeight - 4f), town, WarTownChoice.Back, "PhobosRadioWar_GiveBack".Translate(owner.Named("OWNER")))) break;
        }
        scroll.End(rowY);
        if (rows.Count == 0) Close();
    }

    /// <summary>One row's button; true when pressed, so the list is worked out again.</summary>
    bool Choice(Rect button, Settlement town, WarTownChoice choice, string label)
    {
        if (!KitButtons.Act(button, label.Truncate(button.width - 8f), WorldWarKeeper.SettleRefusal(town, choice), label)) return false;
        WorldWarKeeper.Settle(town, choice);
        Rebuild();
        return true;
    }

    static string AllLabel(WarTownChoice choice) => choice switch
    {
        WarTownChoice.Client => "PhobosRadioWar_AllToClients".Translate(),
        WarTownChoice.Ally => "PhobosRadioWar_AllToAllies".Translate(),
        _ => "PhobosRadioWar_AllBack".Translate(),
    };
}
