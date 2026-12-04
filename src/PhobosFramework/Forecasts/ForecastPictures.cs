using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Forecasts;

/// <summary>The forecast's small pictures and the colour of each kind of sky.</summary>
[StaticConstructorOnStartup]
public static class ForecastPictures
{
    const string Folder = "Phobos/Framework/UI/Weather/";

    public static readonly Texture2D Page = ContentFinder<Texture2D>.Get(Folder + "Page");
    public static readonly Texture2D Frost = ContentFinder<Texture2D>.Get(Folder + "Frost");

    // In SkyKind's order.
    static readonly Texture2D[] Pictures =
    {
        ContentFinder<Texture2D>.Get(Folder + "Fair"), ContentFinder<Texture2D>.Get(Folder + "Cloud"), ContentFinder<Texture2D>.Get(Folder + "Fog"),
        ContentFinder<Texture2D>.Get(Folder + "Dust"), ContentFinder<Texture2D>.Get(Folder + "Rain"), ContentFinder<Texture2D>.Get(Folder + "Snow"),
        ContentFinder<Texture2D>.Get(Folder + "Storm"),
    };

    // Told apart by colour-blind eyes as neighbours (checked with a palette tool); cloud is grey on purpose. Every band also has its name in the legend and the tooltip.
    static readonly Color[] Colours =
    {
        new(0.788f, 0.522f, 0f), new(0.486f, 0.533f, 0.58f), new(0.604f, 0.373f, 0.839f), new(0.784f, 0.392f, 0.184f), new(0.184f, 0.471f, 0.839f), new(0.184f, 0.663f, 0.729f), new(0.851f, 0.282f, 0.435f),
    };

    public static Texture2D Of(SkyKind kind) => Pictures[(int)kind];
    public static Color ColourOf(SkyKind kind) => Colours[(int)kind];
    public static string NameOf(SkyKind kind) => ("PhobosForecast_Kind" + kind).Translate().Resolve();

    public static readonly Color Ground = new(0.11f, 0.12f, 0.13f), Panel = new(0.15f, 0.165f, 0.18f), Faint = new(0.66f, 0.68f, 0.7f), Line = new(1f, 1f, 1f, 0.09f), Cold = new(0.55f, 0.8f, 1f),
        Warm = new(1f, 0.83f, 0.55f);
}
