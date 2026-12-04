using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Mail;

/// <summary>
/// The colony's one line about its mail (Framework 0.439.0; docs/development/radio-mail.md, the owner's "an alert and a lamp on the station as it waits in the inbox"):
/// "3 new in the mail at Amber Eyrie", never a line a message. A click opens the mail.
/// <para>Cost: one comparison of numbers while nothing has changed.</para>
/// </summary>
public class Alert_PhobosMail : Alert
{
    const int MostLines = 8;

    public Alert_PhobosMail() => defaultPriority = AlertPriority.Medium;

    public override string GetJumpToTargetsText => "PhobosMail_AlertClick".Translate();

    public override AlertReport GetReport() => PhobosMail.Unread > 0 ? AlertReport.Active : AlertReport.Inactive;

    public override string GetLabel()
    {
        NamedArgument count = PhobosMail.Unread.Named("COUNT");
        // All of it for one place: say which, where the colony has more than one.
        MapParent? home = null;
        foreach (PhobosMessage message in PhobosMail.Messages)
        {
            if (message.read || message.told == MailTelling.InboxOnly) continue;
            if (message.home is not { Destroyed: false } at || home != null && home != at) return "PhobosMail_Alert".Translate(count);
            home = at;
        }
        return home == null || Find.Maps.Count(map => map.IsPlayerHome) < 2 ? "PhobosMail_Alert".Translate(count) : "PhobosMail_AlertAt".Translate(count, home.Label.Named("HOME"));
    }

    public override TaggedString GetExplanation()
    {
        var waiting = PhobosMail.Messages.Where(message => !message.read && message.told != MailTelling.InboxOnly).OrderByDescending(message => message.grade).ThenBy(message => message.arrivedAt).ToList();
        string lines = waiting.Take(MostLines).Select(message => "PhobosMail_AlertLine".Translate(message.from.Named("FROM"), message.subject.Named("SUBJECT"),
            ("PhobosMail_Grade" + message.grade).Translate().Named("GRADE")).Resolve()).ToLineList("  - ");
        if (waiting.Count > MostLines) lines += "\n" + "PhobosMail_AlertMore".Translate((waiting.Count - MostLines).Named("COUNT")).Resolve();
        return "PhobosMail_AlertDesc".Translate() + "\n\n" + lines;
    }

    protected override void OnClick() => PhobosMail.Open();
}
