using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The look at the move off RimPacts (Radio 0.439.0; MV1, "a look first"): what moving the save would carry and what it would lose, before anything moves.
/// Presentation only: the look is <see cref="RimPactsMove.Look"/>, read once when the window opens; its lines are worded then, not every frame.
/// </summary>
public class Dialog_PhobosRimPactsLook : KitDialog
{
    const float LineHeight = 22f, HeadingHeight = 30f;

    readonly KitScroll scroll = new();
    readonly List<(string Text, bool Heading)> lines = new();
    readonly List<float> heights = new();
    float measuredWidth = -1f;
    readonly bool worldWar;
    readonly string? refused;

    protected override Vector2 WantedSize => new(860f, 700f);

    protected override string? Title => "PhobosRadioMove_Title".Translate();

    public Dialog_PhobosRimPactsLook()
    {
        MoveLook look = RimPactsMove.Look();
        Word(look);
        worldWar = look.worldWar != null;
        refused = RimPactsMove.MoveRefusal(look);
    }

    void Heading(string key) => lines.Add((key.Translate().Resolve(), true));

    void Line(TaggedString text) => lines.Add(("• " + text.Resolve(), false));

    static string Names(IEnumerable<Faction> factions) => string.Join(", ", factions.Select(static f => f.Name));

    static string Days(int ends) => Mathf.Max(0f, (ends - Find.TickManager.TicksGame) / (float)GenDate.TicksPerDay).ToString("0");

    void Word(MoveLook look)
    {
        lines.Add(("PhobosRadioMove_Intro".Translate().Resolve(), false));
        if (look.Problems.Count > 0)
        {
            Heading("PhobosRadioMove_ProblemsHeading");
            Line("PhobosRadioMove_Problems".Translate(string.Join(", ", look.Problems).Named("NAMES")));
        }

        Heading("PhobosRadioMove_ClientHeading");
        if (look.client is not { } client) Line("PhobosRadioMove_NoClient".Translate());
        else
        {
            Line("PhobosRadioMove_Client".Translate(client.Name.Named("NAME"), (look.tier + 1).Named("TIER"),
                (look.ourDef?.label ?? "?").Named("OURS"), look.towns.Count.Named("COUNT"), string.Join(", ", look.towns.Select(static t => t.Label)).Named("TOWNS")));
            if (look.governor is { } governor)
                Line((look.governorAway ? "PhobosRadioMove_GovernorAway" : "PhobosRadioMove_Governor").Translate(governor.LabelShort.Named("PAWN")));
            else if (look.standIn is { } standIn) Line("PhobosRadioMove_StandIn".Translate(standIn.LabelShort.Named("PAWN")));
            else Line("PhobosRadioMove_NoLeader".Translate());
            if (look.settlers > 0) Line("PhobosRadioMove_Settlers".Translate(look.settlers.Named("COUNT")));
            foreach (MoveWork work in look.works)
                Line(work.ours != null
                    ? "PhobosRadioMove_Work".Translate(work.label.Named("WORK"), work.level.Named("LEVEL"), work.ours.label.Named("OURS"),
                        string.Join(", ", work.towns.Select(static t => t.Label)).Named("TOWNS"))
                    : "PhobosRadioMove_WorkRefund".Translate(work.label.Named("WORK"), work.level.Named("LEVEL"), work.refund.Named("SILVER")));
            if (look.Refund > 0) Line("PhobosRadioMove_RefundSum".Translate(look.Refund.Named("SILVER")));
            if (look.worksUnderway > 0) Line("PhobosRadioMove_WorksUnderway".Translate(look.worksUnderway.Named("COUNT")));
        }

        Heading("PhobosRadioMove_WarsHeading");
        if (look.wars.Count == 0) Line("PhobosRadioMove_NoWars".Translate());
        foreach (var (a, b, _) in look.wars) Line("PhobosRadioMove_War".Translate(a.Name.Named("FIRST"), b.Name.Named("SECOND")));
        foreach (var (a, b, ends) in look.truces) Line("PhobosRadioMove_Truce".Translate(a.Name.Named("FIRST"), b.Name.Named("SECOND"), Days(ends).Named("DAYS")));
        foreach (var (a, b) in look.alliances) Line("PhobosRadioMove_Alliance".Translate(a.Name.Named("FIRST"), b.Name.Named("SECOND")));

        Heading("PhobosRadioMove_TreatiesHeading");
        if (look.treaties.Count == 0) Line("PhobosRadioMove_NoTreaties".Translate());
        else lines.Add(("PhobosRadioMove_TreatiesKept".Translate(look.treaties.Count.Named("COUNT")).Resolve(), false));
        foreach (MoveTreaty treaty in look.treaties)
            Line(treaty.ends < 0
                ? "PhobosRadioMove_Treaty".Translate(treaty.label.CapitalizeFirst().Named("TREATY"), (treaty.faction?.Name ?? "?").Named("WITH"))
                : "PhobosRadioMove_TreatyEnds".Translate(treaty.label.CapitalizeFirst().Named("TREATY"), (treaty.faction?.Name ?? "?").Named("WITH"), Days(treaty.ends).Named("DAYS")));

        Heading("PhobosRadioMove_WorldWarHeading");
        if (look.worldWar is not { } war) Line("PhobosRadioMove_NoWorldWar".Translate());
        else
        {
            Line("PhobosRadioMove_Bloc".Translate(war.firstName.Named("NAME"), (war.firstLeader?.Name ?? "?").Named("LEADER"), war.first.Count.Named("COUNT"),
                Names(war.first).Named("MEMBERS")));
            Line("PhobosRadioMove_Bloc".Translate(war.secondName.Named("NAME"), (war.secondLeader?.Name ?? "?").Named("LEADER"), war.second.Count.Named("COUNT"),
                Names(war.second).Named("MEMBERS")));
            Line(war.colonySide is 1 or 2
                ? "PhobosRadioMove_ColonySide".Translate((war.colonySide == 1 ? war.firstName : war.secondName).Named("NAME"))
                : "PhobosRadioMove_ColonyOut".Translate());
            Line("PhobosRadioMove_Occupied".Translate(war.OccupiedCount.Named("COUNT"),
                string.Join(", ", war.occupied.Select(static o => o.Holder.Name + " " + o.Towns)).Named("HOLDERS")));
            Line("PhobosRadioMove_GoodwillKept".Translate(war.goodwillKept.Named("COUNT")));
            Line("PhobosRadioMove_KeepOrEnd".Translate());
        }

        Heading("PhobosRadioMove_LostHeading");
        foreach (var (faction, people) in look.mercenaries) Line("PhobosRadioMove_Mercenaries".Translate(faction.Name.Named("NAME"), people.Named("COUNT")));
        foreach (var (def, people) in look.marks) Line("PhobosRadioMove_Mark".Translate(def.LabelCap.Named("MARK"), people.Named("COUNT")));
        Line("PhobosRadioMove_NotCarried".Translate(look.plans.Named("PLANS"), look.warRecords.Named("RECORDS")));
    }

    const float FootHeight = 40f;

    protected override void DrawBody(Rect whole, Rect window)
    {
        var body = new Rect(whole.x, whole.y, whole.width, whole.height - FootHeight - 6f);
        DrawFoot(new Rect(whole.x, whole.yMax - FootHeight, whole.width, FootHeight));
        float width = body.width - 20f;
        if (!Mathf.Approximately(width, measuredWidth))
        {
            measuredWidth = width;
            heights.Clear();
            using (new TextBlock(GameFont.Small))
                foreach (var (text, heading) in lines) heights.Add(heading ? HeadingHeight : Mathf.Max(LineHeight, Text.CalcHeight(text, width - 12f) + 2f));
        }
        Rect view = scroll.Begin(body);
        float y = 0f;
        for (int i = 0; i < lines.Count; i++)
        {
            float height = heights[i];
            if (scroll.InView(y, height))
            {
                var (text, heading) = lines[i];
                if (heading)
                    using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(0f, y + 4f, view.width, height), text);
                else
                    using (new TextBlock(GameFont.Small)) Widgets.Label(new Rect(12f, y, view.width - 12f, height), text);
            }
            y += height;
        }
        scroll.End(y);
    }

    /// <summary>The move's one button (MV7), or two where there is a World War to keep or end; a refusal is shown beside them and said on a press.</summary>
    void DrawFoot(Rect foot)
    {
        float buttonWidth = 260f;
        float x = foot.xMax - buttonWidth;
        if (worldWar)
        {
            if (ClientsPage.Button(new Rect(x, foot.y, buttonWidth, foot.height), "PhobosRadioMove_GoEnd".Translate(), ClientIcons.WorldWarSides, refused, null))
                Ask(WorldWarCarry.End);
            x -= buttonWidth + 10f;
            if (ClientsPage.Button(new Rect(x, foot.y, buttonWidth, foot.height), "PhobosRadioMove_GoKeep".Translate(), ClientIcons.WorldWarSides, refused, null))
                Ask(WorldWarCarry.Keep);
        }
        else if (ClientsPage.Button(new Rect(x, foot.y, buttonWidth, foot.height), "PhobosRadioMove_Go".Translate(), ClientIcons.Move, refused, null))
            Ask(WorldWarCarry.Keep);
        if (refused != null)
            using (new TextBlock(GameFont.Tiny, KitColours.Quiet))
            using (new TextBlock(TextAnchor.MiddleLeft))
                Widgets.Label(new Rect(foot.x, foot.y, x - foot.x - 10f, foot.height), refused);
    }

    /// <summary>Asks before the move; a refused move never gets here, as <see cref="ClientsPage.Button"/> says the refusal on its press.</summary>
    void Ask(WorldWarCarry carry)
    {
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosRadioMove_Confirm".Translate(), () => Made(carry), destructive: true));
    }

    void Made(WorldWarCarry carry)
    {
        if (RimPactsMove.Move(carry, out string? why) is not { } done)
        {
            Messages.Message(why ?? "", MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Close();
        TaggedString text = "PhobosRadioMove_Done".Translate();
        if (done.Left.Count > 0) text += "\n\n" + "PhobosRadioMove_DoneLeft".Translate(string.Join(", ", done.Left).Named("NAMES"));
        Find.WindowStack.Add(new Dialog_MessageBox(text, "PhobosRadioMove_Save".Translate(), () => Find.WindowStack.Add(new Dialog_SaveFileList_Save()),
            "Close".Translate()));
    }
}
