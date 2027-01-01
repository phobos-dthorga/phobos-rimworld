using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Medical.Care;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>The Healthcare page (Medical 0.64.0), as its window draws it, less the window's own frame. Every person and figure is made up.</summary>
public sealed class CareScenes : IScenes
{
    /// <summary>The window's 1200 by 820, less the game's margin.</summary>
    static readonly Vector2 Size = new(1164f, 784f), Small = new(900f, 620f);

    public void Add(SceneList scenes)
    {
        scenes.Part("care-all", "The Healthcare page as it opens, with a group of the player's own", Size, rect => Draw(rect, Sheet() with { Lines = Everybody(true) }));
        scenes.Part("care-cell", "One cell chosen: its answers, and who waits there", Size, rect => Draw(rect, Sheet() with
        {
            Row = 1, Column = 3,
            Chosen = new CareChosenFace(Cell("Your colonists", "neural stack"), null, new[] { Answer("PhobosTriage_StackNo", false), Answer("PhobosTriage_StackYes", true) }, "PhobosCare_HintStackYes".Translate()),
            Lines = Everybody(false),
        }));
        scenes.Part("care-cell-group", "A group with no answer of its own, the keyboard on another answer", Size, rect => Draw(rect, Sheet() with
        {
            Row = 0, Column = 0, Focus = 2,
            Chosen = new CareChosenFace(Cell("Fighters", "operations"), null, new[]
            {
                new CareAnswerFace(As("PhobosTriage_AuthorityLifeSaving"), true), Answer("PhobosTriage_AuthorityNone", false), Answer("PhobosTriage_AuthorityLifeSaving", false),
                Answer("PhobosTriage_AuthorityLifeSavingAndCrippling", false), Answer("PhobosTriage_AuthorityAnyRepair", false),
            }, "PhobosCare_HintOpLife".Translate()),
            Nobody = "PhobosCare_Nobody".Translate(),
        }));
        scenes.Part("care-cell-parts", "Grade of part, which does nothing while no new parts are given", Size, rect => Draw(rect, Sheet() with
        {
            Row = 3, Column = 2,
            Chosen = new CareChosenFace(Cell("Your slaves", "grade of part"), null, new[]
            {
                Answer("PhobosTriage_PartGradeMakeshift", false), Answer("PhobosTriage_PartGradeProsthetic", true), Answer("PhobosTriage_PartGradeBionic", false), Answer("PhobosTriage_PartGradeArchotech", false),
            }, "PhobosCare_HintGrade".Translate(), "PhobosCare_BarredNow".Translate("PhobosCare_BarredNoParts".Translate().Named("WHY")).Resolve()),
            Nobody = "PhobosCare_NotCounted".Translate(),
        }));
        scenes.Part("care-row-group", "A group of the player's own", Size, rect => Draw(rect, Sheet() with
        {
            Row = 0,
            Chosen = new CareChosenFace("Fighters", "14", Hint: "PhobosCare_HintGroup".Translate(), Buttons: new[]
            {
                Button("PhobosCare_SelectPeople", CareAct.SelectPeople), Button("PhobosCare_ChangePeople", CareAct.ChangePeople), Button("PhobosCare_Sooner", CareAct.Sooner, "PhobosCare_AlreadyFirst".Translate()),
                Button("PhobosCare_Later", CareAct.Later), Button("PhobosCare_Rename", CareAct.Rename), Button("PhobosCare_Remove", CareAct.Remove),
            }),
            Lines = Everybody(true).Take(2).ToList(),
        }));
        scenes.Part("care-new", "Making a group: who is in it", Size, rect => Draw(rect, Sheet() with
        {
            Picks = new[] { Pick("PhobosCare_PickSelected", 9), Pick("PhobosCare_PickDrafted", 18), Pick("PhobosCare_PickDoctors", 6), Pick("PhobosCare_PickWears", 23, "Soldier"), Pick("PhobosCare_PickWears", 31, "Worker"),
                Pick("PhobosCare_PickKeptTo", 11, "The north farms and everything beyond the river"), Pick("PhobosCare_PickEveryone", 47) },
        }));
        scenes.Part("care-new-people", "Making a group: unticking whoever does not belong", Size, rect => Draw(rect, Sheet() with
        {
            Chosen = new CareChosenFace("PhobosCare_TickNew".Translate("Soldier".Named("GROUP")).Resolve(), "22", Buttons: new[] { Button("PhobosCare_Make", CareAct.Done), Button("PhobosCare_Back", CareAct.Back) }),
            Ticks = Enumerable.Range(0, 23).Select(i => new CareTickFace(People[i % People.Length] + (i >= People.Length ? " " + (i / People.Length + 1) : ""), i != 4,
                i == 2 ? "PhobosCare_FromGroup".Translate("Doctors".Named("GROUP")).Resolve() : i == 7 ? "PhobosCare_NoteSlave".Translate().Resolve() : null)).ToList(),
        }));
        scenes.Part("care-small-screen", "A small screen, five groups, the doctors switched off", Small, rect => Draw(rect, Sheet(5) with
        {
            News = "PhobosCare_Off".Translate("PhobosTriage_SettingEnabled".Translate().Named("SETTING")).Resolve(), Lines = Everybody(true),
        }));
        scenes.Part("care-back", "Brought back, with who is coming back", Size, rect => Draw(rect, WithBack(Sheet()) with
        {
            Row = 1, Column = 4, ListTitle = "PhobosBack_List".Translate(), Lines = Dead(),
            Chosen = new CareChosenFace(Cell("Your colonists", "brought back"), null, new[] { Answer("PhobosBack_AnswerNever", false), Answer("PhobosBack_AnswerAsk", false), Answer("PhobosBack_AnswerYes", true) },
                "PhobosBack_HintYes".Translate() + " " + "PhobosBack_Have".Translate(13.Named("COUNT"), 41.Named("ALL"))),
        }));
        scenes.Part("care-back-nobody", "Brought back, with nobody dead, on a small screen", Small, rect => Draw(rect, WithBack(Sheet()) with
        {
            Row = 1, Column = 4, ListTitle = "PhobosBack_List".Translate(), Nobody = "PhobosBack_Nobody".Translate(),
            Chosen = new CareChosenFace(Cell("Your colonists", "brought back"), null, new[] { Answer("PhobosBack_AnswerNever", true), Answer("PhobosBack_AnswerAsk", false), Answer("PhobosBack_AnswerYes", false) },
                "PhobosBack_HintNever".Translate()),
        }));
        scenes.Part("care-first-reading", "The moment it opens, before the first reading", Size, rect => Draw(rect, Sheet(0, read: false) with { Nobody = "PhobosCare_Counting".Translate() }));
    }

    static readonly string[] People = { "Aster", "Bramble", "Cole", "Delphine", "Emeric", "Fathom", "Gwen", "Halvard", "Isolde", "Jun" };

    static string As(string key) => "PhobosCare_AsColonists".Translate(key.Translate().Named("ANSWER")).Resolve();
    static string Cell(string who, string order) => "PhobosCare_CellTitle".Translate(who.Named("WHO"), order.Named("ORDER")).Resolve();
    static CareAnswerFace Answer(string key, bool chosen) => new(key.Translate(), chosen);
    static CareButtonFace Button(string key, CareAct act, string? refused = null) => new(key.Translate(), act, Refused: refused);
    static CareButtonFace Pick(string key, int count, string? name = null) =>
        new(name == null ? key.Translate(count.Named("COUNT")).Resolve() : key.Translate(name.Named("NAME"), count.Named("COUNT")).Resolve(), CareAct.Pick);
    static string Wait(int count) => count == 1 ? "PhobosCare_WaitsOne".Translate() : "PhobosCare_WaitsMany".Translate(count.Named("COUNT"));

    static List<CareLineFace> Everybody(bool withOrder)
    {
        string? stack = withOrder ? "Neural stack" : null;
        var lines = new List<CareLineFace>
        {
            new(CareState.NeedsYou, 1, "PhobosCare_WhyNoOtherDoctor".Translate(), stack),
            new(CareState.Waits, 27, "PhobosCare_WhyNext".Translate(2.Named("COUNT")), stack),
            new(CareState.Waits, 3, "PhobosCare_WhyHealing".Translate(), stack),
            new(CareState.InHand, 2, "PhobosCare_WhyOrdered".Translate(), stack),
            new(CareState.LeftOut, 2, "PhobosCare_WhyBelief".Translate(), stack),
            new(CareState.LeftOut, 1, "PhobosCare_WhyOwnAnswer".Translate(), stack),
        };
        if (withOrder) lines.Insert(0, new CareLineFace(CareState.NeedsYou, 1, "PhobosTriage_RefusalItem".Translate(), "Operations"));
        return lines;
    }

    static CareFace Sheet(int groups = 1, bool read = true)
    {
        string life = "PhobosTriage_AuthorityLifeSaving".Translate(), never = "PhobosTriage_AuthorityNone".Translate(), off = "PhobosTriage_PartsOff".Translate(),
            none = "PhobosCare_BarredNoParts".Translate(), prosthetic = "PhobosTriage_PartGradeProsthetic".Translate(), no = "PhobosTriage_StackNo".Translate(), yes = "PhobosTriage_StackYes".Translate();
        var rows = new List<CareRowFace>();
        for (int i = 0; i < groups; i++)
            rows.Add(new CareRowFace(i == 0 ? "Fighters" : i == 1 ? "Everybody north of the river" : "Group " + (i + 1), i == 0 ? "PhobosCare_CountAway".Translate(14.Named("COUNT"), 1.Named("AWAY")).Resolve() : "3", true, new CareCellFace[]
            {
                new(As("PhobosTriage_AuthorityLifeSaving"), Dim: true), new("PhobosTriage_PartsUpgrades".Translate()), new("PhobosTriage_PartGradeBionic".Translate()),
                new(As("PhobosTriage_StackYes"), Dim: true, Waits: Wait(5)),
            }));
        string Count(int count) => read ? count.ToString() : "";
        rows.Add(new CareRowFace("PhobosTriage_GroupColonists".Translate(), Count(41), false, new CareCellFace[]
            { new(life, Waits: read ? Wait(1) : null, NeedsYou: read), new("PhobosTriage_PartsFailing".Translate()), new(prosthetic), new(yes, Waits: read ? Wait(31) : null, NeedsYou: read) }));
        rows.Add(new CareRowFace("PhobosCare_Staying".Translate(), Count(2), false, new CareCellFace[] { new(life), new("PhobosTriage_PartsOn".Translate()), new(prosthetic), new(no) }));
        rows.Add(new CareRowFace("PhobosTriage_GroupSlaves".Translate(), Count(6), false, new CareCellFace[] { new(life), new(off), new(none, Dim: true), new(no) }));
        rows.Add(new CareRowFace("PhobosTriage_GroupPrisoners".Translate(), Count(4), false, new CareCellFace[] { new(life), new(off), new(none, Dim: true), new(no) }));
        rows.Add(new CareRowFace("PhobosTriage_GroupGuests".Translate(), Count(0), false, new CareCellFace[] { new(never), new(off), new(none, Dim: true), new(no) }));
        string counting = "PhobosCare_Counting".Translate();
        return new CareFace(new CareColumnFace[]
        {
            new("Operations", read ? Wait(1) : counting), new("New parts", null), new("Grade of part", null),
            new("Neural stack", read ? "PhobosCare_StandsStock".Translate(Wait(36).Named("WAITS"), 12.Named("COUNT")).Resolve() : counting),
        }, rows)
        {
            Read = read ? "PhobosCare_Read".Translate("Amber Eyrie".Named("MAP"), 14.Named("HOUR")).Resolve() : "PhobosCare_Reading".Translate("Amber Eyrie".Named("MAP")).Resolve(),
            Undo = read ? Cell("Your slaves", "new parts") : null,
            News = read ? "PhobosCare_ShortOf".Translate(24.Named("COUNT"), "neural stacks".Named("ITEM")).Resolve() + " " + "PhobosCare_NeedsMany".Translate(2.Named("COUNT")).Resolve() : "",
            NewsNeedsYou = read,
        };
    }

    /// <summary>The sheet with the fifth column beside it.</summary>
    static CareFace WithBack(CareFace face) => face with
    {
        Columns = face.Columns.Append(new CareColumnFace("Brought back", Wait(4))).ToList(),
        Rows = face.Rows.Select((row, i) => row with { Cells = row.Cells.Append(i == 1 ? new CareCellFace("PhobosBack_AnswerYes".Translate(), Waits: Wait(4), NeedsYou: true)
            : i == 0 ? new CareCellFace(As("PhobosBack_AnswerYes"), Dim: true) : new CareCellFace("PhobosBack_AnswerNever".Translate())).ToList() }).ToList(),
    };

    static List<CareLineFace> Dead()
    {
        CareLineFace One(CareState state, string name, string why) => new(state, 1, "PhobosBack_Line".Translate(name.Named("NAME"), why.Named("WHY")).Resolve(), One: true);
        return new List<CareLineFace>
        {
            One(CareState.NeedsYou, "Aster", "PhobosBack_WhyNoCarefulDoctor".Translate(8.Named("LEVEL"))),
            One(CareState.NeedsYou, "Halvard", "PhobosBack_WhyShort".Translate(40.Named("COUNT"), "neutroamine".Named("ITEM"))),
            One(CareState.Waits, "Bramble", "PhobosBack_WhyGestatorsBusy".Translate()),
            One(CareState.InHand, "Delphine", "PhobosBack_WhyMending".Translate("19 hours".Named("TIME"))),
            One(CareState.LeftOut, "Emeric", "PhobosBack_WhyRests".Translate()),
        };
    }

    static void Draw(Rect rect, CareFace face)
    {
        const float titleRoom = 118f;
        var board = new CareBoard();
        Rect body = KitText.Title(rect, "PhobosCare_Title".Translate(), rect.width - titleRoom);
        board.DrawTop(new Rect(rect.x + titleRoom, rect.y, rect.width - titleRoom - KitText.CloseXRoom, KitText.TitleHeight), face, (_, _, _) => { });
        board.Draw(body, face, (_, _, _) => { });
    }
}
