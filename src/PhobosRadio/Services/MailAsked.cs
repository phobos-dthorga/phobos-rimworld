using System;
using Phobos.Framework.Mail;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

// What can be asked of a town (Radio 0.191.0; docs/development/radio-mail.md, slice 4): each a small asking that goes there, and an answer that comes home by whatever carries it.

/// <summary>What they sell, what they pay, and how much silver they have.</summary>
public sealed class SatelliteMailPrices : SatelliteMailWorker
{
    public override string? Refusal(Map home, MapParent far) => far is Settlement town ? TownPrices.Refusal(town) : null;
    public override void Answered(SatelliteMailItem item, Map home, Settlement town) => TownPrices.Answered(item, home, town, Reply(home, town));
}

/// <summary>How things stand where they are.</summary>
public sealed class SatelliteMailNews : SatelliteMailWorker
{
    public override void Answered(SatelliteMailItem item, Map home, Settlement town) => TownNews.Answered(item, home, town, Reply(home, town));
}

/// <summary>When HF will be open in the coming week, and to whom.</summary>
public sealed class SatelliteMailOpenings : SatelliteMailWorker
{
    public override string? Refusal(Map home, MapParent far) => far is Settlement town ? HfWeek.Refusal(home, town) : null;
    public override void Answered(SatelliteMailItem item, Map home, Settlement town) => HfWeek.Answered(item, home, town, Reply(home, town));
}

/// <summary>Something they know of, and where.</summary>
public sealed class SatelliteMailLead : SatelliteMailWorker
{
    public override void Answered(SatelliteMailItem item, Map home, Settlement town) => TownLeads.Answered(item, home, town, Reply(home, town));
}

[DefOf]
public static class AskedDefOf
{
    public static PhobosMailKindDef PhobosRadio_Prices = null!;
    public static PhobosMailKindDef PhobosRadio_TownNews = null!;
    public static PhobosMailKindDef PhobosRadio_Openings = null!;
    public static PhobosMailKindDef PhobosRadio_Lead = null!;

    static AskedDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(AskedDefOf));
}
