using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// Calls to other factions from a convoy on the world map (Radio 0.92.0; docs/development/radio-vehicle-hf.md, slice 2; the owner's card of
/// 30 Nov 2026: "Yes, and to other factions"): the convoy's VHF radio, through any relay, and its vehicles' HF set, to a settlement of a
/// faction that talks on the radio. The call is the colony's own (<see cref="RadioCallDialog"/>): a check-in, the logbook and a QSL card
/// worked from the road, and a trader or help sent to the colony nearest the convoy.
/// <para>Cost: nothing runs on its own. The button costs a look over the convoy's people while the convoy is selected; the search runs
/// when the button is pressed, one search a faction over every end, each answer kept as the doctors' search keeps it (the rules'
/// factionReachKeepTicks).</para>
/// </summary>
public static class ConvoyCalls
{
    /// <summary>Every end the convoy can call from: its VHF radio (or a hand-held), on a Datum's mast when one is up, then every HF set
    /// in it that can be worked.</summary>
    public static List<RelayNode> Ends(Caravan convoy)
    {
        var ends = new List<RelayNode>();
        if (ConvoyReachSource.ConvoyEnd(convoy, ConvoyRadio.Mast(convoy)) is { } vhf) ends.Add(vhf);
        ends.AddRange(VehicleHf.ConvoyNodes(convoy));
        return ends;
    }

    /// <summary>Who makes the call: the person of the convoy able to talk whose Social skill is highest and not disabled, or null.</summary>
    public static Pawn? Caller(Caravan convoy)
    {
        Pawn? best = null;
        int bestLevel = -1;
        foreach (Pawn pawn in convoy.PawnsListForReading)
        {
            if (!VehicleHf.Able(pawn) || pawn.skills?.GetSkill(SkillDefOf.Social) is not { TotallyDisabled: false } social) continue;
            if (social.Level <= bestLevel) continue;
            best = pawn;
            bestLevel = social.Level;
        }
        return best;
    }

    /// <summary>Why this convoy cannot call anyone now, or null: nobody able to talk, or no radio that works.</summary>
    public static string? Refusal(Caravan convoy)
    {
        if (Caller(convoy) == null) return "PhobosRadioConvoyCall_NobodyAble".Translate().Resolve();
        return Ends(convoy).Count == 0 ? "PhobosRadioConvoyCall_NoRadio".Translate().Resolve() : null;
    }

    /// <summary>The settlement each faction that talks has in reach of the convoy's radios now, one a faction: by voice, or (Radio 0.95.0)
    /// where no voice reaches and a set in the convoy has a modem, by weak-signal digital, for requests and a check-in only.</summary>
    public static List<FactionDoctorLink> InReach(Caravan convoy)
    {
        var links = new List<FactionDoctorLink>();
        List<RelayNode> ends = Ends(convoy);
        if (ends.Count == 0) return links;
        // Radio 0.137.0: by Morse where a set has a key and the convoy's caller is practised.
        ReachBy by = RadioMorse.Practised(Caller(convoy)) ? ReachBy.MorseThenDigital : ReachBy.Digital;
        foreach (Faction faction in Find.FactionManager.AllFactionsVisibleInViewOrder)
        {
            if (faction.IsPlayer || !FactionDoctors.Talks(faction)) continue;
            if (FactionDoctors.ReachToTalk(convoy, convoy.Tile, () => ends, faction, by) is { } link) links.Add(link);
        }
        return links;
    }

    /// <summary>Opens the call to this faction's settlement, by the convoy's caller; says why when it cannot.</summary>
    public static void Call(Caravan convoy, FactionDoctorLink link)
    {
        if (Refusal(convoy) is { } refused || Caller(convoy) is not { } caller)
        {
            Messages.Message(Refusal(convoy) ?? "PhobosRadioConvoyCall_NobodyAble".Translate().Resolve(), convoy, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        string how = RadioDigital.IsDigital(link.Mode) ? "digital" : link.Band?.path == BandPath.Hf ? "hf" : "vhf";
        if (Seen.Wants("radio.convoy-call", null, how)) Seen.Note("radio.convoy-call", null, link.Faction.Name + ", " + link.Settlement.LabelCap, how);
        RadioCallDialog.Open(caller, link.Faction, link);
    }

    /// <summary>The convoy's button: a menu of the factions in reach, each opening its call. Presentation only.</summary>
    public static Gizmo Button(Caravan convoy)
    {
        var button = new Command_Action
        {
            defaultLabel = "PhobosRadioConvoyCall_Label".Translate(),
            defaultDesc = "PhobosRadioConvoyCall_Desc".Translate(),
            // Our own picture (the owner's pick, 30 Nov 2026); the signal icon if it is ever missing, never the red X.
            icon = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/CallFaction", reportFailure: false) ?? RadioTextures.Signal,
            action = () => Find.WindowStack.Add(new FloatMenu(Menu(convoy))),
        };
        if (Refusal(convoy) is { } refused) button.Disable(refused);
        return button;
    }

    static List<FloatMenuOption> Menu(Caravan convoy)
    {
        var options = new List<FloatMenuOption>();
        foreach (FactionDoctorLink link in InReach(convoy))
        {
            FactionDoctorLink chosen = link;
            string label = FactionCallText.Call(link, convoy.Tile);
            options.Add(new FloatMenuOption(label, () => Call(convoy, chosen)));
        }
        if (options.Count == 0) options.Add(new FloatMenuOption("PhobosRadioCall_MenuNone".Translate(), null));
        return options;
    }
}
