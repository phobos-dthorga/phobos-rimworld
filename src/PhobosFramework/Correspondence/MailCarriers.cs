using System.Collections.Generic;
using Phobos.Framework.Mail;
using Verse;

namespace Phobos.Framework.Correspondence;

/// <summary>
/// Something that takes a letter from one of two people who write to each other to the other (Framework 0.470.0; docs/development/radio-care-mail.md, CL9). Whoever carries mail brings one;
/// a mod with pigeons would bring its own. When the letter is there, the carrier says so with <see cref="Correspondences.Arrived"/>, and when it never will be, with <see cref="Correspondences.Lost"/>.
/// </summary>
public interface IMailCarrier
{
    /// <summary>Which is asked first, the lowest: one that is sooner and simpler goes before one that is slower.</summary>
    int Order { get; }

    /// <summary>Whether it is for these two at all, as they are now. Cheap: nothing of the way itself is worked out.</summary>
    bool Serves(PhobosCorrespondence pair);

    /// <summary>Why it cannot take a letter now, in the player's words, or null.</summary>
    /// <param name="fromOurs">From <see cref="PhobosCorrespondence.ours"/> to <see cref="PhobosCorrespondence.other"/>, and not back.</param>
    string? Refusal(PhobosCorrespondence pair, bool fromOurs, float kilobytes);

    /// <summary>Takes it. False where it cannot after all, and then nothing has happened.</summary>
    bool Take(PhobosCorrespondence pair, PhobosMessage letter, bool fromOurs);
}

/// <summary>Every carrier there is, and the one that serves two people.</summary>
public static class MailCarriers
{
    static readonly List<IMailCarrier> carriers = new() { new ByHandCarrier() };

    /// <summary>Adds one, from a mod's start-up code.</summary>
    public static void Register(IMailCarrier carrier)
    {
        carriers.Add(carrier);
        carriers.Sort(static (a, b) => a.Order.CompareTo(b.Order));
    }

    /// <summary>The first that is for these two and could take a letter now, or null with why the first that is for them cannot.</summary>
    public static IMailCarrier? For(PhobosCorrespondence pair, bool fromOurs, float kilobytes, out string? why)
    {
        why = null;
        bool any = false;
        foreach (IMailCarrier carrier in carriers)
        {
            if (!carrier.Serves(pair)) continue;
            any = true;
            if (carrier.Refusal(pair, fromOurs, kilobytes) is not { } no) return carrier;
            why ??= no;
        }
        if (!any) why = "PhobosWriters_NoCarrier".Translate(pair.otherName.Named("OTHER")).Resolve();
        return null;
    }

    /// <summary>Sends a letter by whatever takes it. False where nothing does.</summary>
    public static bool Send(PhobosCorrespondence pair, PhobosMessage letter, bool fromOurs) =>
        For(pair, fromOurs, letter.kilobytes, out _) is { } carrier && carrier.Take(pair, letter, fromOurs);
}

/// <summary>A note left for somebody at the same home: it needs nothing, and is there at once.</summary>
public sealed class ByHandCarrier : IMailCarrier
{
    public int Order => 0;

    public bool Serves(PhobosCorrespondence pair) => pair is { ours: { Spawned: true } ours, other: { Spawned: true, IsColonist: true } other } && ours.Map == other.Map && ours.Map.IsPlayerHome;

    public string? Refusal(PhobosCorrespondence pair, bool fromOurs, float kilobytes) => null;

    public bool Take(PhobosCorrespondence pair, PhobosMessage letter, bool fromOurs)
    {
        Map home = pair.ours!.Map;
        letter.To(home.Parent);
        return Correspondences.Arrived(pair.id, letter, fromOurs, home);
    }
}
