using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Effects;
using Phobos.Framework.Rules;
using Phobos.Framework.Sounds;
using RimWorld;
using Verse;
using Verse.Sound;

namespace Phobos.Framework.Plants;

/// <summary>One sound of a plant: when it is heard (<see cref="PlantSoundSpec"/>), and the game's sound for it.</summary>
public class PlantSound : PlantSoundSpec
{
    public SoundDef? sound;
    /// <summary>What is seen while a machine's sound goes on (Framework 0.810.0, FX4): a leak's shimmer, and with <see cref="PlantSoundSign.LeakInDampAir"/>
    /// a white wisp too, more in wet weather. None by default: a sound with nothing to warn of shows nothing.</summary>
    public PlantSoundSign sign;

    public IEnumerable<string> ConfigErrors(PlantSpec plant)
    {
        foreach (string problem in Problems(plant)) yield return problem;
        if (sound == null) yield return "the sound for " + kind + " names no SoundDef, or one that is not there";
        else if (sound.sustain != (kind == PlantSoundKind.Works)) yield return sound.defName + (sound.sustain ? " goes on, and is for a moment" : " does not go on, and is for a machine at work");
    }
}

/// <summary>What a plant's going sound shows on the map (Framework 0.810.0, slice fx-s1).</summary>
public enum PlantSoundSign
{
    None,
    /// <summary>A thin jet of shimmer at the leak: a warm gas leak hardly shows otherwise.</summary>
    Leak,
    /// <summary>The shimmer and a wisp of white where the gas meets damp air (ammonia makes a visible cloud in moist air).</summary>
    LeakInDampAir,
}

/// <summary>The sound of a gas valve's lever, on the valve's Def.</summary>
public class PhobosValveSoundExtension : DefModExtension
{
    public SoundDef? turned;
}

/// <summary>Plays a plant's sounds (Framework 0.435.0) as it is looked at, once every 250 ticks. Nothing is saved: what goes on begins again at the first look after a load.</summary>
public sealed class PlantSounds
{
    /// <summary>How hard the machine works, 0 to 1, for a SoundDef to map to its loudness or pitch.</summary>
    const string WorkParam = "PhobosPlantWork";
    static readonly List<int> sounded = new();

    readonly ThingWithComps parent;
    readonly List<PlantSound> sounds;
    readonly PlantSoundRun run;
    readonly SustainedSound?[] going;

    public PlantSounds(ThingWithComps parent, List<PlantSound> sounds, PlantRun plant)
    {
        this.parent = parent;
        this.sounds = sounds;
        run = new PlantSoundRun(plant, sounds, Rand.ValueSeeded(parent.thingIDNumber));
        going = sounds.Select(sound => sound.kind == PlantSoundKind.Works ? new SustainedSound() : null).ToArray();
    }

    public void Look(double hours)
    {
        for (int i = 0; i < going.Length; i++)
        {
            if (going[i] is not { } sound) continue;
            double work = run.Work(i);
            sound.Set(sounds[i].sound, work > 0, parent);
            sound.SetParam(WorkParam, (float)work);
            if (work > 0 && sounds[i].sign != PlantSoundSign.None) Sign(sounds[i]);
        }
        sounded.Clear();
        run.Look(hours, sounded);
        PlaySounded();
    }

    /// <summary>A going sound's sign, renewed at each look while it goes on: a leak is a warning.</summary>
    void Sign(PlantSound heard)
    {
        PhobosBuildingFxRulesDef fx = PhobosBuildingFxRulesDef.Rules;
        FxEmission jet = BuildingFx.Shimmer(fx.leakShimmerPerHour, 0.6f, FxRank.Warning);
        jet.drift = false;
        jet.speed = 1f;
        jet.towards = float.NaN;
        BuildingFx.Hold(parent, heard, jet);
        if (heard.sign == PlantSoundSign.LeakInDampAir)
        {
            FxEmission wisp = BuildingFx.Fog(fx.leakWispPerHour * (float)VentLookRule.Wisp(BuildingFx.Wetness(parent)), 0.6f, FxRank.Warning);
            wisp.colour = fx.leakWisp;
            BuildingFx.Hold(parent, wispKey, wisp);
        }
        if (Seen.Wants("framework.plant-leak-seen", parent)) Seen.Note("framework.plant-leak-seen", parent, null, heard.sign.ToString());
    }

    readonly object wispKey = new();

    /// <summary>The electricity has gone: what needs it falls silent at once, not at the next look. Switched off by hand, it only stops.</summary>
    public void PowerLost()
    {
        if (run.PoweredWork() && parent.GetComp<CompFlickable>() is not { SwitchIsOn: false })
        {
            Moment(PlantSoundKind.Trips);
            Seen.Note("framework.plant-power-lost", parent);
        }
        Hush();
    }

    /// <summary>A hard hit has tripped it (Framework 0.994.0): the same, with its power still there.</summary>
    public void Tripped()
    {
        Moment(PlantSoundKind.Trips);
        Hush();
    }

    void Hush()
    {
        for (int i = 0; i < going.Length; i++)
        {
            if (run.StopsWithPower(i)) going[i]?.End();
        }
    }

    public void Moment(PlantSoundKind kind)
    {
        sounded.Clear();
        run.Moment(kind, sounded);
        PlaySounded();
    }

    void PlaySounded()
    {
        foreach (int i in sounded) Play(sounds[i].sound, parent);
    }

    public void End()
    {
        foreach (SustainedSound? sound in going) sound?.End();
    }

    public static void Play(SoundDef? sound, Thing at)
    {
        if (at.Spawned) sound?.PlayOneShot(new TargetInfo(at.Position, at.Map));
    }
}
