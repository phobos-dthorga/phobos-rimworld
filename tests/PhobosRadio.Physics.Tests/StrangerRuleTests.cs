using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>A stranger is honest where the town has what they promise (Radio 0.582.0; docs/development/research-letters-and-payback.md, RW35), by the letters as they ship.</summary>
public class StrangerRuleTests
{
    static readonly string[] Sizes = { "Village", "Town", "LargeTown", "City" };

    static string Mail([CallerFilePath] string here = "") =>
        Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "mods", "PhobosRadioFramework", "Common", "Defs", "Radio", "WorldMail.xml");

    static bool True(string letter, TownFacts town)
    {
        XElement def = XDocument.Load(Mail()).Root!.Elements().Single(each => (string?)each.Element("defName") == letter);
        IEnumerable<XElement> traits = def.Element("trueFrom")!.Elements("li");
        return traits.Any(trait => StrangerRule.Is(town, System.Array.IndexOf(Sizes, (string?)trait.Element("leastSize") ?? "Village"), System.Array.IndexOf(Sizes, (string?)trait.Element("mostSize") ?? "City"),
            System.Enum.Parse<TownTimes>((string?)trait.Element("times") ?? "Any"), (float?)trait.Element("withinTiles") ?? 0f, (int?)trait.Element("doctor") ?? 0));
    }

    static TownFacts Of(int size, bool good = false, bool hard = false, double tiles = 40, int doctor = 10) => new(size, good, hard, tiles, doctor);

    [Theory]
    [InlineData(0, false, false, false)]
    [InlineData(1, true, false, false)]
    [InlineData(2, false, false, false)]
    [InlineData(2, true, false, true)]
    [InlineData(3, false, false, true)]
    [InlineData(3, false, true, false)]
    public void APrinceHasSilverWhereSilverIs(int size, bool good, bool hard, bool real) => Assert.Equal(real, True("PhobosRadio_Prince", Of(size, good, hard)));

    [Fact]
    public void AMapIsRealFromNearby()
    {
        Assert.True(True("PhobosRadio_MapLetter", Of(0, tiles: 8)));
        Assert.False(True("PhobosRadio_MapLetter", Of(3, tiles: 13)));
    }

    [Fact]
    public void TheOilIsGoodWhereTheDoctorIs()
    {
        Assert.False(True("PhobosRadio_KneeOilLetter", Of(2, doctor: 11)));
        Assert.True(True("PhobosRadio_KneeOilLetter", Of(3, doctor: 13)));
    }

    [Fact]
    public void AChildIsIllWhereThereIsNoDoctorToSpeakOf()
    {
        Assert.True(True("PhobosRadio_SickChild", Of(0)));
        Assert.True(True("PhobosRadio_SickChild", Of(3, hard: true)));
        Assert.False(True("PhobosRadio_SickChild", Of(2)));
    }

    [Fact]
    public void NoLetterOfOursIsHonestByChance() => Assert.Empty(XDocument.Load(Mail()).Descendants("trueChance"));
}
