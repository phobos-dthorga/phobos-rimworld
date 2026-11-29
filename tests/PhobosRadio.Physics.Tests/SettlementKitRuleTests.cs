using System;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Each settlement's own kit (life on the air RN32, Radio 0.77.0): a named faction first, then the tech level.</summary>
public class SettlementKitRuleTests
{
    // The game's tech levels: Neolithic 2, Medieval 3, Industrial 4, Spacer 5, Ultra 6, Archotech 7.
    private static readonly SettlementKitChoice None = new(0, 3, Array.Empty<string>());
    private static readonly SettlementKitChoice Industrial = new(4, 4, Array.Empty<string>());
    private static readonly SettlementKitChoice Spacer = new(5, 7, Array.Empty<string>());
    private static readonly SettlementKitChoice Empire = new(0, 0, new[] { "Empire" });
    private static readonly SettlementKitChoice[] Kits = { None, Industrial, Spacer, Empire };

    [Theory]
    [InlineData(2, "TribeCivil", 0)]
    [InlineData(3, "OutlanderCivil", 0)]
    [InlineData(4, "Pirate", 1)]
    [InlineData(5, "SpacerTown", 2)]
    [InlineData(7, "Archotown", 2)]
    public void TheTechLevelPicksTheKit(int tech, string faction, int kit) => Assert.Equal(kit, SettlementKitRule.Pick(tech, faction, Kits));

    [Fact]
    public void AKitNamingTheFactionWinsOverItsTechLevel() => Assert.Equal(3, SettlementKitRule.Pick(6, "Empire", Kits));

    [Fact]
    public void AKitNamingOtherFactionsNeverFitsByTech() => Assert.Equal(-1, SettlementKitRule.Pick(0, "Mystery", new[] { Empire }));

    [Fact]
    public void WithNoKitFittingTheFactionKeepsNoRadio() => Assert.Equal(-1, SettlementKitRule.Pick(4, "Pirate", new[] { None, Spacer }));

    [Fact]
    public void AmongEqualFitsTheFirstListedWins() => Assert.Equal(0, SettlementKitRule.Pick(4, "Pirate", new[] { Industrial, Industrial }));
}
