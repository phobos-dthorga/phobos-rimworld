using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The short call menus (Radio 0.252.0, MC7 and MC10; docs/development/radio-menus-clear.md): a colonist's Radio calls and a station's
/// right-click both open a few short lines, each with its picture, and each "..." opens a second short menu, as the game's own menus do.
/// A line with nothing in it stays in view, greyed with why (the owner's rule of 6 Dec 2026, "What is possible stays in view"). Presentation
/// only: what each line offers is built by the menu that owns it.
/// </summary>
public static class CallMenus
{
    /// <summary>A faction that can be called: its line in the menu and the link it would go by, for the order.</summary>
    public readonly record struct FactionLine(FactionDoctorLink Link, FloatMenuOption Option);

    /// <summary>A line opening a second menu built now: greyed with <paramref name="whyNone"/> when it would be empty.</summary>
    public static FloatMenuOption Group(string key, string label, Texture2D icon, List<FloatMenuOption> inner, string whyNone) =>
        inner.Count == 0 ? Greyed(label, whyNone, icon) : Opens(key, label, icon, () => inner);

    /// <summary>A line opening a second menu built only when it is chosen (the faction search, which costs the most).</summary>
    public static FloatMenuOption Opens(string key, string label, Texture2D icon, System.Func<List<FloatMenuOption>> inner) =>
        new(label, () =>
        {
            List<FloatMenuOption> options = inner();
            if (options.Count == 0) return;
            Find.WindowStack.Add(new FloatMenu(options));
            if (Seen.Wants("radio.calls-group", null, key)) Seen.Note("radio.calls-group", null, label, key);
        }, icon, Color.white);

    /// <summary>A line that cannot be chosen now, saying why beside it.</summary>
    public static FloatMenuOption Greyed(string label, string why, Texture2D? icon = null) =>
        icon == null ? new FloatMenuOption(label + ": " + why, null) : new FloatMenuOption(label + ": " + why, null, icon, Color.white);

    /// <summary>
    /// The faction lines in an order a player can follow (MC10): those who would talk, then the hostile, each the better line first and then by
    /// name (never by the margin, so lines do not trade places under the pointer); then one folded line for every faction out of reach, each
    /// with its reason first. A line refused now goes last, as the game puts every greyed line.
    /// </summary>
    public static List<FloatMenuOption> Factions(List<FactionLine> lines, List<FloatMenuOption> unreached)
    {
        var options = lines
            .OrderBy(line => line.Link.Faction.HostileTo(Faction.OfPlayer))
            .ThenByDescending(line => RadioDiplomacy.Line(line.Link))
            .ThenBy(line => line.Link.Faction.Name)
            .Select(line => line.Option)
            .ToList();
        if (unreached.Count > 0)
            options.Add(Opens("OutOfReach", "PhobosRadioCalls_OutOfReach".Translate(unreached.Count.Named("COUNT")).Resolve(), RadioTextures.CallsOutOfReach,
                () => unreached));
        if (options.Count == 0) options.Add(new FloatMenuOption("PhobosRadioCall_MenuNone".Translate(), null));
        return options;
    }

    /// <summary>A faction's short line, with its own icon in its own colour, and how the call goes as its tooltip (MC9).</summary>
    public static FloatMenuOption FactionOption(FactionDoctorLink link, RimWorld.Planet.PlanetTile from, string? through, System.Action? act, string? refused)
    {
        string label = FactionCallText.Short(link, from);
        string tip = FactionCallText.Call(link, from) + (through != null ? "\n" + through : "");
        Faction faction = link.Faction;
        var option = refused != null
            ? new FloatMenuOption(label + ": " + refused, null, faction.def.FactionIcon, faction.Color)
            : new FloatMenuOption(label, act, faction.def.FactionIcon, faction.Color);
        option.tooltip = new TipSignal(tip);
        return option;
    }

    /// <summary>
    /// A desktop's right-click line for a colonist (Radio 0.467.0, RMD4): calling a faction, as a station's desk does, through a station on its
    /// data network; greyed with the one thing it waits for while it is not a desk. What only a radio set does stays at the station.
    /// </summary>
    public static IEnumerable<FloatMenuOption> ForDesktop(Thing desktop, Pawn pawn)
    {
        if (!pawn.IsColonistPlayerControlled || desktop.Map != pawn.Map) yield break;
        string label = "PhobosRadioCalls_Factions".Translate(InReach(desktop.Map, pawn).Named("COUNT")).Resolve();
        if (NetworkDesks.Refusal(desktop) is { } why)
        {
            yield return Greyed(label, why, RadioTextures.RadioCalls);
            yield break;
        }
        yield return Opens("Factions", label, RadioTextures.RadioCalls, () => Work.CallFactionMenu.Options(desktop, pawn));
    }

    /// <summary>
    /// A station's right-click lines for a colonist (Radio 0.252.0, MC7): call a faction, what is on the air, ships overhead, pictures, and what
    /// only a desk does (a bounce, lessons and masterworks, tapes, code books) under "At the desk...". Each menu that offers a call is the
    /// one it always was; this only gathers them.
    /// </summary>
    public static IEnumerable<FloatMenuOption> ForStation(CompRadio station, Pawn pawn)
    {
        if (!pawn.IsColonistPlayerControlled || station.parent.Map != pawn.Map) yield break;
        Thing desk = station.parent;
        yield return Opens("Factions", "PhobosRadioCalls_Factions".Translate(InReach(desk.Map, pawn).Named("COUNT")).Resolve(), RadioTextures.RadioCalls,
            () => Work.CallFactionMenu.Options(desk, pawn));
        var onAir = new List<FloatMenuOption>();
        bool hf = station.Bands.Any(band => band.path == BandPath.Hf);
        if (hf)
        {
            // Radio 0.230.0 (MC1): the rare station first, as it lasts the shortest; Radio 0.117.0 the DX expedition; Radio 0.119.0 the contest.
            onAir.AddRange(Work.CallRareStationMenu.For(station, pawn));
            onAir.AddRange(Work.WorkExpeditionMenu.For(station, pawn));
            onAir.AddRange(Work.WorkContestMenu.For(station, pawn));
        }
        // Radio 0.254.0 (MC6): read from "On the air now", which counts an expedition or a contest only once it is on the air, not while announced.
        yield return Group("OnAir", "PhobosRadioCalls_OnAir".Translate(onAir.Count.Named("COUNT")).Resolve(), RadioTextures.CallsOnAir, onAir,
            OnAirNow.AnyOnHf && !hf ? "PhobosRadioDx_NoHf".Translate().Resolve() : "PhobosRadioCalls_OnAirNone".Translate().Resolve());
        // Radio 0.182.0 (SG14, SG15): hail a ship overhead, or a child asks her crew questions.
        var ships = Work.HailShipMenu.For(desk, pawn).ToList();
        yield return Group("Ships", "PhobosRadioCalls_Ships".Translate(ships.Count.Named("COUNT")).Resolve(), RadioTextures.CallsShips, ships,
            "PhobosRadioCalls_ShipsNone".Translate().Resolve());
        // Radio 0.133.0 (SS5): a picture to a radio friend or a settlement in reach.
        var pictures = Work.SendSstvMenu.For(station, pawn).ToList();
        yield return Group("Pictures", "PhobosRadioCalls_Pictures".Translate(pictures.Count.Named("COUNT")).Resolve(), RadioTextures.CallsPictures, pictures,
            "PhobosRadioCalls_PicturesNone".Translate().Resolve());
        var atDesk = new List<FloatMenuOption>();
        // Radio 0.132.0 (EM4) a bounce off an object in orbit; Radio 0.153.0 a lesson or a masterwork for another home; Radio 0.221.0 (CL18) a
        // tape; Radio 0.197.0 a code book.
        atDesk.AddRange(Work.WorkBounceMenu.For(station, pawn));
        // Radio 0.455.0 (MS3): meteor scatter.
        atDesk.AddRange(Work.WorkMeteorMenu.For(station, pawn));
        atDesk.AddRange(Work.HomeDataMenu.For(station, pawn));
        atDesk.AddRange(Work.RecordTapeMenu.For(desk, pawn));
        atDesk.AddRange(Work.CodeBookMenu.For(station, pawn));
        yield return Group("AtDesk", "PhobosRadioCalls_AtDesk".Translate(atDesk.Count.Named("COUNT")).Resolve(), RadioTextures.CallsAtDesk, atDesk,
            "PhobosRadioCalls_AtDeskNone".Translate().Resolve());
        // Radio 0.254.0 (MC8): the same calls in a window, for a long look.
        yield return new FloatMenuOption("PhobosRadioCalls_Window".Translate(), () => Window_RadioCalls.Open(station, pawn), RadioTextures.RadioCalls, Color.white);
    }

    /// <summary>How many factions the colony's stations reach, for "Call a faction... ({N} in reach)": the searches each kept a while.</summary>
    public static int InReach(Map map, Pawn pawn) =>
        Find.FactionManager.AllFactionsVisibleInViewOrder.Count(faction => !faction.IsPlayer && RadioDiplomacy.RequestReach(map, faction, pawn) != null);
}
