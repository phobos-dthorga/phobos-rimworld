using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// Her plans as shipped (D'thorga Submarines' HerPlan.xml), read through the same rule the game reads them with, so a slip in her rows fails here and
/// not first in a colony. A door is any piece whose thing is her watertight door.
/// </summary>
public class HerPlanTests
{
    static XDocument HerPlans()
    {
        DirectoryInfo? at = new(AppContext.BaseDirectory);
        while (at != null && !Directory.Exists(Path.Combine(at.FullName, "mods", "PhobosSubmarines"))) at = at.Parent;
        Assert.NotNull(at);
        return XDocument.Load(Path.Combine(at!.FullName, "mods", "PhobosSubmarines", "Common", "Defs", "Phobos", "Submarines", "HerPlan.xml"));
    }

    static HullPlan Read(XElement def)
    {
        List<string> rows = def.Element("rows")!.Elements("li").Select(static li => li.Value).ToList();
        var pieces = def.Element("pieces")!.Elements("li").ToDictionary(static li => li.Element("mark")!.Value[0],
            static li => li.Element("thing")!.Value == "PhobosSubmarines_WatertightDoor");
        var hatches = def.Element("hatches")!.Elements("li").ToDictionary(static li => li.Element("mark")!.Value[0], static li => li.Element("key")!.Value);
        var compartments = def.Element("compartments")!.Elements("li").Select(static li => new HullCompartmentInput(li.Element("key")!.Value,
            li.Element("columns")!.Value, li.Element("rows")!.Value, li.Element("outsidePart")!.Value)).ToList();
        var places = def.Element("places")?.Elements("li").Select(static li => new HullPlaceInput(li.Element("label")!.Value,
            Enum.Parse<HullPlaceKind>(li.Element("kind")!.Value), li.Element("columns")!.Value, li.Element("rows")!.Value)).ToList();
        return HullPlanRule.Parse(rows, pieces, hatches, compartments, places);
    }

    static XElement Plan(string defName) =>
        HerPlans().Root!.Elements("Phobos.Framework.Rooms.PhobosHullPlanDef").Single(e => e.Element("defName")!.Value == defName);

    [Fact]
    public void HerDeckIsSound()
    {
        HullPlan plan = Read(Plan("PhobosSubmarines_HerPlan"));
        Assert.True(plan.Valid, string.Join("; ", plan.Problems));
        // The hub's figures (SB12): a map of 23 by 64 with her wall; eleven compartments; her hatch out and her trunk to the plant room.
        Assert.Equal((23, 64), (plan.Width, plan.Length));
        Assert.Equal(11, plan.Compartments.Count);
        Assert.Contains(HullPlanRule.Outside, plan.Hatches.Keys);
        Assert.Contains("plant", plan.Hatches.Keys);
    }

    // SH2: eight tubes, in two rows of four; SH8: at least four cross passages each two wide, so eight doors in the hulls' inner walls.
    [Fact]
    public void HerDeckHasEightTubesAndFourCrossPassages()
    {
        HullPlan plan = Read(Plan("PhobosSubmarines_HerPlan"));
        int tubes = 0, passageDoors = 0;
        for (int c = 0; c < plan.Width; c++)
            for (int r = 0; r < plan.Length; r++)
            {
                if (plan.Marks[c, r] == 'T') tubes++;
                if (plan.Marks[c, r] == 'D' && (c == 8 || c == 14)) passageDoors++;
            }
        Assert.Equal(8, tubes);
        Assert.True(passageDoors >= 8, $"{passageDoors} cross passage doors");
    }

    // SH9: every compartment has its own way in, and a hull compartment is never a dead end with one door only at the bow and stern.
    [Fact]
    public void EveryCompartmentHasAWayIn()
    {
        HullPlan plan = Read(Plan("PhobosSubmarines_HerPlan"));
        Assert.All(plan.Compartments, c => Assert.NotEmpty(c.Ways));
    }

    [Fact]
    public void HerPlantRoomIsSoundAndLeadsBackToHerDeck()
    {
        HullPlan plan = Read(Plan("PhobosSubmarines_PlantRoomPlan"));
        Assert.True(plan.Valid, string.Join("; ", plan.Problems));
        Assert.Equal(new[] { "deck" }, plan.Hatches.Keys.ToArray());
    }
}
