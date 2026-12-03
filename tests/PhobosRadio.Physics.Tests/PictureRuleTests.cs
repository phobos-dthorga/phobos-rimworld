using System;
using System.Xml.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The pictures the radio already carried, by the link's speed (Radio 0.173.0; docs/development/radio-data-links.md, DL44 to DL46), with the shipped figures.</summary>
public class PictureRuleTests
{
    static readonly XElement Rules = ShippedDefs.Load("Common", "Defs", "Radio", "Rules.xml"), Modes = ShippedDefs.Load("Common", "Defs", "Radio", "Modes.xml");

    static double Rule(string name) => ShippedDefs.Figure(Rules, name);
    static double Kilobytes(string name) => Rule(name) * 8000;

    /// <summary>A swap as data beats slow-scan's fixed time on any link it runs on, and is never quicker than the talk round it.</summary>
    [Fact]
    public void ASwapAsDataIsQuickerThanSlowScan()
    {
        int talk = (int)Rule("sstvTalkTicks"), slow = (int)Rule("sstvSendTicks");
        int fast = PictureRule.SwapTicks(talk, Kilobytes("sstvKilobytes"), 48_000, 48_000)!.Value, weak = PictureRule.SwapTicks(talk, Kilobytes("sstvKilobytes"), 4_000, 4_000)!.Value;
        Assert.InRange(fast, talk + 1, weak - 1);
        Assert.InRange(weak, fast + 1, slow - 1);
        // Two pictures of 30 kB at 48 kbit/s are 10 seconds, 7 ticks.
        Assert.Equal(talk + 7, fast);
    }

    [Fact]
    public void ASwapNeedsBothWays()
    {
        Assert.Null(PictureRule.SwapTicks(240, 240_000, 48_000, 0));
        Assert.Null(PictureRule.SwapTicks(240, 240_000, 0, 48_000));
    }

    /// <summary>The radar link's own modem, over the weakest and the clearest voice line it may have: FM on VHF, and SSB on HF.</summary>
    [Fact]
    public void AClearerLineBringsTheRadarPictureMoreOften()
    {
        XElement mode = ShippedDefs.Def(Modes, "PhobosRadio_RadarPicture"), fm = ShippedDefs.Def(Modes, "PhobosRadio_VoiceFM"), ssb = ShippedDefs.Def(Modes, "PhobosRadio_VoiceSSB");
        double width = ShippedDefs.Figure(mode, "bandwidthHz");
        var modem = new ModemFigures(width, ShippedDefs.Figure(mode, "requiredSnrDb"), ShippedDefs.Figure(mode, "shortfallDb"), ShippedDefs.Figure(mode, "topBitsPerSecond"),
            ShippedDefs.Figure(mode, "fixedBitsPerSecond"), Array.Empty<ModemStep>());
        int Every(XElement voice, double marginDb)
        {
            double snr = OtherMode.SnrDb(ShippedDefs.Figure(voice, "requiredSnrDb") + marginDb, ShippedDefs.Figure(voice, "bandwidthHz"), width);
            double bps = DataSpeed.Bps(modem, snr, DataSpeedChoice.Shannon);
            // It worked over any line two stations could talk on before it had a speed, and still does.
            Assert.True(bps > 0);
            return PictureRule.RefreshTicks(Kilobytes("radarPictureKilobytes"), bps, (int)Rule("radarPictureSlowestTicks"));
        }
        double workable = Rule("workableDb"), clean = Rule("cleanDb");
        int best = Every(fm, clean + 10), fmWeak = Every(fm, workable), hfClean = Every(ssb, clean), hfWeak = Every(ssb, workable);
        Assert.True(best < fmWeak && fmWeak < hfWeak && hfClean < hfWeak, $"{best}, {fmWeak}, {hfClean}, {hfWeak}");
        Assert.InRange(best, 60, 200);
        Assert.InRange(hfWeak, 600, (int)Rule("radarPictureSlowestTicks"));
    }

    [Fact]
    public void ALineTooSlowForItSendsThePlotsNowAndThen()
    {
        Assert.Equal(2500, PictureRule.RefreshTicks(1_600_000, 6.1, 2500));
        Assert.Equal(2500, PictureRule.RefreshTicks(1_600_000, 0, 2500));
        Assert.Equal(1, PictureRule.RefreshTicks(1_600_000, 40_000_000, 2500));
    }

    /// <summary>At the signal the old rule asked the picture is whole, as it was; below it, it goes coarse, and still goes before the orders do.</summary>
    [Fact]
    public void TheCameraGoesCoarseBeforeItDropsAndDropsBeforeTheOrders()
    {
        XElement video = ShippedDefs.Def(Modes, "PhobosRadio_PictureVideo"), control = ShippedDefs.Def(Modes, "PhobosRadio_ControlData");
        double width = ShippedDefs.Figure(video, "bandwidthHz"), full = ShippedDefs.Figure(video, "requiredSnrDb"), least = Rule("pictureLeastShare"), worst = Rule("pictureWorstAim");
        double Share(double snr) => PictureRule.Share(snr, width, full, Rule("pictureShortfallDb"));
        Assert.Equal(1, Share(full), 9);
        Assert.Equal(1, Share(full + 20), 9);
        double last = 0;
        for (double snr = -10; snr <= full; snr += 0.5)
        {
            Assert.True(Share(snr) > last);
            last = Share(snr);
        }
        // Orders hold while the control link is workable.
        double ordersGo = OtherMode.SnrDb(ShippedDefs.Figure(control, "requiredSnrDb") + Rule("workableDb"), ShippedDefs.Figure(control, "bandwidthHz"), width);
        Assert.True(Share(ordersGo) < least, $"{Share(ordersGo)} at the orders' edge");
        Assert.True(Share(full - 5) > least);
        Assert.Equal(1, PictureRule.Aim(1, least, worst), 9);
        Assert.Equal(worst, PictureRule.Aim(least, least, worst), 9);
        Assert.InRange(PictureRule.Aim(Share(full - 3), least, worst), worst, 1);
    }
}
