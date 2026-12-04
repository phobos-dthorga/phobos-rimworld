using System.Collections.Generic;
using Phobos.Framework.Mail;
using RimWorld;
using Verse;

namespace Phobos.Farming;

/// <summary>
/// A home's fields that wait for something it has none of, for its reports (Farming 0.10.0; docs/development/radio-mail.md, ML19): what each field's Soil tab says, from afar.
/// <para>Cost: once a day for each home that reports, the same look at each field that those who spread take.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class SoilNews
{
    static SoilNews() => PhobosReports.AddStanding("the fields", Of);

    static IEnumerable<PhobosNews> Of(Map home)
    {
        if (!SoilCare.On) yield break;
        // One line for each thing lacked, however many fields wait for it.
        var waiting = new Dictionary<ThingDef, int>();
        foreach (Zone zone in home.zoneManager.AllZones)
        {
            if (zone is not Zone_Growing growing || SoilCare.Of(growing) is not { } soil) continue;
            SoilCare.WorkOn(growing, soil);
            if (soil.lacks is { } lacks) waiting[lacks] = waiting.GetValueOrDefault(lacks) + 1;
        }
        foreach ((ThingDef goods, int fields) in waiting)
        {
            if (Seen.Wants("farming.news-lacks")) Seen.Note("farming.news-lacks", null, home.Parent.LabelCap + ": " + goods.label);
            yield return new PhobosNews("field:" + goods.defName, "PhobosFarming_NewsLacks".Translate(fields.Named("COUNT"), goods.label.Named("GOODS")).Resolve(), trouble: true);
        }
    }
}
