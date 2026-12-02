using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The speed of a data link (Radio 0.142.0; docs/development/radio-data-links.md, DL1), and the shipped modems' own figures.</summary>
public class DataSpeedTests
{
    private static readonly ModemFigures Narrow = new(12_500, 0, 6, 48_000, 9_600,
        new[] { new ModemStep(0, 2_400), new ModemStep(6, 4_800), new ModemStep(12, 9_600), new ModemStep(18, 19_200), new ModemStep(24, 38_400) });

    [Fact]
    public void TheLimitIsShannons()
    {
        // At 0 dB the signal equals the noise: log2(2) = 1 bit a second for each hertz. At 30 dB about ten times that.
        Assert.Equal(12_500, DataSpeed.LimitBps(12_500, 0), 6);
        Assert.Equal(12_500 * Math.Log2(1001), DataSpeed.LimitBps(12_500, 30), 6);
        Assert.Equal(0, DataSpeed.LimitBps(12_500, double.NegativeInfinity));
    }

    [Fact]
    public void BelowWhatItNeedsNothingGetsThroughWhicheverWay()
    {
        foreach (DataSpeedChoice choice in Enum.GetValues<DataSpeedChoice>())
        {
            Assert.Equal(0, DataSpeed.Bps(Narrow, -0.1, choice));
            Assert.True(DataSpeed.Bps(Narrow, 0, choice) > 0);
            Assert.Equal(0, DataSpeed.Bps(Narrow, double.NaN, choice));
        }
    }

    [Fact]
    public void ABetterSignalIsNeverSlower()
    {
        foreach (DataSpeedChoice choice in Enum.GetValues<DataSpeedChoice>())
        {
            double last = 0;
            for (double snr = -5; snr <= 60; snr += 0.5)
            {
                double speed = DataSpeed.Bps(Narrow, snr, choice);
                Assert.True(speed >= last);
                last = speed;
            }
        }
    }

    [Fact]
    public void ShannonStopsAtTheModemsTopAndStepsAtTheirs()
    {
        Assert.Equal(48_000, DataSpeed.Bps(Narrow, 60, DataSpeedChoice.Shannon));
        Assert.Equal(38_400, DataSpeed.Bps(Narrow, 60, DataSpeedChoice.Steps));
        Assert.Equal(9_600, DataSpeed.Bps(Narrow, 60, DataSpeedChoice.Fixed));
        Assert.Equal(4_800, DataSpeed.Bps(Narrow, 11.9, DataSpeedChoice.Steps));
    }

    [Fact]
    public void AnAnsweredTransferNeedsTheOtherWayOnlyToClose()
    {
        Assert.Equal(0, DataSpeed.AcknowledgedBps(Narrow, 30, -1, DataSpeedChoice.Shannon));
        Assert.Equal(DataSpeed.Bps(Narrow, 20, DataSpeedChoice.Shannon), DataSpeed.AcknowledgedBps(Narrow, 20, 0, DataSpeedChoice.Shannon));
    }

    [Fact]
    public void AModemThatBeatsTheLimitIsAFault()
    {
        Assert.Null(DataSpeed.Fault(Narrow));
        Assert.NotNull(DataSpeed.Fault(Narrow with { ShortfallDb = -1 }));
        Assert.NotNull(DataSpeed.Fault(Narrow with { FixedBps = 20_000 }));
        Assert.NotNull(DataSpeed.Fault(Narrow with { Steps = new[] { new ModemStep(0, 13_000) } }));
        Assert.NotNull(DataSpeed.Fault(Narrow with { Steps = Array.Empty<ModemStep>() }));
    }

    /// <summary>The modems the mod ships, read from its own Defs: no figure beats the limit at the signal it is given for.</summary>
    [Fact]
    public void NoShippedModemBeatsTheLimit()
    {
        List<(string Name, ModemFigures Modem)> modems = Shipped();
        Assert.True(modems.Count >= 4, "the weak-signal, control, data and wide data modems");
        foreach ((string name, ModemFigures modem) in modems)
        {
            string? fault = DataSpeed.Fault(modem);
            Assert.True(fault == null, name + ": " + fault);
            for (double snr = modem.NeedDb; snr <= 60; snr += 1)
                foreach (DataSpeedChoice choice in Enum.GetValues<DataSpeedChoice>())
                    Assert.True(DataSpeed.Bps(modem, snr, choice) <= DataSpeed.LimitBps(modem.BandwidthHz, snr), $"{name} at {snr} dB, {choice}");
        }
    }

    private static List<(string, ModemFigures)> Shipped()
    {
        DirectoryInfo? at = new(AppContext.BaseDirectory);
        while (at != null && !Directory.Exists(Path.Combine(at.FullName, "mods", "PhobosRadioFramework"))) at = at.Parent;
        Assert.NotNull(at);
        XDocument defs = XDocument.Load(Path.Combine(at!.FullName, "mods", "PhobosRadioFramework", "Common", "Defs", "Radio", "Modes.xml"));
        double Figure(XElement of, string name) => double.Parse(of.Element(name)!.Value, CultureInfo.InvariantCulture);
        return defs.Root!.Elements("Phobos.Radio.ModeDef").Where(m => m.Element("modem") != null).Select(m =>
        {
            XElement modem = m.Element("modem")!;
            return (m.Element("defName")!.Value, new ModemFigures(Figure(m, "bandwidthHz"), Figure(m, "requiredSnrDb"), Figure(modem, "shortfallDb"),
                Figure(modem, "topBitsPerSecond"), Figure(modem, "fixedBitsPerSecond"),
                modem.Element("steps")!.Elements("li").Select(s => new ModemStep(Figure(s, "snrDb"), Figure(s, "bitsPerSecond"))).ToList()));
        }).ToList();
    }
}
