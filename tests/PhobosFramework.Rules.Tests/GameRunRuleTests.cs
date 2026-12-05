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
    public void TextsAreQuotedAsJsonReadsThem()
    {
        Assert.Equal("\"PhobosDthorga.Framework\"", GameRunRule.Quote("PhobosDthorga.Framework"));
        Assert.Equal("\"K:\\\\runs \\\"a\\\"\\n\\u0001\"", GameRunRule.Quote("K:\\runs \"a\"\n\u0001"));
        Assert.Equal("\"\"", GameRunRule.Quote(null));
        Assert.Equal("[\"a\", \"b\\\\c\"]", GameRunRule.List(new[] { "a", "b\\c" }));
        Assert.Equal("[]", GameRunRule.List(new string[0]));
    }
}
