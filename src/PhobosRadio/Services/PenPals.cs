using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Correspondence;
using Phobos.Framework.Identity;
using Phobos.Framework.Mail;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Somebody one of the colony's could write to: who, how they know each other (as <see cref="PenPalRule.FirstTrust"/> names it), and how likely it is to be them.</summary>
public sealed record PenPalPerson(Pawn Pawn, string How, float Weight);

/// <summary>
/// Friends by letter (Radio 0.225.0; docs/development/radio-care-mail.md, CL36 to CL39): what the whole colony has of them together, for every kind whose worker is a <see cref="PenPalWorker"/>.
/// <para>Cost: a walk over the few pairs there are, when somebody with time off looks for something to do.</para>
/// </summary>
public static class PenPals
{
    /// <summary>When anybody last asked to come and live here, as a tick since the world began; and the two who are not to write to each other again, by the player's word.</summary>
    static long askedAt = -1;
    static HashSet<string> stopped = new();

    static long Now => Find.TickManager.TicksAbs;

    public static void Clear()
    {
        askedAt = -1;
        stopped = new HashSet<string>();
    }

    public static void ExposeData()
    {
        Scribe_Values.Look(ref askedAt, "PhobosPenAskedAt", -1);
        Scribe_Collections.Look(ref stopped, "PhobosPenStopped", LookMode.Value);
        stopped ??= new HashSet<string>();
    }

    internal static double DaysSinceAsked => askedAt < 0 ? double.PositiveInfinity : (Now - askedAt) / (double)GenDate.TicksPerDay;
    internal static void Asked() => askedAt = Now;

    static string KeyOf(int one, string text, int other, string otherText) => one < other ? text + "|" + otherText : otherText + "|" + text;
    internal static bool Stopped(Pawn one, Pawn other) =>
        stopped.Count > 0 && stopped.Contains(KeyOf(Persons.Of(one), Persons.TextOf(one), Persons.Of(other), Persons.TextOf(other)));

    /// <summary>The player's word that these two write no more: it ends quietly, and they do not begin again.</summary>
    public static void Stop(PhobosCorrespondence pair)
    {
        // By the two the pair holds, whoever may be awake in their bodies.
        string ours = Persons.TextOf(pair.OursPerson, pair.ours), other = Persons.TextOf(pair.OtherPerson, pair.other);
        if (ours.Length > 0 && other.Length > 0) stopped.Add(KeyOf(pair.OursPerson, ours, pair.OtherPerson, other));
        pair.SetFact(PenPalWorker.Over, "stopped");
        Correspondences.End(pair);
    }

    /// <summary>Every pair whose worker is one of these.</summary>
    internal static IEnumerable<(PhobosCorrespondence Pair, PenPalWorker Worker)> All
    {
        get
        {
            foreach (PhobosCorrespondence pair in Correspondences.All)
                if (pair.def?.Worker is PenPalWorker worker) yield return (pair, worker);
        }
    }

    /// <summary>The friend by letter one of the colony's has among a faction's people, for a talk by radio; or null.</summary>
    internal static Pawn? FriendOf(Pawn colonist, Faction faction)
    {
        foreach ((PhobosCorrespondence pair, PenPalWorker worker) in All)
            if (worker.AreFriends && pair.IsOurs(colonist) && pair.other is { Dead: false, Destroyed: false } other && other.Faction == faction) return other;
        return null;
    }

    /// <summary>Two who talk by radio write to each other too: an hour's talk is worth a little of a letter.</summary>
    internal static void Talked(Pawn colonist, Pawn friend, float hours)
    {
        foreach ((PhobosCorrespondence pair, PenPalWorker worker) in All)
            if (worker.AreFriends && pair.IsOurs(colonist) && pair.IsOther(friend))
            {
                float before = pair.trust;
                Correspondences.Closer(pair, PenPalRule.TrustPerHour * hours);
                // Test row 1896: the trust of the two who write, before their talk by radio and after.
                if (Seen.Wants("radio.pen-talked", colonist))
                    Seen.Note("radio.pen-talked", colonist, friend.LabelShort, null, new[]
                    {
                        new KeyValuePair<string, double>("before", before), new KeyValuePair<string, double>("after", pair.trust), new KeyValuePair<string, double>("gained", pair.trust - before),
                    });
                return;
            }
    }

    /// <summary>The letter somebody has waiting to be written by their own hand, the one that has waited longest first; or null.</summary>
    internal static (PhobosCorrespondence Pair, PenPalWorker Worker)? ToWrite(Pawn writer)
    {
        (PhobosCorrespondence, PenPalWorker)? best = null;
        long since = long.MaxValue;
        foreach ((PhobosCorrespondence pair, PenPalWorker worker) in All)
            if (worker.WritesNow(pair, writer) && pair.When(PenPalWorker.WriteAt) is var at && at < since) (since, best) = (at, (pair, worker));
        return best;
    }
}
