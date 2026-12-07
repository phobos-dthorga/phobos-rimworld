using System.Collections.Generic;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Where each net sits in its band (Radio 0.248.0; slice 18 of the 6 Dec 2026 round, JAM8 and JAM9 in docs/development/radio-jammers.md): a
/// station's nets at one of the rules' places across each of its bands, seeded from the station and saved once the player moves them; a
/// town's radios and a pirate station's broadcast at places seeded from the town or the faction. <b>Channels stay capacity</b>: a place says
/// only which part of the band a net's channels occupy, so a spot jammer's slice hits some nets and misses others.
/// <para>One place serves all of a station's bands, a labelled simplification: a real station would pick a frequency in each.</para>
/// <para><b>Cost:</b> a place is a small value worked out when a station's end of a link is made (once a pass of the net), never per
/// receiver; seeding is a hash.</para>
/// </summary>
public static class BandPlaces
{
    /// <summary>How many places across a band, from the rules.</summary>
    public static int Count => Mathf.Max(1, RadioRulesDef.Current.netPlaces);

    /// <summary>A station's place, from 0 to <see cref="Count"/> - 1: the player's, or seeded from the station.</summary>
    public static int Step(CompRadio station) => station.netPlace >= 0 ? Mathf.Min(station.netPlace, Count - 1) : Seeded(station.parent.thingIDNumber, 0x6E7);

    /// <summary>Where a station's nets sit, as the link sums want it: its place, and as many channels wide as it has.</summary>
    public static BandPlace Of(CompRadio station)
    {
        int channels = (int)RadioUpgrades.Figure(station.parent, RadioUpgrades.Channels, station.Props.channels);
        return BandPlace.At(BandPlace.FractionOf(Step(station), Count), channels);
    }

    /// <summary>Where a town's radios sit on a band, seeded from the town, or where it moved them (Radio 0.312.0, MA28): one channel wide.</summary>
    public static BandPlace OfTown(Settlement town) => BandPlace.At(BandPlace.FractionOf(StepOfTown(town), Count), 1);

    /// <summary>A town's place, from 0 to <see cref="Count"/> - 1: where it moved its radios to clear our jamming, or seeded from the town.</summary>
    public static int StepOfTown(Settlement town) =>
        GameComponent_PhobosJammedAllies.Current?.MovedStep(town) is int moved && moved >= 0 ? Mathf.Min(moved, Count - 1) : Seeded(town.ID, 0x70E);

    /// <summary>The frequency at a place on a band, in MHz.</summary>
    public static double MHzAt(BandDef band, int step) => band.lowMHz + BandPlace.FractionOf(step, Count) * (band.highMHz - band.lowMHz);

    /// <summary>The frequency of a known place on a band, in MHz.</summary>
    public static double MHzOf(BandDef band, in BandPlace place) => band.lowMHz + place.Fraction * (band.highMHz - band.lowMHz);

    /// <summary>A frequency as players read it: three decimals in MHz above 30 MHz, else kHz.</summary>
    public static string FrequencyText(double mhz) => mhz >= 30.0 ? mhz.ToString("0.000") + " MHz" : (mhz * 1000.0).ToString("0.0") + " kHz";

    /// <summary>A place seeded from a number, stable across loads.</summary>
    internal static int Seeded(int id, int salt) => (int)((uint)Gen.HashCombineInt(id, salt) % (uint)Count);

    /// <summary>Moves a station's nets to another place, and the net and its coverage picture take it in at once.</summary>
    public static void Set(CompRadio station, int step)
    {
        station.netPlace = Mathf.Clamp(step, 0, Count - 1);
        if (!station.parent.Spawned) return;
        RadioNet.For(station.parent.Map).MarkDirty();
        RadioCoverage.For(station.parent.Map).NotifyChanged();
        string where = station.Bands.Count > 0 ? FrequencyText(MHzAt(station.Bands[0], station.netPlace)) : (station.netPlace + 1).ToString();
        Messages.Message("PhobosRadioPlace_Moved".Translate(station.parent.LabelShort.Named("STATION"), where.Named("WHERE")), station.parent,
            MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("radio.net-place", station.parent)) Seen.Note("radio.net-place", station.parent, where);
    }

    /// <summary>The station's button: lists every place with the frequency it gives on the station's first band.</summary>
    public static Command Button(CompRadio station)
    {
        BandDef? first = station.Bands.Count > 0 ? station.Bands[0] : null;
        int now = Step(station);
        string here = first != null ? FrequencyText(MHzAt(first, now)) : (now + 1).ToString();
        return new Command_Action
        {
            defaultLabel = "PhobosRadioPlace_Button".Translate(),
            defaultDesc = "PhobosRadioPlace_ButtonDesc".Translate(here.Named("WHERE")),
            icon = UI.RadioTextures.BandPlace,
            action = () =>
            {
                var options = new List<FloatMenuOption>();
                for (int step = 0; step < Count; step++)
                {
                    int chosen = step;
                    string where = first != null ? FrequencyText(MHzAt(first, step)) : (step + 1).ToString();
                    string label = step == now ? "PhobosRadioPlace_OptionNow".Translate(where.Named("WHERE")).Resolve() : where;
                    options.Add(new FloatMenuOption(label, () => Set(station, chosen)));
                }
                Find.WindowStack.Add(new FloatMenu(options));
            },
        };
    }
}
