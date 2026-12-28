using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// On a bomb too heavy to be made whole (Framework 0.963.0, slice rb-s3; docs/development/ramp-bombs.md, RB23 to RB29): the item is its empty case, which
/// haulers fill once it is aboard, and somebody then fuzes. In XML, on an item that hangs on a station.
/// </summary>
public class CompProperties_PhobosBombFilling : CompProperties
{
    /// <summary>What the finished bomb weighs, kilograms. The item's own Mass is its empty case's.</summary>
    public float filledKilograms;
    /// <summary>What goes into it, and how much of each.</summary>
    public List<ThingDefCountClass> filling = new();
    /// <summary>Setting its fuze: the least Crafting it asks, and the work, in ticks at ordinary speed [authored: an hour].</summary>
    public int fuzeSkill = 8;
    public int fuzeTicks = 2500;

    public CompProperties_PhobosBombFilling() => compClass = typeof(CompPhobosBombFilling);

    public static CompProperties_PhobosBombFilling? Of(ThingDef? def) => def?.GetCompProperties<CompProperties_PhobosBombFilling>();

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (filledKilograms <= parentDef.BaseMass) yield return parentDef.defName + ": a filled bomb weighs more than its case (filledKilograms)";
        if (filling.Count == 0 || filling.Any(static f => f.thingDef == null || f.count < 1)) yield return parentDef.defName + ": a bomb that is filled says with what (filling)";
        if (fuzeSkill is < 0 or > 20 || fuzeTicks < 0) yield return parentDef.defName + ": fuzeSkill is from 0 to 20, and fuzeTicks not below 0";
        if (parentDef.stackLimit != 1) yield return parentDef.defName + ": a bomb counts its own filling, so its stackLimit is 1";
        if (parentDef.GetModExtension<PhobosCarriedStoreExtension>() == null) yield return parentDef.defName + ": a bomb filled aboard hangs on a station (PhobosCarriedStoreExtension)";
    }
}

/// <summary>What is in one such bomb, whether its fuze is set, and how long a fire has been at it. Saved with the bomb.</summary>
public class CompPhobosBombFilling : ThingComp
{
    List<ThingDefCountClass> held = new();
    bool fuzed;
    float fuzeDone;
    /// <summary>The tick a fire reached it, or below 0.</summary>
    int fireSince = -1;

    public CompProperties_PhobosBombFilling Props => (CompProperties_PhobosBombFilling)props;

    int Held(ThingDef what)
    {
        for (int i = 0; i < held.Count; i++)
        {
            if (held[i].thingDef == what) return held[i].count;
        }
        return 0;
    }

    /// <summary>How full it is, from 0 to 1. One whose fuze is set is full, whatever another mod's filling would ask of a new one.</summary>
    public double Share => fuzed ? 1 : BombFillingRule.Share(Props.filling.Select(f => (Held(f.thingDef), f.count)).ToList());

    public BombStage Stage => BombFillingRule.Stage(Share, fuzed);

    /// <summary>What it weighs now.</summary>
    public float Kilograms => (float)BombFillingRule.Kilograms(parent.def.BaseMass, Props.filledKilograms, Share);

    /// <summary>What the things in it weigh as they were carried to it.</summary>
    public float FillingKilograms => held.Sum(static f => f.thingDef.BaseMass * f.count);

    /// <summary>What it still wants, each kind of thing once.</summary>
    public IEnumerable<(ThingDef What, int Count)> Wants()
    {
        if (fuzed) yield break;
        for (int i = 0; i < Props.filling.Count; i++)
        {
            ThingDefCountClass wanted = Props.filling[i];
            int missing = wanted.count - Held(wanted.thingDef);
            if (missing > 0) yield return (wanted.thingDef, missing);
        }
    }

    /// <summary>So many of a thing go into it.</summary>
    public void Fill(ThingDef what, int count)
    {
        for (int i = 0; i < held.Count; i++)
        {
            if (held[i].thingDef != what) continue;
            held[i].count += count;
            return;
        }
        held.Add(new ThingDefCountClass(what, count));
    }

    /// <summary>The share of setting its fuze that is done.</summary>
    public float FuzeShare => Props.fuzeTicks <= 0 ? 1f : Mathf.Clamp01(fuzeDone / Props.fuzeTicks);

    /// <summary>So much work on its fuze; true once it is set.</summary>
    public bool WorkOnFuze(float work)
    {
        if (Stage != BombStage.Fuzing) return fuzed;
        fuzeDone += work;
        return fuzed = fuzeDone >= Props.fuzeTicks;
    }

    /// <summary>What a fire does to it at this look (RB29).</summary>
    public BombFire FireLook(bool burning) => BombFillingRule.Fire(burning, Share, Find.TickManager.TicksGame, ref fireSince);

    /// <summary>The seconds left before the fire sets it off, or null while none is at it.</summary>
    public int? FireSecondsLeft => fireSince < 0 ? null : Mathf.Max(0, Mathf.CeilToInt((BombFillingRule.FireTicks - (Find.TickManager.TicksGame - fireSince)) / 60f));

    /// <summary>Everything in it is set down round a place, less the share that is lost, and it is an empty case again. How many things that was, and how
    /// many it held.</summary>
    public (int Down, int Had) Empty(IntVec3 at, Map map, double lost)
    {
        int down = 0, had = 0;
        foreach (ThingDefCountClass each in held)
        {
            had += each.count;
            for (int left = BombFillingRule.Kept(each.count, lost); left > 0;)
            {
                Thing thing = ThingMaker.MakeThing(each.thingDef);
                thing.stackCount = Math.Min(left, each.thingDef.stackLimit);
                left -= thing.stackCount;
                int count = thing.stackCount;
                if (GenPlace.TryPlaceThing(thing, at, map, ThingPlaceMode.Near)) down += count;
            }
        }
        held.Clear();
        fuzed = false;
        fuzeDone = 0f;
        fireSince = -1;
        return (down, had);
    }

    /// <summary>How it stands, in words: how full, whether its fuze is set, and how long a fire leaves it.</summary>
    public string State()
    {
        if (FireSecondsLeft is { } seconds) return "PhobosBomb_StateFire".Translate(seconds.Named("SECONDS")).Resolve();
        return Stage switch
        {
            BombStage.Ready => "PhobosBomb_StateReady".Translate().Resolve(),
            BombStage.Fuzing => (fuzeDone > 0f ? "PhobosBomb_StateFuzing" : "PhobosBomb_StateFilled").Translate(FuzeShare.ToStringPercent().Named("SHARE")).Resolve(),
            _ => "PhobosBomb_StateFilling".Translate(((float)Share).ToStringPercent().Named("SHARE")).Resolve(),
        };
    }

    // One with something in it weighs it wherever it is, so it is never lighter in a hold than on a station.
    public override float GetStatOffset(StatDef stat) => stat == StatDefOf.Mass ? Kilograms - parent.def.BaseMass : 0f;

    public override string TransformLabel(string label) => held.Count > 0 || fuzed ? label : "PhobosBomb_EmptyCase".Translate(label.Named("BOMB")).Resolve();

    public override string CompInspectStringExtra() => (held.Count == 0 && !fuzed ? "PhobosBomb_InspectCase".Translate(Filling().Named("FILLING")).Resolve() : State()).CapitalizeFirst();

    /// <summary>What fills it, in words: "800 FSX, 300 Prometheum".</summary>
    string Filling() => Props.filling.Select(static f => f.count + " " + f.thingDef.label).ToCommaList();

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref held, "PhobosBomb_Held", LookMode.Deep);
        Scribe_Values.Look(ref fuzed, "PhobosBomb_Fuzed");
        Scribe_Values.Look(ref fuzeDone, "PhobosBomb_FuzeDone");
        Scribe_Values.Look(ref fireSince, "PhobosBomb_FireSince", -1);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        held ??= new List<ThingDefCountClass>();
        // A filling of a mod that is no longer there.
        held.RemoveAll(static f => f?.thingDef == null || f.count < 1);
    }
}

/// <summary>What a thing on a station weighs: its own Mass, and for a bomb filled there, as much of the finished bomb as is in it. Every sum of a station's
/// weight asks here.</summary>
public static class StoreWeight
{
    /// <summary>One as it is flown: what a plan and what fits are judged by.</summary>
    public static float Full(ThingDef store) => CompProperties_PhobosBombFilling.Of(store)?.filledKilograms ?? store.BaseMass;

    /// <summary>One as it is now.</summary>
    public static float Now(Thing thing) => thing.TryGetComp<CompPhobosBombFilling>()?.Kilograms ?? thing.def.BaseMass;

    /// <summary>One as people handle it: the case, and what was carried to it.</summary>
    public static float Handled(Thing thing) => thing.def.BaseMass + (thing.TryGetComp<CompPhobosBombFilling>()?.FillingKilograms ?? 0f);
}
