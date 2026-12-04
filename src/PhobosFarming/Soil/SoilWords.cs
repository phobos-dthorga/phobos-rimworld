using Phobos.Framework.Soil;
using Verse;

namespace Phobos.Farming;

/// <summary>The plain words for a soil's figures, in one place for the Soil tab and the message after a test.</summary>
public static class SoilWords
{
    public static string Acidity(float ph)
    {
        Phobos.Framework.Rules.SoilFigures f = PhobosSoilRulesDef.Current.figures;
        return (ph < f.sourPh ? "PhobosFarming_SoilVerySour" : ph < f.goodFromPh ? "PhobosFarming_SoilSour" : ph <= f.goodToPh ? "PhobosFarming_SoilSweet"
            : "PhobosFarming_SoilChalky").Translate().Resolve();
    }
}
