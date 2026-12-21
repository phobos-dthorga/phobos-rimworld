using Phobos.Framework.Space;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Whether a launcher holds the package a plan wants (LC4 in docs/development/launch-control.md).</summary>
public class PackageRuleTests
{
    static readonly string[] None = new string[0];

    [Fact]
    public void UnknownPartsFitAnyPackageOfTheItem()
    {
        Assert.Equal(PackageFit.Fits, PackageRule.Fit("Linear", new[] { "Radar" }, "Linear", null));
        Assert.Equal(PackageFit.Fits, PackageRule.Fit("Linear", None, "Linear", null));
    }

    [Fact]
    public void NothingFittedFitsOnlyNothingFitted()
    {
        Assert.Equal(PackageFit.Fits, PackageRule.Fit("Linear", None, "Linear", None));
        Assert.Equal(PackageFit.Fits, PackageRule.Fit("Linear", null, "Linear", None));
        Assert.Equal(PackageFit.OtherParts, PackageRule.Fit("Linear", new[] { "Radar" }, "Linear", None));
    }

    [Fact]
    public void ThePartsMustBeExactlyThose()
    {
        Assert.Equal(PackageFit.Fits, PackageRule.Fit("Recon", new[] { "Radar", "Heat" }, "Recon", new[] { "Heat", "Radar" }));
        Assert.Equal(PackageFit.OtherParts, PackageRule.Fit("Recon", new[] { "Radar" }, "Recon", new[] { "Heat", "Radar" }));
        Assert.Equal(PackageFit.OtherParts, PackageRule.Fit("Recon", new[] { "Radar", "Heat", "Signals" }, "Recon", new[] { "Heat", "Radar" }));
    }

    [Fact]
    public void AnotherItemNeverFitsWhateverItsParts()
    {
        Assert.Equal(PackageFit.OtherItem, PackageRule.Fit("Telescope", None, "Linear", null));
        Assert.Equal(PackageFit.OtherItem, PackageRule.Fit("Telescope", None, "Linear", None));
    }

    [Fact]
    public void NothingHeldIsEmpty() => Assert.Equal(PackageFit.Empty, PackageRule.Fit(null, null, "Linear", null));

    [Fact]
    public void TheDifferencesNameWhatIsMissingAndWhatIsExtra()
    {
        (var missing, var extra) = PackageRule.Differences(new[] { "Radar", "Signals" }, new[] { "Heat", "Radar" });
        Assert.Equal(new[] { "Heat" }, missing);
        Assert.Equal(new[] { "Signals" }, extra);
    }

    [Fact]
    public void UnknownPartsDifferFromNothing()
    {
        (var missing, var extra) = PackageRule.Differences(new[] { "Radar" }, null);
        Assert.Empty(missing);
        Assert.Empty(extra);
    }
}
