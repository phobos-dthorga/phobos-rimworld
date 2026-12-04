using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Verse;

namespace Phobos.Dosing.Services;

/// <summary>People a home has nothing in stock for, for its reports (Medical 0.46.0; docs/development/radio-mail.md, ML19): what the alert says, from afar, and only where that alert is on.</summary>
[StaticConstructorOnStartup]
public static class CareNews
{
    static CareNews() => PhobosReports.AddStanding("medicines that are lacking", Of);

    static IEnumerable<PhobosNews> Of(Map home)
    {
        foreach (IGrouping<string, UnmetCare> lacking in CareStock.Unmet(home).GroupBy(unmet => unmet.What))
        {
            if (Phobos.Medical.Seen.Wants("medical.news-lacking")) Phobos.Medical.Seen.Note("medical.news-lacking", null, home.Parent.LabelCap + ": " + lacking.Key);
            yield return new PhobosNews("care:" + lacking.Key, "PhobosDosing_NewsLacking".Translate(lacking.Key.Named("WHAT"), lacking.Select(unmet => unmet.Pawn.LabelShort).ToCommaList(useAnd: true).Named("WHO")).Resolve(),
                trouble: true);
        }
    }
}
