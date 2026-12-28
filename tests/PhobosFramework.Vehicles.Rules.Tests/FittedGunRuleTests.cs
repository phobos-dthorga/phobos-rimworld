using System.Collections.Generic;
using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class FittedGunRuleTests
{
    static FittedGuns Upgrade(string node, string[] adds, params string[] removes) => new(node, adds, removes);

    [Fact]
    public void AFittedGunTheVehicleNeverGotIsOwed()
    {
        // The C-27J's gun kit: the node is fitted and the vehicle carries no gun at all.
        var owed = FittedGunRule.Owed(new[] { Upgrade("GunKit", new[] { "GunKit" }) }, new HashSet<string>());
        Assert.Equal(new[] { ("GunKit", "GunKit") }, owed);
    }

    [Fact]
    public void AGunAlreadyMountedIsLeftAlone()
    {
        var owed = FittedGunRule.Owed(new[] { Upgrade("GunKit", new[] { "GunKit" }) }, new HashSet<string> { "GunKit" });
        Assert.Empty(owed);
    }

    [Fact]
    public void OnlyTheMissingOnesOfSeveralAreOwed()
    {
        // The survey truck's two banks of smoke dischargers, one of them there.
        var owed = FittedGunRule.Owed(new[] { Upgrade("Smoke", new[] { "Left", "Right" }) }, new HashSet<string> { "Left" });
        Assert.Equal(new[] { ("Smoke", "Right") }, owed);
    }

    [Fact]
    public void AGunALaterUpgradeTookOffIsNotOwed()
    {
        // A heavier gun swapped in for the first: the first is gone on purpose.
        var fitted = new[] { Upgrade("Light", new[] { "LightGun" }), Upgrade("Heavy", new[] { "HeavyGun" }, "LightGun") };
        Assert.Empty(FittedGunRule.Owed(fitted, new HashSet<string> { "HeavyGun" }));
        Assert.Equal(new[] { ("Heavy", "HeavyGun") }, FittedGunRule.Owed(fitted, new HashSet<string>()));
    }

    [Fact]
    public void AKeyTwoUpgradesAddIsOwedOnce()
    {
        var fitted = new[] { Upgrade("A", new[] { "Gun" }), Upgrade("B", new[] { "Gun" }) };
        Assert.Equal(new[] { ("A", "Gun") }, FittedGunRule.Owed(fitted, new HashSet<string>()));
    }

    [Fact]
    public void NothingFittedOwesNothing()
    {
        Assert.Empty(FittedGunRule.Owed(new FittedGuns[0], new HashSet<string>()));
        Assert.Empty(FittedGunRule.Owed(new[] { Upgrade("Armour", new string[0]) }, new HashSet<string>()));
    }
}
