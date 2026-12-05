using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A card's drawn picture (Radio 0.59.0, in the Framework since 0.472.0): ridges, sky, stock, ground and signature.</summary>
public class CardArtRuleTests
{
    [Fact]
    public void TheSameSeedDrawsTheSameRidge() => Assert.Equal(CardArtRule.Ridge(9, 3, 64, 0), CardArtRule.Ridge(9, 3, 64, 0));

    [Fact]
    public void ARidgeStaysInsideThePicture()
    {
        for (int hills = 0; hills <= 5; hills++)
            Assert.All(CardArtRule.Ridge(hills * 11, hills, 128, 0), h => Assert.InRange(h, 0f, 1f));
    }

    [Fact]
    public void MountainsStandHigherAndRougherThanFlatland()
    {
        float[] flat = CardArtRule.Ridge(4, 1, 128, 0), mountains = CardArtRule.Ridge(4, 4, 128, 0);
        Assert.True(mountains.Average() > flat.Average());
        Assert.True(mountains.Max() - mountains.Min() > flat.Max() - flat.Min());
    }

    [Fact]
    public void NearerLayersSitLower() => Assert.True(CardArtRule.Ridge(4, 3, 128, 1).Average() < CardArtRule.Ridge(4, 3, 128, 0).Average());

    [Fact]
    public void NoonIsBrighterThanMidnight() => Assert.True(CardArtRule.Sky(12).Top.Sum() > CardArtRule.Sky(0).Top.Sum());

    [Fact]
    public void DuskGlowsAtTheHorizon() => Assert.True(CardArtRule.Sky(18).Horizon[0] > CardArtRule.Sky(12).Horizon[0]);

    [Theory]
    [InlineData(2, CardStock.Hide)]
    [InlineData(3, CardStock.Parchment)]
    [InlineData(4, CardStock.Card)]
    [InlineData(5, CardStock.Glossy)]
    [InlineData(7, CardStock.Glossy)]
    public void TheStockFollowsTheTechLevel(int tech, CardStock stock) => Assert.Equal(stock, CardArtRule.Stock(tech));

    [Theory]
    [InlineData("AridShrubland", CardGround.Dunes)]
    [InlineData("SeaIce", CardGround.Snow)]
    [InlineData("TemperateForest", CardGround.Trees)]
    [InlineData("TemperateSwamp", CardGround.Swamp)]
    [InlineData("SomeModBiome", CardGround.Grass)]
    public void TheGroundFollowsTheBiomesName(string biome, CardGround ground) => Assert.Equal(ground, CardArtRule.Ground(biome));

    [Fact]
    public void ASignatureIsTheSameForTheSameNameAndDiffersBetweenNames()
    {
        Assert.Equal(CardArtRule.Signature("Combarro"), CardArtRule.Signature("Combarro"));
        Assert.NotEqual(CardArtRule.Signature("Combarro"), CardArtRule.Signature("Twik"));
        Assert.All(CardArtRule.Signature("Combarro"), p => Assert.InRange(p.Y, 0f, 1f));
    }

    [Fact]
    public void TheSunRisesOnTheLeftAndStandsHighestAtNoon()
    {
        Assert.True(CardArtRule.Light(7).X < CardArtRule.Light(17).X);
        Assert.True(CardArtRule.Light(12).Y > CardArtRule.Light(7).Y);
    }
}
