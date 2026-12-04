using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Skills;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Pilots overheard (Radio 0.213.0; docs/development/living-region.md, LR8): with an air band radio at home and somebody listening, a flight that passes near is heard once, at its nearest, and is a line in
/// the radio's log. The link budget decides, as for every contact. Somebody who has lost the way asks for it.
/// <para>Cost: one sum for each home when a flight is added, and one evaluation of the home's stations as it passes.</para>
/// </summary>
public static class SkyHearing
{
    /// <summary>The farthest a pilot is listened for, in tiles (the record's own figure, authored). From 10,000 m the sum alone would reach across half the planet, and the log would hold nothing else.</summary>
    public const float FarthestTiles = 40f;

    /// <summary>A regular flight is written down this often, and after that everybody knows its voice.</summary>
    const int LoggedTimes = 2;

    /// <summary>When a flight passes nearest to a home that may hear it; -1 for never.</summary>
    internal static int When(SkyFlight flight)
    {
        double nearest = FarthestTiles, at = -1.0;
        foreach (PlanetTile home in SkyPlans.Homes())
        {
            double tiles = flight.Way.TilesFrom(home, out double share);
            if (tiles > nearest) continue;
            (nearest, at) = (tiles, share);
        }
        // One that passes overhead as it sets out or comes down is heard a little later, or sooner.
        return at < 0.0 ? -1 : flight.start + (int)((flight.end - flight.start) * Math.Clamp(at, 0.05, 0.95));
    }

    /// <summary>It passes now: who hears it, if anybody.</summary>
    internal static void Listen(SkyFlight flight)
    {
        if (flight.def.radio is not { } set || SettlementRadios.EndFor(set) is not { } end) return;
        int now = Find.TickManager.TicksGame;
        var pilot = new RelayNode(end, flight.Way.TileAt(flight.ShareAt(now)), flight.craft, flight, SiteMetres: flight.MetresAt(now), Airborne: true, Moving: true);
        if (TownOwners.HomeHearing(pilot) is not { } listener) return;
        flight.heard = true;
        if (Seen.Wants("radio.sky-heard", listener, flight.def.reason.ToString())) Seen.Note("radio.sky-heard", listener, flight.Label(places: true), flight.def.reason.ToString());
        string said = flight.def.heard.RandomElement().Formatted(listener.LabelShort.Named("LISTENER"), flight.faction.Name.Named("FACTION"), flight.fromName.Named("FROM"), flight.toName.Named("TO"),
            flight.craft.Named("CRAFT")).Resolve();
        if (GameComponent_PhobosSky.Current?.RouteOf(flight.route) is { } route && route.heard++ >= LoggedTimes) return;
        RadioLog.Add(RadioLogKind.World, said);
        if (flight.def.reason == SkyReason.Lost) LostPilot.Asks(flight, listener, said);
    }
}

/// <summary>A pilot who has lost the way (LR6): talked home by whoever listens, for nothing but a good deed.</summary>
public static class LostPilot
{
    /// <summary>What a faction thinks of it, in goodwill (authored).</summary>
    public const int Goodwill = 6;

    /// <summary>How sure somebody is without a radar, by their Intellectual skill (authored): from a map and what the pilot says of the hills.</summary>
    public static float Chance(Pawn colonist) => Mathf.Clamp01(0.35f + 0.05f * SkillLifts.OwnLevel(colonist, SkillDefOf.Intellectual));

    internal static void Asks(SkyFlight flight, Pawn listener, string said)
    {
        if (flight.faction.HostileTo(Faction.OfPlayer) || listener.MapHeld is not { } map) return;
        var letter = (ChoiceLetter_PhobosLostPilot)LetterMaker.MakeLetter(SkyTrafficDefOf.PhobosRadio_LostPilot);
        letter.Set(flight, map, said);
        Find.LetterStack.ReceiveLetter(letter);
    }

    /// <summary>Whether a radar of this home sees them, and so can say exactly where they are.</summary>
    internal static bool OnRadar(Map home, int flight) => MapComponent_PhobosRadar.For(home).Contacts().Exists(contact => contact.Key is SkyFlight seen && seen.id == flight);

    internal static void TalkHome(Map home, Faction faction, int flight, Pawn colonist)
    {
        bool radar = OnRadar(home, flight), found = radar || Rand.Chance(Chance(colonist));
        NamedArgument who = colonist.LabelShort.Named("COLONIST"), whose = faction.Name.Named("FACTION");
        string text = (radar ? "PhobosSkyLost_ByRadar".Translate(who, whose) : found ? "PhobosSkyLost_BySkill".Translate(who, whose) : "PhobosSkyLost_Failed".Translate(who, whose)).Resolve();
        RadioLog.Add(RadioLogKind.World, text);
        Messages.Message(text, home.Parent, found ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NeutralEvent, historical: false);
        colonist.skills?.Learn(SkillDefOf.Intellectual, WorldRule.RunnerSkillXp);
        // They got home either way, and remember who tried: less, where it was no help.
        RadioFavours.Thank(faction, found ? Goodwill : 1, SkyTrafficDefOf.PhobosRadio_TalkedPilotHome);
        string how = radar ? "by radar" : found ? "by skill" : "no help";
        if (Seen.Wants("radio.sky-lost-pilot", colonist, how)) Seen.Note("radio.sky-lost-pilot", colonist, faction.Name, how);
    }
}

/// <summary>A lost pilot's call: talk them home, or leave them to it.</summary>
public class ChoiceLetter_PhobosLostPilot : ChoiceLetter
{
    Faction? faction;
    Map? home;
    int flight, until;

    public void Set(SkyFlight lost, Map map, string said)
    {
        (faction, home, flight) = (lost.faction, map, lost.id);
        // As long as they have fuel, and never so short that nobody can read it.
        until = Math.Max(lost.Ends, Find.TickManager.TicksGame + GenDate.TicksPerHour * 2);
        relatedFaction = lost.faction;
        lookTargets = new LookTargets(map.Parent);
        Label = "PhobosSkyLost_Label".Translate();
        Text = said + "\n\n" + (LostPilot.OnRadar(map, flight) ? "PhobosSkyLost_TextRadar" : "PhobosSkyLost_Text").Translate(LostPilot.Goodwill.Named("GOODWILL"), lost.faction.Name.Named("FACTION")).Resolve();
    }

    bool Over => Find.TickManager.TicksGame >= until;

    public override bool CanShowInLetterStack => base.CanShowInLetterStack && !Over;

    public override IEnumerable<DiaOption> Choices
    {
        get
        {
            if (ArchivedOnly || Over || faction == null || home == null || !Find.Maps.Contains(home))
            {
                yield return Option_Close;
                yield break;
            }
            Pawn? colonist = RadioWatch.Reaches(home);
            var yes = new DiaOption(colonist == null ? "PhobosSkyLost_Yes".Translate()
                : LostPilot.OnRadar(home, flight) ? "PhobosSkyLost_YesRadar".Translate(colonist.LabelShort.Named("COLONIST"))
                : "PhobosSkyLost_YesChance".Translate(colonist.LabelShort.Named("COLONIST"), LostPilot.Chance(colonist).ToStringPercent().Named("CHANCE")))
            {
                action = () =>
                {
                    LostPilot.TalkHome(home, faction, flight, colonist!);
                    Find.LetterStack.RemoveLetter(this);
                },
                resolveTree = true,
            };
            if (colonist == null) yes.Disable("PhobosSkyLost_Nobody".Translate());
            yield return yes;
            yield return new DiaOption("PhobosSkyLost_No".Translate()) { action = () => Find.LetterStack.RemoveLetter(this), resolveTree = true };
            yield return Option_Postpone;
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref faction, "PhobosSkyLostFaction");
        Scribe_References.Look(ref home, "PhobosSkyLostHome");
        Scribe_Values.Look(ref flight, "PhobosSkyLostFlight");
        Scribe_Values.Look(ref until, "PhobosSkyLostUntil");
    }
}
