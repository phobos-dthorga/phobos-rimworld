using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class BuiltVersionRuleTests
{
    [Fact]
    public void TheInformationalVersionWinsWithoutItsBuildMetadata()
    {
        Assert.Equal("0.508.0", BuiltVersionRule.Choose("0.508.0", "0.508.0.0"));
        Assert.Equal("1.2.3", BuiltVersionRule.Choose("1.2.3+759b345d", "1.2.3.0"));
    }

    [Fact]
    public void TheFileVersionIsNextWithoutAnEmptyRevision()
    {
        Assert.Equal("0.17.1", BuiltVersionRule.Choose(null, "0.17.1.0"));
        Assert.Equal("1.2.3.4", BuiltVersionRule.Choose("", "1.2.3.4"));
        Assert.Equal("?", BuiltVersionRule.Choose(null, null));
    }

    [Fact]
    public void AnAssemblyIsReadByItsInformationalVersionNotItsAssemblyVersion()
    {
        // The test project sets no version, so the SDK writes 1.0.0 as the informational version.
        Assert.Equal("1.0.0", BuiltVersionRule.Of(typeof(BuiltVersionRuleTests).Assembly));
    }
}
