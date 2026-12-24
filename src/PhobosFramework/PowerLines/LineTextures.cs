using Phobos.Framework.WorldLines;
using UnityEngine;
using Verse;

namespace Phobos.Framework.PowerLines;

/// <summary>Power lines' pictures (Framework 0.455.0), each with a plain one of the game's behind it.</summary>
[StaticConstructorOnStartup]
public static class LineTextures
{
    public static readonly Texture2D Window = Get("PowerLines") ?? BaseContent.WhiteTex;
    public static readonly Texture2D Plan = Get("PlanPowerLine") ?? Window;
    public static readonly Texture2D Lay = Get("LayPowerLine") ?? Window;
    public static readonly Texture2D Mend = Get("MendPowerLine") ?? Window;
    public static readonly Texture2D Tend = Get("TendPowerLine") ?? Window;
    public static readonly Texture2D TakeDown = Get("TakeDownPowerLine") ?? Window;
    public static readonly Texture2D Stop = Get("StopPowerLine") ?? Window;
    public static readonly Texture2D Contract = Get("PowerContract") ?? Window;
    public static readonly Texture2D Collect = Get("PowerSilver") ?? Contract;
    public static readonly Texture2D Mode = Get("TransformerMode") ?? Window;
    public static readonly Texture2D Amount = Get("TransformerWatts") ?? Window;
    public static readonly Texture2D HomeFirst = Get("TransformerHomeFirst") ?? Window;

    public static readonly Texture2D Found = Get("FoundPowerStation") ?? Window;
    public static readonly Texture2D HandOver = Get("PowerStationHandOver") ?? Lay;
    public static readonly Texture2D Service = Get("PowerStationService") ?? Tend;
    public static readonly Texture2D GiveUp = Get("PowerStationGiveUp") ?? Stop;

    static Texture2D? Get(string name) => ContentFinder<Texture2D>.Get("Phobos/Framework/UI/PowerLines/" + name, reportFailure: false);
}

/// <summary>Has the lines drawn, and puts their buttons on caravans and homes. Once, at start-up.</summary>
[StaticConstructorOnStartup]
public static class PowerLineStartup
{
    static PowerLineStartup()
    {
        WorldLineNets.Register(static () => WorldComponent_PhobosPowerLines.Current?.Works);
        WorldLineNets.Register(static () => WorldComponent_PhobosPowerLines.Current?.Cable);
        WorldLineStartup.GiveComp(static () => new WorldObjectCompProperties_PhobosPowerLines());
    }
}
