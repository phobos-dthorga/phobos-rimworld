using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class OurErrorRuleTests
{
    const string Thrown = "Exception ticking Phobos_Osprey: System.NullReferenceException: Object reference not set to an instance of an object.\n[Ref 692179C4]\n";
    const string LoggedFrom = "    at .Verse.Log.Error_Patch1(String text) [0x1]\n    at Phobos.Framework.TopUp.TopUps.Fill(Thing thing) [0x12]\n    at Verse.Pawn.Tick() [0x46]";

    [Fact]
    public void AnErrorFromOurMethodNamesItAndThoseItPassedThrough()
    {
        OurError? found = OurErrorRule.Find(Thrown
            + "   at System.Collections.Generic.Dictionary`2.get_Item(TKey key)\n"
            + "   at Phobos.VehicleSystems.CompPhobosFlight.CompTick() in PhobosFramework.Vehicles.dll:token 0x6000123+0x10\n"
            + "   at Phobos.VehicleSystems.Outer+Inner.Run() in PhobosFramework.Vehicles.dll:token 0x6000124+0x10\n"
            + "   at Vehicles.VehiclePawn.Tick() in Vehicles.dll:token 0x6000456+0x0", null);
        Assert.NotNull(found);
        Assert.Equal("Phobos.VehicleSystems.CompPhobosFlight", found!.Type);
        Assert.Equal(new[] { "CompPhobosFlight.CompTick", "Inner.Run" }, found.Methods);
    }

    [Fact]
    public void AFaultInsideAnotherModsMethodIsThatMods() => Assert.Null(OurErrorRule.Find(Thrown
        + "   at Vehicles.VehiclePawn.Tick() in Vehicles.dll:token 0x6000456+0x0\n   at Phobos.Framework.TopUp.TopUps.Fill(Thing thing)", LoggedFrom));

    [Fact]
    public void AnErrorWithNoSignOfUsIsNotOurs()
    {
        Assert.Null(OurErrorRule.Find("Dropped Banuk in a null map.", "    at Verse.Pawn.Tick() [0x46]"));
        Assert.Null(OurErrorRule.Find(null, null));
    }

    [Fact]
    public void AnErrorWeLoggedOurselvesComesFromTheMethodThatSaidIt()
    {
        OurError? found = OurErrorRule.Find("[D'thorga Framework] A check stopped.",
            "    at Phobos.Framework.Logging.HostLog.Write(String c) [0x1]\n    at Phobos.Logging.PhobosLog.Error(String t) [0x1]\n" + LoggedFrom);
        Assert.Equal("TopUps.Fill", found!.Method);
    }

    [Theory]
    [InlineData("Phobos.A.Thing.get_Ready()", "Thing.Ready")]
    [InlineData("Phobos.A.Thing..ctor(Game game)", "Thing.Thing")]
    [InlineData("Phobos.A.Thing..cctor()", "Thing.Thing")]
    [InlineData(".Phobos.A.Thing.Run_Patch1(Thing this)", "Thing.Run")]
    [InlineData(".Phobos.A.Thing..ctor_Patch2(Thing this)", "Thing.Thing")]
    [InlineData("Phobos.A.Thing_Patch.Postfix(Thing __instance)", "Thing_Patch.Postfix")]
    [InlineData("Phobos.A.Box`1.Open(T what)", "Box.Open")]
    [InlineData("Phobos.A.Box`1.Open[T](T what)", "Box.Open")]
    [InlineData("Phobos.A.Thing.<>c.<Count>b__3_0(Pawn p)", "Thing.Count")]
    [InlineData("Phobos.A.Thing.<Each>d__5.MoveNext()", "Thing.Each")]
    public void AMethodIsNamedAsTheCodeMapNamesIt(string frame, string name) => Assert.Equal(name, OurErrorRule.Find("x\n   at " + frame, null)!.Method);

    [Fact]
    public void ALongPathIsCut()
    {
        string trace = "";
        for (int i = 0; i < 40; i++) trace += "\n   at Phobos.A.Thing.M" + i + "()";
        Assert.Equal(OurErrorRule.MaxMethods, OurErrorRule.Find("x" + trace, null)!.Methods.Count);
    }
}
