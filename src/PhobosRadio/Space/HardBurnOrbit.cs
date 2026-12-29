using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Hard Burn's things in orbit, for our radar (Radio 0.603.0; docs/development/things-in-orbit.md, "What is read by name"). Its places, its
/// named ships, its lifeboats, the sites of its contracts and the rocks its captains tell the player of. Read by name through this one file and
/// never changed: a name that is gone after an update goes to the log once, and what leaned on it falls back to the game's own answers.
/// <para>It names no licence, so nothing of it is copied; it was read to know which names to ask for.</para>
/// </summary>
public sealed class HardBurnOrbit : OrbitSource
{
    /// <summary>Its kinds of place, by the names its own list gives them.</summary>
    public enum PlaceKind { Derelict, Outpost, TradePost, Station, Starship, Other }

    readonly Type? placeObject, shipObject, boatsObject, contractObject, foeObject;
    readonly FieldInfo? place, placeId, placeKind, placeState, placeTile, stateFaction, rocks, rockObject, hidden, foeClaimed;
    readonly MethodInfo? region, places, showAgain, push;
    readonly Func<HashSet<int>>? promised;
    readonly Func<Map, bool>? shipInSpace;
    readonly Func<Map, int>? seeTiles;

    /// <summary>The rocks its captains told of, and where the player's ships in space are with how many tiles each sees: read at each look.</summary>
    readonly HashSet<WorldObject> toldRocks = new();
    readonly List<(PlanetTile Tile, int Tiles)> ships = new();

    /// <summary>The source, or null without Hard Burn.</summary>
    public static HardBurnOrbit? Make() => OptionalMods.IsActive(HeldSettings.HardBurn) ? new HardBurnOrbit() : null;

    HardBurnOrbit()
    {
        var missing = new List<string>();
        placeObject = Need(OptionalMods.TypeNamed("HardBurn.WorldObject_HBOrbitPlace"), "WorldObject_HBOrbitPlace");
        shipObject = Need(OptionalMods.TypeNamed("HardBurn.WorldObject_HBShip"), "WorldObject_HBShip");
        boatsObject = Need(OptionalMods.TypeNamed("HardBurn.WorldObject_HBBoats"), "WorldObject_HBBoats");
        contractObject = Need(OptionalMods.TypeNamed("HardBurn.WorldObject_HBContractSite"), "WorldObject_HBContractSite");
        foeObject = Need(OptionalMods.TypeNamed("HardBurn.MapParent_HBEnemyShip"), "MapParent_HBEnemyShip");
        foeClaimed = Need(AccessTools.Field("HardBurn.MapParent_HBEnemyShip:claimed"), "MapParent_HBEnemyShip.claimed");
        placeId = Need(AccessTools.Field("HardBurn.OrbitPlace:id"), "OrbitPlace.id");
        push = Need(AccessTools.Method("HardBurn.Region:Push"), "Region.Push");
        promised = Need(AccessTools.Method("HardBurn.GameComponent_HBWorldStations:Promised"), "GameComponent_HBWorldStations.Promised") is { } named
            ? AccessTools.MethodDelegate<Func<HashSet<int>>>(named) : null;
        place = Need(AccessTools.Field("HardBurn.WorldObject_HBOrbitPlace:place"), "WorldObject_HBOrbitPlace.place");
        placeKind = Need(AccessTools.Field("HardBurn.OrbitPlace:kind"), "OrbitPlace.kind");
        placeState = Need(AccessTools.Field("HardBurn.OrbitPlace:stationState"), "OrbitPlace.stationState");
        placeTile = Need(AccessTools.Field("HardBurn.OrbitPlace:tile"), "OrbitPlace.tile");
        places = Need(AccessTools.PropertyGetter("HardBurn.GameComponent_HBOrbitPlaces:Instance"), "GameComponent_HBOrbitPlaces.Instance");
        hidden = Need(AccessTools.Field("HardBurn.GameComponent_HBOrbitPlaces:hidden"), "GameComponent_HBOrbitPlaces.hidden");
        showAgain = Need(AccessTools.Method("HardBurn.GameComponent_HBOrbitPlaces:ShowAgain"), "GameComponent_HBOrbitPlaces.ShowAgain");
        stateFaction = Need(AccessTools.Field("HardBurn.HB_StationState:faction"), "HB_StationState.faction");
        region = Need(AccessTools.PropertyGetter("HardBurn.GameComponent_HBRegion:Instance"), "GameComponent_HBRegion.Instance");
        rocks = Need(AccessTools.Field("HardBurn.GameComponent_HBRegion:rocks"), "GameComponent_HBRegion.rocks");
        rockObject = Need(AccessTools.Field("HardBurn.HB_Rock:rock"), "HB_Rock.rock");
        shipInSpace = Need(AccessTools.Method("HardBurn.Encounters:IsShipInSpace"), "Encounters.IsShipInSpace") is { } inSpace
            ? AccessTools.MethodDelegate<Func<Map, bool>>(inSpace) : null;
        seeTiles = Need(AccessTools.Method("HardBurn.OrbitPlaces:SeeTiles"), "OrbitPlaces.SeeTiles") is { } sees
            ? AccessTools.MethodDelegate<Func<Map, int>>(sees) : null;
        if (missing.Count > 0)
            RadioMod.Logger.Warn($"{OptionalMods.NameOf(HeldSettings.HardBurn)} has changed, and our radar no longer finds these names in it: {string.Join(", ", missing)}. What it has in orbit is treated as the game's own where they were needed.");

        T? Need<T>(T? found, string name) where T : class
        {
            if (found == null) missing.Add(name);
            return found;
        }
    }

    public override bool Speaks(WorldObject thing) =>
        IsPlace(thing) || Is(shipObject, thing) || Is(boatsObject, thing) || Is(contractObject, thing) || Is(foeObject, thing) || toldRocks.Contains(thing);

    static bool Is(Type? type, WorldObject thing) => type != null && type.IsInstanceOfType(thing);

    public bool IsPlace(WorldObject thing) => Is(placeObject, thing);

    /// <summary>One of its captains' ships, which it moves each hour and puts back itself.</summary>
    public bool IsShip(WorldObject thing) => Is(shipObject, thing);

    public override void LookStarts()
    {
        toldRocks.Clear();
        ships.Clear();
        if (region?.Invoke(null, null) is { } component && rocks?.GetValue(component) is IEnumerable told && rockObject != null)
            foreach (object? rock in told)
                if (rock != null && rockObject.GetValue(rock) is WorldObject at) toldRocks.Add(at);
        if (shipInSpace == null || seeTiles == null) return;
        foreach (Map map in Find.Maps)
            if (map.Tile.Valid && shipInSpace(map)) ships.Add((map.Tile, seeTiles(map)));
    }

    // Colonists adrift in a lifeboat, the site of a contract the player took and the rock a captain spoke of (TO6): each was told to the player.
    public override bool Told(WorldObject thing) => Is(boatsObject, thing) || Is(contractObject, thing) || toldRocks.Contains(thing);

    // It puts a place or a ship on the world map only once its own rules have found it.
    public override bool FoundByItsOwnRules(WorldObject thing) => IsPlace(thing) || IsShip(thing);

    // A named ship is on the map only while a ship of the player's sees her; a place within that ship's own sight is seen too.
    public override bool InAShipsSight(WorldObject thing)
    {
        if (IsShip(thing)) return true;
        if (!IsPlace(thing)) return false;
        foreach ((PlanetTile tile, int tiles) in ships)
            if (tile.Layer == thing.Tile.Layer && Find.WorldGrid.TraversalDistanceBetween(tile, thing.Tile, true, tiles) <= tiles) return true;
        return false;
    }

    public override float SquareMetres(WorldObject thing, RadioRulesDef rules) =>
        IsShip(thing) || Is(foeObject, thing) ? rules.orbitShipSquareMetres : IsPlace(thing) ? SquareMetres(KindOf(thing), rules) : rules.orbitObjectSquareMetres;

    public static float SquareMetres(PlaceKind kind, RadioRulesDef rules) => kind switch
    {
        PlaceKind.Derelict or PlaceKind.Outpost => rules.orbitPostSquareMetres,
        PlaceKind.Station => rules.orbitStationSquareMetres,
        PlaceKind.Starship => rules.orbitStarshipSquareMetres,
        _ => rules.orbitObjectSquareMetres,
    };

    /// <summary>What kind of place it is.</summary>
    public PlaceKind KindOf(WorldObject thing) => KindOf(place?.GetValue(thing));

    PlaceKind KindOf(object? itsPlace) =>
        itsPlace != null && placeKind?.GetValue(itsPlace)?.ToString() is { } name && Enum.TryParse(name, out PlaceKind kind) ? kind : PlaceKind.Other;

    /// <summary>
    /// Whose it is. A place's own faction is never set: a station's is kept one step further in, and only once something has asked for it. It is
    /// read and never asked for here, since asking writes to that mod's part of the save.
    /// </summary>
    public override OrbitStand Stand(WorldObject thing, out Faction? faction)
    {
        faction = thing.Faction;
        if (IsShip(thing)) return faction == null ? OrbitStand.Unknown : StandOf(faction);
        // The other ship of a fight: where that mod gave her no faction, nobody has told whose she is.
        if (Is(foeObject, thing)) return faction == null ? OrbitStand.Unknown : StandOf(faction);
        if (Is(boatsObject, thing)) return OrbitStand.Ours;
        if (!IsPlace(thing)) return StandOf(faction);
        object? itsPlace = place?.GetValue(thing);
        switch (KindOf(itsPlace))
        {
            case PlaceKind.Derelict:
                return OrbitStand.Nobody;
            case PlaceKind.Outpost:
                return OrbitStand.Hostile;
        }
        faction = itsPlace != null && placeState?.GetValue(itsPlace) is { } state ? stateFaction?.GetValue(state) as Faction : null;
        if (faction is not { defeated: false }) faction = null;
        return faction == null ? OrbitStand.Unknown : StandOf(faction);
    }

    // A place's object goes while a ship of the player's lies there and is a new one after, so its own number is what lasts.
    public override string Key(WorldObject thing) =>
        IsPlace(thing) && place?.GetValue(thing) is { } itsPlace && placeId?.GetValue(itsPlace) is int id ? "hb-place:" + id : base.Key(thing);

    public override bool MayBeStruck(WorldObject thing) => !toldRocks.Contains(thing);

    public override string? NeverStruck(WorldObject thing)
    {
        if (Is(boatsObject, thing)) return "PhobosOrbitStrike_NeverBoats".Translate().Resolve();
        if (Is(contractObject, thing)) return "PhobosOrbitStrike_NeverContract".Translate().Resolve();
        // It moves her each hour and puts her back itself, so a hit on her would do nothing.
        if (IsShip(thing)) return "PhobosOrbitStrike_NeverShip".Translate().Resolve();
        if (Is(foeObject, thing)) return foeClaimed?.GetValue(thing) is true ? "PhobosOrbitStrike_NeverOurs".Translate().Resolve() : null;
        if (!IsPlace(thing)) return null;
        object? itsPlace = place?.GetValue(thing);
        // It keeps the arriving starship on the map whatever happens to her.
        if (KindOf(itsPlace) == PlaceKind.Starship) return "PhobosOrbitStrike_NeverStarship".Translate().Resolve();
        return itsPlace != null && placeId?.GetValue(itsPlace) is int id && promised?.Invoke().Contains(id) == true
            ? "PhobosOrbitStrike_NeverContract".Translate().Resolve() : null;
    }

    public override Map? OpenMap(WorldObject thing) => Is(foeObject, thing) && thing is MapParent { HasMap: true } ship ? ship.Map : null;

    // How far one deed moves a force in the region: that mod's own run from 0.02 to 0.15 [A].
    const float PiratesBroken = -0.1f, TradeHit = -0.04f, TradeBroken = -0.1f;

    bool MovesTrade(WorldObject thing) => push != null && IsPlace(thing) && KindOf(thing) is PlaceKind.Station or PlaceKind.TradePost;

    public override string? WhatFollows(WorldObject thing) => MovesTrade(thing) ? "PhobosOrbitStrike_AskTrade".Translate().Resolve() : null;

    /// <summary>
    /// The region hears of it, by the call its modding guide promises: fewer pirates once an outpost is broken, and less trade for a hit on a station or a
    /// trading post, more so where it breaks up.
    /// </summary>
    public override string? Struck(WorldObject thing, OrbitStand stand, bool brokeUp)
    {
        if (IsPlace(thing) && KindOf(thing) == PlaceKind.Outpost && brokeUp)
            return Push("Pirates", PiratesBroken, thing) ? "PhobosOrbitStrike_PiratesWeaker".Translate().Resolve() : null;
        if (!MovesTrade(thing)) return null;
        return Push("Trade", brokeUp ? TradeBroken : TradeHit, thing) ? "PhobosOrbitStrike_TradeSuffers".Translate().Resolve() : null;
    }

    bool Push(string force, float by, WorldObject thing)
    {
        if (push?.GetParameters() is not { Length: 5 } wants || !wants[0].ParameterType.IsEnum) return false;
        // "Deed" is that mod's own word for a reason given as a sentence.
        push.Invoke(null, new[] { Enum.Parse(wants[0].ParameterType, force), by, "Deed", "PhobosOrbitStrike_RegionWhy".Translate(thing.LabelCap.Named("THING")).Resolve() });
        return true;
    }

    public override bool HidesPlaces => true;

    /// <summary>
    /// The places it still hides (TO5). It keeps them on a public list, and shows one by the same quiet call it uses for the place a contract names.
    /// </summary>
    public override IEnumerable<HiddenInOrbit> Hidden(RadioRulesDef rules)
    {
        if (placeTile == null || showAgain == null || places?.Invoke(null, null) is not { } component || hidden?.GetValue(component) is not IEnumerable all) yield break;
        foreach (object? itsPlace in all)
            if (itsPlace != null && placeTile.GetValue(itsPlace) is PlanetTile { Valid: true } tile)
                yield return new HiddenInOrbit(tile, SquareMetres(KindOf(itsPlace), rules), () => showAgain.Invoke(component, new[] { itsPlace }) as WorldObject);
    }

    public override string? StandLine(WorldObject thing)
    {
        if (!IsPlace(thing)) return null;
        OrbitStand stand = Stand(thing, out Faction? faction);
        return (stand, faction) switch
        {
            (OrbitStand.Nobody, _) => "PhobosOrbit_StandNobody".Translate(),
            (OrbitStand.Hostile, null) => "PhobosOrbit_StandPirates".Translate(),
            (OrbitStand.Hostile, _) => "PhobosOrbit_StandHostile".Translate(faction.NameColored.Named("FACTION")).Resolve(),
            (OrbitStand.Peace, not null) => "PhobosOrbit_StandPeace".Translate(faction.NameColored.Named("FACTION")).Resolve(),
            (OrbitStand.Unknown, _) => "PhobosOrbit_StandUnknown".Translate(),
            _ => null,
        };
    }
}
