using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The main menu queue (Framework 0.692.0): the order its windows are asked in at start-up.</summary>
public class MainMenuQueueRuleTests
{
    [Fact]
    public void LowerOrderComesFirstWhateverTheLoadOrder()
    {
        var names = MainMenuQueueRule.InOrder(new[] { ("News", 200), ("Another", 500), ("Wizard", 100) });
        Assert.Equal(new[] { "Wizard", "News", "Another" }, names);
    }

    [Fact]
    public void TheSameOrderGoesByNameSoEveryStartAgrees()
    {
        Assert.Equal(new[] { "Alpha", "Beta" }, MainMenuQueueRule.InOrder(new[] { ("Beta", 300), ("Alpha", 300) }));
        Assert.Equal(new[] { "Alpha", "Beta" }, MainMenuQueueRule.InOrder(new[] { ("Alpha", 300), ("Beta", 300) }));
    }

    [Fact]
    public void NoWindowsIsAnEmptyQueue() =>
        Assert.Empty(MainMenuQueueRule.InOrder(System.Array.Empty<(string, int)>()));
}
