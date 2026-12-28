using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>
/// The kinds that became Defs in Radio 0.583.0 (docs/development/research-letters-and-payback.md, slice rw-s2): an older save's papers, rounds and mail find theirs again, and the
/// Defs do what the code before them did.
/// </summary>
public class OldKindsRuleTests
{
    static readonly XElement Kinds = ShippedDefs.Load("Common", "Defs", "Radio", "JointKinds.xml"), Routes = ShippedDefs.Load("Common", "Defs", "Radio", "MailRoutes.xml");

    static List<XElement> Of(XElement defs, string type) => defs.Elements("Phobos.Radio." + type).ToList();
    static string[] Names(XElement defs, string type) => Of(defs, type).OrderBy(each => int.Parse(each.Element("order")!.Value)).Select(each => each.Element("defName")!.Value).ToArray();
    static bool Is(XElement def, string field, bool otherwise = false) => def.Element(field) is { } said ? said.Value == "true" : otherwise;

    [Theory]
    [InlineData(null, OldKindsRule.Findings)] // the first stage was never written
    [InlineData("Findings", OldKindsRule.Findings)]
    [InlineData("Method", OldKindsRule.Method)]
    [InlineData("Results", OldKindsRule.Results)]
    public void An_old_papers_stage_is_a_kind(string? stage, string kind) => Assert.Equal(kind, OldKindsRule.Paper(stage));

    [Theory]
    [InlineData(null, OldKindsRule.Mail)]
    [InlineData("Mail", OldKindsRule.Mail)]
    [InlineData("Voice", OldKindsRule.Voice)]
    [InlineData("Road", OldKindsRule.Road)]
    public void An_old_rounds_way_is_a_way(string? way, string name) => Assert.Equal(name, OldKindsRule.Way(way));

    [Theory]
    [InlineData(true, false, false, OldKindsRule.Microwave)]
    [InlineData(false, true, false, OldKindsRule.DataRadio)]
    [InlineData(false, false, true, OldKindsRule.Steps)]
    [InlineData(false, false, false, OldKindsRule.Satellite)]
    [InlineData(true, true, true, OldKindsRule.Microwave)] // never seen: microwave was asked first
    [InlineData(false, true, true, OldKindsRule.Steps)]
    public void An_old_pieces_ticks_are_a_route(bool microwave, bool dataRadio, bool steps, string name) => Assert.Equal(name, OldKindsRule.Route(microwave, dataRadio, steps));

    [Fact]
    public void Every_paper_a_project_has_had_is_still_had()
    {
        string[] all = { OldKindsRule.Findings, OldKindsRule.Method, OldKindsRule.Results };
        for (int marks = 0; marks < 8; marks++) Assert.Equal(all.Where((_, i) => (marks >> i & 1) != 0), OldKindsRule.Had(marks));
    }

    [Fact]
    public void Two_papers_are_never_kept_under_one_mark() =>
        Assert.Equal(4, new[] { "Drilling", "Drilling|x" }.SelectMany(project => new[] { OldKindsRule.Findings, OldKindsRule.Method }.Select(kind => OldKindsRule.Mark(project, kind))).Distinct().Count());

    [Fact]
    public void Every_old_name_is_a_Def()
    {
        // A kind added since stands after them (Radio 0.586.0 added a reply); no old paper is one.
        Assert.Equal(new[] { OldKindsRule.Findings, OldKindsRule.Method, OldKindsRule.Results }, Names(Kinds, "JointPaperKindDef").Take(3));
        Assert.Equal(new[] { OldKindsRule.Mail, OldKindsRule.Voice, OldKindsRule.Road }, Names(Kinds, "JointWayDef"));
        // Steps before microwave, as each look asked them; a satellite last, as it takes whatever is left.
        Assert.Equal(new[] { OldKindsRule.Steps, OldKindsRule.Microwave, OldKindsRule.DataRadio, OldKindsRule.Satellite }, Names(Routes, "MailRouteDef"));
    }

    [Fact]
    public void Papers_are_written_when_they_were()
    {
        List<XElement> papers = Of(Kinds, "JointPaperKindDef").Take(3).ToList(); // the three there were
        Assert.Equal(1.0 / 3, ShippedDefs.Figure(papers[0], "writtenAt"), 6);
        Assert.Equal(2.0 / 3, ShippedDefs.Figure(papers[1], "writtenAt"), 6);
        Assert.Null(papers[2].Element("writtenAt"));
        Assert.Equal(new[] { false, false, true }, papers.Select(each => Is(each, "withLastWord")));
        Assert.Equal(new[] { "0", "1", "2" }, papers.Select(each => each.Element("stage")!.Value));
    }

    [Fact]
    public void Rounds_go_by_themselves_as_they_did()
    {
        List<XElement> ways = Of(Kinds, "JointWayDef");
        Assert.Equal(new[] { true, true, false }, ways.Select(each => Is(each, "byItself")));
        Assert.Equal(new[] { false, true, false }, ways.Select(each => Is(each, "readOut")));
        Assert.Equal("2", ways[0].Element("letterKilobytes")!.Value);
        Assert.All(ways.Skip(1), each => Assert.Null(each.Element("letterKilobytes")));
    }

    [Fact]
    public void The_last_words_letter_can_speak_of_the_paper_that_comes_with_it()
    {
        Assert.Equal(new[] { "PhobosRadio_PaybackPaper", "PhobosRadio_PaybackThanks" }, Of(Kinds, "JointPaybackDef").Where(each => each.Element("when")!.Value == "LastWord")
            .OrderBy(each => int.Parse(each.Element("order")!.Value)).Select(each => each.Element("defName")!.Value));
    }

    [Fact]
    public void Only_a_way_that_crosses_in_one_leg_is_direct()
    {
        Assert.Equal(new[] { OldKindsRule.DataRadio, OldKindsRule.Microwave }, Of(Routes, "MailRouteDef").Where(each => Is(each, "direct")).Select(each => each.Element("defName")!.Value).OrderBy(each => each));
        Assert.Equal(new[] { OldKindsRule.Microwave }, Of(Routes, "MailRouteDef").Where(each => Is(each, "always")).Select(each => each.Element("defName")!.Value));
        Assert.Equal(new[] { OldKindsRule.Steps }, Of(Routes, "MailRouteDef").Where(each => !Is(each, "needsStation", otherwise: true)).Select(each => each.Element("defName")!.Value));
    }
}
