using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Sounds;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.Work;
using Phobos.VehicleSystems;
using RimWorld;
using Vehicles;
using Verse;
using Verse.Sound;

namespace Phobos.Submarines;

/// <summary>What one of her fixed pieces is heard doing.</summary>
public enum AboardSound
{
    /// <summary>The machines in its room give power.</summary>
    PlantRunning,
    /// <summary>Somebody stands the watch here while she is under.</summary>
    Listening,
    /// <summary>She is under and rigged for quiet.</summary>
    RunningQuiet,
    /// <summary>Her tanks flood as she starts down: played once.</summary>
    Diving,
}

/// <summary>A sound heard aboard her, at the piece it belongs to (Submarines 0.51.0; slice sfx-s2).</summary>
public class CompProperties_PhobosAboardSound : CompProperties
{
    public AboardSound when;
    public SoundDef? sound;

    public CompProperties_PhobosAboardSound() => compClass = typeof(CompPhobosAboardSound);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (sound == null || sound.sustain == (when == AboardSound.Diving)) yield return "a sound heard aboard needs a sustained sound, or for diving one that plays once";
        if (parentDef.tickerType != TickerType.Rare) yield return "a sound heard aboard is looked at on the rare tick";
    }
}

/// <summary>
/// Her plant room, sonar station, helm and ballast panel as they sound aboard (docs/development/art-and-sound/sound-catalogue.md, S351, S352, S355 and S356). Each has a
/// sign to see: a line of its own here, or who stands the post. Her plant is whatever the player has put in the room, so the hum follows any power made there.
/// Presentation only; nothing is saved.
/// <para>Cost: one look every 250 ticks at each of her four pieces, only while the room it stands in is open.</para>
/// </summary>
public class CompPhobosAboardSound : ThingComp
{
    readonly SustainedSound loop = new();
    VehiclePawn? vehicle;
    DivePhase last;

    public CompProperties_PhobosAboardSound Props => (CompProperties_PhobosAboardSound)props;

    /// <summary>The boat this room is part of, found by the hatch that leads out of it.</summary>
    VehiclePawn? Vehicle => vehicle is { Destroyed: false } ? vehicle : vehicle = HerWatch.BoatOf(parent.Map);

    CompPhobosSubmersible? Boat => Vehicle is { } boat ? Submersibles.CompOf(boat) : null;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        // A room opened, or a save loaded, part-way down has no dive to hear begin.
        last = DivePhase.Diving;
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        loop.End();
        vehicle = null;
        base.PostDeSpawn(map, mode);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (Props.when == AboardSound.Diving)
        {
            DivePhase now = Boat?.Phase ?? DivePhase.Surfaced;
            bool begins = last == DivePhase.Surfaced && now is (DivePhase.Diving or DivePhase.Submerged);
            last = now;
            if (!begins) return;
            Props.sound!.PlayOneShot(new TargetInfo(parent.Position, parent.Map));
            Note();
            return;
        }
        bool on = Holds;
        loop.Set(Props.sound, on, parent);
        if (on && loop.Playing) Note();
    }

    bool Holds => Props.when switch
    {
        AboardSound.PlantRunning => MakesPower(parent.Map),
        AboardSound.Listening => Boat is { Phase: DivePhase.Submerged } && parent.GetComp<CompPhobosPost>()?.Standing != null,
        AboardSound.RunningQuiet => Boat is { Phase: DivePhase.Submerged, RiggedQuiet: true },
        _ => false,
    };

    static bool MakesPower(Map map)
    {
        List<PowerNet> nets = map.powerNetManager.AllNetsListForReading;
        for (int i = 0; i < nets.Count; i++)
            if (nets[i].powerComps.Any(static comp => comp is CompPowerPlant { PowerOn: true, PowerOutput: > 0f })) return true;
        return false;
    }

    void Note()
    {
        string which = Props.when.ToString();
        if (Seen.Wants("submarines.aboard-sound", parent, which)) Seen.Note("submarines.aboard-sound", parent, Props.sound!.defName, which);
    }

    /// <summary>What is heard, to read. Who listens at the sonar is the post's own line.</summary>
    public override string? CompInspectStringExtra() => Props.when switch
    {
        AboardSound.PlantRunning when MakesPower(parent.Map) => "PhobosSubmarines_PlantGivesPower".Translate().Resolve(),
        AboardSound.RunningQuiet when Holds => "PhobosSubmarines_RunningQuietly".Translate().Resolve(),
        AboardSound.Diving when Boat is { Phase: DivePhase.Diving } => "PhobosSubmarines_TanksFlooding".Translate().Resolve(),
        _ => null,
    };

    /// <summary>One of her tubes fires: its hatch is heard at a tube in her deck, and the launch over the heads of whoever is aboard, if that is the map on screen.</summary>
    internal static void TubeFires(VehiclePawn vehicle, SoundDef? hatch)
    {
        if (Find.CurrentMap is not { } here || HerWatch.BoatOf(here) != vehicle) return;
        if (hatch != null && here.listerThings.ThingsOfDef(AboardDefOf.PhobosSubmarines_Tube) is { Count: > 0 } tubes)
            hatch.PlayOneShot(new TargetInfo(tubes[0].Position, here));
        // On a map, the launch kit hears her rooms beneath it as it lights; at sea there is no map to light on.
        if (!vehicle.Spawned) Framework.Launch.LaunchHeard.Beneath(here);
    }
}

[DefOf]
public static class AboardDefOf
{
    public static ThingDef PhobosSubmarines_Tube = null!;

    static AboardDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(AboardDefOf));
}
