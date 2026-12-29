using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>
/// A strike's own icons (Framework 0.755.0; the owner's picks of 17 Dec 2026, night 36), in <c>Textures/Phobos/Framework/UI/Launch/</c> of the
/// world part: the launch keys, a standing order, an act of war, the warheads' marks, and a boat's parties. They were the core's
/// <see cref="LaunchIcons"/> until Framework 0.958.0 (docs/development/framework-homes.md, slice fh-s6.2), which keeps the three every launcher
/// uses. Each falls back to a game icon that always exists, never the red X.
/// </summary>
[StaticConstructorOnStartup]
public static class StrikeIcons
{
    const string Folder = "Phobos/Framework/UI/Launch/";

    public static readonly Texture2D TwoKeys = Get("TwoKeys", TexCommand.Attack);
    public static readonly Texture2D StandingOrder = Get("StandingOrder", TexCommand.Draft);
    public static readonly Texture2D ActOfWar = Get("ActOfWar", TexCommand.Attack);
    public static readonly Texture2D WarheadPenetrator = Get("WarheadPenetrator", TexCommand.Attack);
    public static readonly Texture2D WarheadSubmunitions = Get("WarheadSubmunitions", TexCommand.Attack);
    public static readonly Texture2D WarheadHighBurst = Get("WarheadHighBurst", TexCommand.Attack);
    /// <summary>A boat's Land a party button (Framework 0.766.0): the game's own draft icon until ours is drawn.</summary>
    public static readonly Texture2D LandParty = Get("LandParty", TexCommand.Draft);
    /// <summary>A boat's Take a party aboard button (Framework 0.767.0): the game's own load-a-transport-pod icon until ours is drawn, and the
    /// draft icon should that ever be missing.</summary>
    public static readonly Texture2D TakeAboard = Get("TakeAboard", ContentFinder<Texture2D>.Get("UI/Commands/LoadTransporter", reportFailure: false) ?? TexCommand.Draft);

    /// <summary>Sealing a launch bay, and opening it again (Framework 0.981.0): the game's own forbid and allow marks until ours are drawn.</summary>
    public static readonly Texture2D SealBay = Get("SealBay", TexCommand.ForbidOn);
    public static readonly Texture2D OpenBay = Get("OpenBay", TexCommand.ForbidOff);

    /// <summary>The strike button's icon: two keys while that setting is on.</summary>
    public static Texture2D Fire => Launch.TwoKeys.On ? TwoKeys : TexCommand.Attack;

    /// <summary>A load's icon in a menu of loads: its warhead's, or the item's own for a plain blast or an interceptor.</summary>
    public static Texture2D For(ThingDef load) => PhobosLaunchLoadExtension.Of(load)?.warhead switch
    {
        WarheadKind.Penetrator => WarheadPenetrator,
        WarheadKind.Submunitions => WarheadSubmunitions,
        WarheadKind.HighBurst => WarheadHighBurst,
        _ => Widgets.GetIconFor(load),
    };

    /// <summary>A menu line for a load, with its icon.</summary>
    public static FloatMenuOption Option(ThingDef load, System.Action action) => new(load.LabelCap, action, For(load), Color.white);

    static Texture2D Get(string name, Texture2D fallback) => ContentFinder<Texture2D>.Get(Folder + name, reportFailure: false) ?? fallback;
}
