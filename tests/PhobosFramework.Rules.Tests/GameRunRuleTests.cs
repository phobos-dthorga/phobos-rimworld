using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class GameRunRuleTests
{
    [Fact]
    public void AWindowsFolderKeepsItsOwnColon()
    {
        Assert.True(GameRunRule.TryParse(@"startup:K:\phobos-modkit\cache\game-runs\startup", out string kind, out string folder));
        Assert.Equal("startup", kind);
        Assert.Equal(@"K:\phobos-modkit\cache\game-runs\startup", folder);
        Assert.True(GameRunRule.TryParse("Kit-Pictures:/tmp/x", out kind, out folder));
        Assert.Equal(("kit-pictures", "/tmp/x"), (kind, folder));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("startup")]
    [InlineData(":K:\\x")]
    [InlineData("startup:")]
    [InlineData("start up:K:\\x")]
    public void AnArgumentWithoutAKindAndAFolderIsRefused(string? value)
    {
        Assert.False(GameRunRule.TryParse(value, out _, out _));
    }

    [Fact]
    public void ATripLineAsksForRoundTripsOfAKind()
    {
        RunRequest request = GameRunRule.ReadRequest(new[]
        {
            "save\tDthorgaRun", "trip\tcabins\tselect=cabin\ttimes=4", "trip\tcamps\tselect=place*", "trip\tmany\tselect=cabin\ttimes=5000",
            "trip\tnothing\ttimes=3", "screen\tnews\topen=X",
        });
        Assert.Equal("DthorgaRun", request.Save);
        Assert.Equal(new[] { ("cabins", "cabin", 4), ("camps", "place*", GameRunRule.DefaultTrips), ("many", "cabin", GameRunRule.DefaultTrips) },
            request.Trips.ConvertAll(t => (t.Key, t.Select, t.Times)));
        Assert.Single(request.Screens);
    }

    [Fact]
    public void TextsAreQuotedAsJsonReadsThem()
    {
        Assert.Equal("\"PhobosDthorga.Framework\"", GameRunRule.Quote("PhobosDthorga.Framework"));
        Assert.Equal("\"K:\\\\runs \\\"a\\\"\\n\\u0001\"", GameRunRule.Quote("K:\\runs \"a\"\n\u0001"));
        Assert.Equal("\"\"", GameRunRule.Quote(null));
        Assert.Equal("[\"a\", \"b\\\\c\"]", GameRunRule.List(new[] { "a", "b\\c" }));
        Assert.Equal("[]", GameRunRule.List(new string[0]));
    }

    [Fact]
    public void ARequestNamesItsSaveAndItsScreens()
    {
        RunRequest request = GameRunRule.ReadRequest(new[]
        {
            "# the screens run",
            "save\tDthorgaRun\r",
            "",
            "screen\tradio-mail\tselect=PhobosRadio_*\topen=Phobos.Radio.UI.Window_RadioMail:Open\twhatever=1",
            "screen\tfleet\tmainTab=PhobosFleet",
            "screen\t",
            "later\tsomething",
        });
        Assert.Equal("DthorgaRun", request.Save);
        Assert.Equal(2, request.Screens.Count);
        Assert.Equal(("radio-mail", "PhobosRadio_*", "Phobos.Radio.UI.Window_RadioMail:Open", ""),
            (request.Screens[0].Key, request.Screens[0].Select, request.Screens[0].Open, request.Screens[0].Tab));
        Assert.Equal(("fleet", "PhobosFleet"), (request.Screens[1].Key, request.Screens[1].MainTab));
    }

    [Fact]
    public void AScreenMayPutAThingDownAtAStage()
    {
        RunRequest request = GameRunRule.ReadRequest(new[]
        {
            "screen\thull-1\tthing=PhobosSubmarines_HerFrame\tstage=1", "screen\thull\tthing=PhobosSubmarines_HerFrame", "screen\tbad\tthing=X\tstage=-1",
        });
        Assert.Equal(new[] { ("PhobosSubmarines_HerFrame", (int?)1), ("PhobosSubmarines_HerFrame", null), ("X", null) },
            request.Screens.ConvertAll(s => (s.Thing, s.Stage)));
    }

    [Theory]
    [InlineData("PhobosRadio_Station", "PhobosRadio_*", true)]
    [InlineData("PhobosRadio_Station", "phobosradio_station", true)]
    [InlineData("PhobosRadio_Station", "*Station", true)]
    [InlineData("PhobosRadio_Station", "*Radio*", true)]
    [InlineData("PhobosRadio_Station", "PhobosRadio_", false)]
    [InlineData("PhobosRadio_Station", "", false)]
    [InlineData(null, "*", false)]
    public void NamesMatchWithAStarForAnyLetters(string? name, string pattern, bool matches)
    {
        Assert.Equal(matches, GameRunRule.Matches(name, pattern));
    }

    [Fact]
    public void AnOpenFieldNamesAClassOrAStaticMethod()
    {
        Assert.Equal(("Phobos.Radio.UI.Dialog_QslAlbum", ""), GameRunRule.SplitOpen("Phobos.Radio.UI.Dialog_QslAlbum"));
        Assert.Equal(("Phobos.Radio.UI.Window_RadioMail", "Open"), GameRunRule.SplitOpen("Phobos.Radio.UI.Window_RadioMail:Open"));
    }

    [Fact]
    public void APictureLineNamesATestPictureInAFolderOfItsOwn()
    {
        RunRequest request = GameRunRule.ReadRequest(new[]
        {
            "measure\tsettle=5\thold=12",
            "picture\tpng-4096\tfolder=K:\\runs\\pictures\\png-4096\tpath=Phobos/Runs/Test\tcells=20",
            "picture\traw-4096\tfolder=K:\\raw\tpath=Phobos/Runs/Test_Uncompressed\tcells=900",
            "picture\tnowhere\tpath=Phobos/Runs/Test", "picture\tnameless\tfolder=K:\\x",
        });
        Assert.Equal((5, 12), (request.SettleSeconds, request.HoldSeconds));
        Assert.Equal(new[]
            {
                ("png-4096", @"K:\runs\pictures\png-4096", "Phobos/Runs/Test", 20),
                ("raw-4096", @"K:\raw", "Phobos/Runs/Test_Uncompressed", new RunPicture().Cells),
            },
            request.Pictures.ConvertAll(p => (p.Key, p.Folder, p.Path, p.Cells)));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-3")]
    [InlineData("soon")]
    [InlineData("5000")]
    public void AWaitOutOfRangeKeepsTheUsualOne(string seconds)
    {
        RunRequest request = GameRunRule.ReadRequest(new[] { "measure\tsettle=" + seconds + "\thold=" + seconds });
        Assert.Equal((new RunRequest().SettleSeconds, new RunRequest().HoldSeconds), (request.SettleSeconds, request.HoldSeconds));
    }
}
