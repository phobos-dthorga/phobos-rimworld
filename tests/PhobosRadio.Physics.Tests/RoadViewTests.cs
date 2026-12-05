using Phobos.Framework.Rules;
using System;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The road camera (Radio 0.180.0; docs/development/radio-data-links.md, slice 6 part 2): what it paints, and how much of it gets home.</summary>
public class RoadViewTests
{
    static RoadScene Scene(double daylight = 1, RoadSurface surface = RoadSurface.Dirt, CardGround ground = CardGround.Trees, int hills = 2) =>
        new(1234, hills, ground, surface, daylight, daylight > 0.5 ? 11 : 23) { TownNear = -1, Paint = (0.35f, 0.38f, 0.25f) };

    static byte[] Painted(RoadScene scene, double metres = 300, double seconds = 3, int width = 120, int height = 68)
    {
        var view = new RoadView(scene, width, height);
        view.Paint(metres, seconds, true);
        return view.Pixels;
    }

    static double Brightness(byte[] pixels) => pixels.Where((_, i) => i % 4 != 3).Average(value => value);

    [Fact]
    public void TheSamePlaceLooksTheSame() => Assert.Equal(Painted(Scene()), Painted(Scene()));

    [Fact]
    public void TheRoadGoesBy() => Assert.NotEqual(Painted(Scene()), Painted(Scene(), metres: 304));

    [Fact]
    public void NightIsDark()
    {
        double day = Brightness(Painted(Scene())), night = Brightness(Painted(Scene(0)));
        Assert.True(night < day * 0.4, $"{night} against {day}");
        Assert.True(night > 2);
    }

    /// <summary>By night the lamps light the road before the vehicle, and not the land beside it.</summary>
    [Fact]
    public void LampsLightTheRoad()
    {
        byte[] night = Painted(Scene(0, ground: CardGround.Dunes));
        int Sum(int x, int y) => night[(y * 120 + x) * 4] + night[(y * 120 + x) * 4 + 1] + night[(y * 120 + x) * 4 + 2];
        Assert.True(Enumerable.Range(52, 16).Average(x => Sum(x, 14)) > 2 * Enumerable.Range(0, 10).Average(x => Sum(x, 24)));
    }

    /// <summary>Every kind of place paints, in any weather, at the sharpest and the coarsest, however far along.</summary>
    [Fact]
    public void EveryPlacePaints()
    {
        foreach (RoadSurface surface in Enum.GetValues<RoadSurface>())
            foreach (CardGround ground in Enum.GetValues<CardGround>())
                for (int hills = 0; hills <= 5; hills++)
                {
                    RoadScene scene = Scene(0.3, surface, ground, hills) with { RainMm = hills * 5, Freezing = hills % 2 == 0, Snowed = hills == 4, TownNear = hills / 5.0 };
                    foreach (byte[] pixels in new[] { Painted(scene, hills * 90_000.0, 5000), Painted(scene, width: 48, height: 27) })
                        for (int i = 3; i < pixels.Length; i += 4) Assert.Equal(255, pixels[i]);
                }
    }

    [Fact]
    public void AWholePictureIsNotSpoiled()
    {
        var view = new RoadView(Scene(), 120, 68);
        view.Paint(300, 3, true);
        byte[] clean = view.Pixels.ToArray();
        view.Spoil(1, 5);
        Assert.Equal(clean, view.Pixels);
        int changed = 0;
        for (int frame = 0; frame < 10; frame++)
        {
            view.Paint(300, 3, true);
            view.Spoil(0.4, frame);
            changed += Enumerable.Range(0, clean.Length).Count(i => clean[i] != view.Pixels[i]);
        }
        // Some of each picture, and never most of it.
        Assert.InRange(changed / 10.0 / clean.Length, 0.01, 0.3);
    }

    [Fact]
    public void AViewPaintsOnAnothersPoints()
    {
        var old = new RoadView(Scene(0), 120, 68);
        var next = new RoadView(Scene(), 120, 68, old.Pixels);
        Assert.Same(old.Pixels, next.Pixels);
        next.Paint(300, 3, true);
        Assert.Equal(Painted(Scene()), next.Pixels);
        Assert.NotSame(old.Pixels, new RoadView(Scene(), 60, 34, old.Pixels).Pixels);
    }

    [Theory]
    [InlineData("AncientAsphaltHighway", RoadSurface.Paved)]
    [InlineData("AsphaltRoad", RoadSurface.Paved)]
    [InlineData("StoneRoad", RoadSurface.Stone)]
    [InlineData("DirtPath", RoadSurface.Dirt)]
    [InlineData("TOTR_Railroad", RoadSurface.Rails)]
    [InlineData("Glitterrail", RoadSurface.Rails)]
    [InlineData("SomebodysRoad", RoadSurface.Dirt)]
    public void RoadsAreReadByName(string name, RoadSurface surface) => Assert.Equal(surface, RoadView.SurfaceOf(name));

    // ---- How much gets home, with the shipped figures ----

    static readonly XElement Rules = ShippedDefs.Load("Common", "Defs", "Radio", "Rules.xml"), Mode = ShippedDefs.Def(ShippedDefs.Load("Common", "Defs", "Radio", "Modes.xml"), "PhobosRadio_PictureVideo");
    static readonly double Width = ShippedDefs.Figure(Mode, "bandwidthHz"), Needs = ShippedDefs.Figure(Mode, "requiredSnrDb"),
        Shortfall = ShippedDefs.Figure(Rules, "pictureShortfallDb"), Least = ShippedDefs.Figure(Rules, "pictureLeastShare");

    static double Served(double marginDb, bool coarse) => PictureRule.Served(marginDb, Width, Needs, Shortfall, Least, coarse);

    [Fact]
    public void ServedWholeOrNotAtAllUnlessPicturesGoCoarse()
    {
        Assert.Equal(1, Served(0, false));
        Assert.Equal(0, Served(-0.1, false));
        Assert.Equal(1, Served(20, true));
        Assert.InRange(Served(-4, true), Least, 0.99);
        Assert.Equal(0, Served(-12, true));
        Assert.Equal(0, Served(double.NaN, true));
    }

    [Fact]
    public void TheWayOnHoldsThePictureOrThinsIt()
    {
        double full = PictureRule.FullBps(Width, Needs, Shortfall);
        // 50 kHz at 9 dB: about 158 kbit/s.
        Assert.InRange(full, 155_000, 161_000);
        Assert.Equal(1, PictureRule.Onward(1, 1_000_000, full, Least, false));
        Assert.Equal(0.6, PictureRule.Onward(0.6, full * 0.7, full, Least, true));
        Assert.Equal(0, PictureRule.Onward(1, full * 0.7, full, Least, false));
        Assert.Equal(0.7, PictureRule.Onward(1, full * 0.7, full, Least, true), 6);
        Assert.Equal(0, PictureRule.Onward(1, full * 0.2, full, Least, true));
        Assert.Equal(0, PictureRule.Onward(0, 1_000_000, full, Least, true));
    }
}
