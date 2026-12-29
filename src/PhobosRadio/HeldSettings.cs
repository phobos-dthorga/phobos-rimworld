using System;
using Phobos.Framework;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A setting of ours that another active mod's world contradicts, so our code holds it switched off while that mod is active, whatever the
/// player chose (Radio 0.598.0; docs/development/hard-burn-review-2026-12-29.md, HB3). The player's choice is never written over: it stays in
/// their settings file and counts again without the other mod.
/// <para>Cost: whether the mod is active is asked once, since the mod list never changes while the game runs; after that it is one flag.</para>
/// </summary>
public sealed class HeldSetting
{
    /// <summary>The setting's ID, as the setup wizard registers it.</summary>
    public readonly string Id;
    /// <summary>The mod that holds it, by package ID.</summary>
    public readonly string PackageId;
    /// <summary>Whether it is held now: that mod is active.</summary>
    public readonly bool Held;
    readonly Func<string, string> reason;

    internal HeldSetting(string id, string packageId, Func<string, string> reason)
    {
        Id = id;
        PackageId = packageId;
        this.reason = reason;
        Held = OptionalMods.IsActive(packageId);
    }

    /// <summary>What our code goes by: the player's choice, or off while it is held.</summary>
    public bool Allows(bool chosen) => chosen && !Held;

    /// <summary>Why it is held, for the settings window, naming the mod; null while it is not.</summary>
    public string? Reason => Held ? reason(OptionalMods.NameOf(PackageId)) : null;
}

/// <summary>
/// The one place that says which settings of ours another mod holds, and why (HB3; the owner, 29 Dec 2026, by card: "We might need to code-up a
/// guard for this kind of thing too"). The next one is a line here, <see cref="HeldSetting.Allows"/> where the setting is read, its row in the
/// settings window greyed out by <see cref="HeldSetting.Held"/> with <see cref="HeldSetting.Reason"/> under it, and the other mod under
/// <c>unlessMods</c> on the setup wizard's question (tests/test_held_settings.py holds the last).
/// When <c>python scripts/mod-review.py --harmony --defs</c> hints "orbit" for a mod, a session asks whether that mod should hold
/// <see cref="OrbitalHomesCircle"/> too.
/// </summary>
public static class HeldSettings
{
    /// <summary>Hard Burn: ship fights, stations and trade on the orbit layer, at fixed places (its version 1.0.2, 29 Dec 2026).</summary>
    public const string HardBurn = "cjessop.hardburnoverhaul";

    /// <summary>Homes in orbit circle the planet (OH6): Hard Burn's stations and fights lie at fixed places beside the ship.</summary>
    public static readonly HeldSetting OrbitalHomesCircle = new("radio.orbitalHomesCircle", HardBurn,
        mod => "PhobosRadio_HeldOrbitalHomesCircle".Translate(mod.Named("MOD")));
}
