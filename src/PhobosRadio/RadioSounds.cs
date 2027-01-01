using RimWorld;
using Phobos.Radio.Services;
using Verse;
using Verse.Sound;

namespace Phobos.Radio;

/// <summary>
/// The radio's own sounds (Radio 0.16.0; docs/development/sound-catalogue.md, S102, S103, S147, S148; the owner's picks of 25 Nov 2026).
/// The stations and amplifiers start and end them when their state changes at their rare tick, through D'thorga Framework's
/// SustainedSound; the terminal's hum (S149) is its power comp's own soundAmbientPowered, so it has no entry here.
/// </summary>
[DefOf]
public static class RadioSoundDefOf
{
    public static SoundDef PhobosRadio_StationSquelch = null!;
    public static SoundDef PhobosRadio_HandheldKeyUp = null!;
    public static SoundDef PhobosRadio_AmplifierRelay = null!;
    public static SoundDef PhobosRadio_AmplifierFan = null!;
    // Radio 0.30.0, the owner's picks of 27 Nov 2026: a repeater's courtesy tail (S166), a station's channel knob (S169) and a coax
    // connector screwed home (S170). A radio's squelch as it engages is its own Def's engageSound (S163), not an entry here.
    public static SoundDef PhobosRadio_RepeaterCourtesy = null!;
    public static SoundDef PhobosRadio_ChannelKnob = null!;
    public static SoundDef PhobosRadio_CoaxConnector = null!;
    // Radio 0.202.0: an over-the-horizon radar heard on HF, as a call that it spoils begins and from the HF bands tab.
    public static SoundDef PhobosRadio_RadarSweepsCall = null!;
    public static SoundDef PhobosRadio_RadarSweepsListen = null!;

    // Radio 0.637.0 (slice sfx-s2), the owner's picks of 23 and 24 Dec 2026 from nights 41 and 44. The silo's two sounds and the server
    // rack's are named by their own Defs.
    public static SoundDef PhobosRadio_SlowScan = null!;
    public static SoundDef PhobosRadio_ShortwaveTuning = null!;
    public static SoundDef PhobosRadio_DataChirp = null!;
    public static SoundDef PhobosRadio_ModemConnects = null!;

    static RadioSoundDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioSoundDefOf));
}

/// <summary>
/// The radio's sounds of something done once at a machine (Radio 0.637.0; slice sfx-s2, docs/development/art-and-sound/sound-catalogue.md, S357, S360 and S361). Each
/// comes with what says it on screen: a message, the mail itself, or what the person at the desk is doing. Presentation only.
/// </summary>
public static class RadioSounds
{
    /// <summary>A picture has come in by slow scan at this station.</summary>
    public static void SlowScan(Thing station) => At(station, RadioSoundDefOf.PhobosRadio_SlowScan, "picture");

    /// <summary>A modem connects at this desk, as somebody begins to send over it.</summary>
    public static void Modem(Thing? desk, string forWhat) => At(desk, RadioSoundDefOf.PhobosRadio_ModemConnects, forWhat);

    /// <summary>Mail has come to this home as data: heard at a station of its own that works, if its map is the one on screen.</summary>
    public static void MailIn(Map home)
    {
        if (home != Find.CurrentMap) return;
        foreach (CompRadio station in RadioNet.For(home).Stations)
        {
            if (!RadioFlare.Works(station.parent)) continue;
            At(station.parent, RadioSoundDefOf.PhobosRadio_DataChirp, "mail");
            return;
        }
    }

    static void At(Thing? machine, SoundDef sound, string forWhat)
    {
        if (machine is not { Spawned: true }) return;
        sound.PlayOneShot(new TargetInfo(machine.Position, machine.Map));
        string which = sound.defName + ", " + forWhat;
        if (Seen.Wants("radio.desk-sound", machine, which)) Seen.Note("radio.desk-sound", machine, which, which);
    }
}
