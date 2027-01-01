using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Persistence;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Identity;

/// <summary>
/// People who exist twice (Framework 0.473.0; docs/development/identity-keepsakes-and-duplicates.md, DU1 to DU7): Anomaly's copies, read from the
/// number the game gives every copy and its original (<c>duplicateOf</c>, the first original's ID number). A copy's papers are a mirrored copy of the
/// original's, show its hidden fault as cracks, and can be issued again under a name of its own; the moods behind the setting "Duplicates notice who
/// they are". Other mods hear of each copy through <see cref="Made"/>, as the Radio Framework does for a copy's licence and letters (DU2, DU5).
/// <para>Cost: nothing per tick. Two numbers are read off a person when their cards are gathered; a copy is settled once, the tick after it is made.</para>
/// </summary>
public static class Duplicates
{
    static GameComponent_PhobosIdentity? Kept => IdentityCards.Kept;

    static bool Noticed => FrameworkMod.Settings.duplicatesNotice;

    /// <summary>
    /// A person has been copied, and the game has settled whose side the copy is on: the person copied, then the copy. Raised once, the tick after;
    /// a handler that throws is reported and the rest still hear.
    /// </summary>
    public static event Action<Pawn, Pawn>? Made;

    /// <summary>
    /// The number shared by a person and every copy of them, or <see cref="int.MinValue"/> for one never copied. The game writes it on the body, so it is
    /// read off the body only for whoever that body began as; for anybody else in it, it is what was kept of them when they moved.
    /// </summary>
    public static int SetOf(Pawn pawn) => Persons.Empty && Kept is not { copySets.Count: > 0 } ? OnBody(pawn) : SetOf(Persons.Of(pawn), pawn);

    /// <summary>The set of copies a person is of, by their number alone (Framework 0.1066.0), or null where none was kept. For somebody with no body to read it off.</summary>
    public static int? SetKept(int person) => Kept?.copySets.TryGetValue(person, out int set) == true ? set : null;

    static int OnBody(Pawn pawn) => pawn.duplicate?.duplicateOf ?? int.MinValue;

    static int SetOf(int person, Pawn body) => Kept?.copySets.TryGetValue(person, out int set) == true ? set
        : person == body.thingIDNumber ? OnBody(body) : int.MinValue;

    /// <summary>Somebody is about to leave this body, or to be displaced from it: the set they are of goes with them.</summary>
    internal static void Remember(GameComponent_PhobosIdentity kept, Pawn body)
    {
        int person = Persons.SettledOf(body);
        if (!Persons.LeftBehind(body) && SetOf(person, body) is var set && set != int.MinValue) kept.copySets[person] = set;
    }

    /// <summary>Whether this person is a copy: of a set, and not the first original.</summary>
    public static bool IsCopy(Pawn pawn) => SetOf(pawn) is var of && of != int.MinValue && of != Persons.Of(pawn);

    /// <summary>Whether this copy has papers of its own (DU4).</summary>
    public static bool OwnPapers(Pawn pawn) => Kept?.ownPapers.ContainsKey(Persons.Of(pawn)) == true;

    /// <summary>When this copy was made, as ticks since the world began; -1 where nobody saw it made (a copy from before this version, or none).</summary>
    public static long CopiedAt(Pawn pawn) => Kept?.copiedAt.TryGetValue(Persons.Of(pawn), out long at) == true ? at : -1;

    /// <summary>When this copy's own papers were issued, or -1.</summary>
    public static long OwnPapersAt(Pawn pawn) => Kept?.ownPapers.TryGetValue(Persons.Of(pawn), out long at) == true ? at : -1;

    /// <summary>How far a copy's hidden fault has grown, 0 to 1: the greater of an undiagnosed crumbling mind and organ decay (DU3). 0 without Anomaly.</summary>
    public static float Fault(Pawn pawn)
    {
        if (!ModsConfig.AnomalyActive || pawn.health?.hediffSet is not { } hediffs) return 0f;
        float most = 0f;
        foreach (HediffDef? kind in new[] { HediffDefOf.CrumblingMindUndiagnosedDuplication, HediffDefOf.OrganDecayUndiagnosedDuplicaton })
            if (kind != null && hediffs.GetFirstHediffOfDef(kind) is { } fault) most = Mathf.Max(most, fault.Severity);
        return Mathf.Clamp01(most);
    }

    /// <summary>The living colonists of the same set, other than this person.</summary>
    public static List<Pawn> OthersOf(Pawn pawn, int set)
    {
        var others = new List<Pawn>();
        if (set == int.MinValue) return others;
        foreach (Pawn each in Persons.Once(PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists))
            if (!Persons.Same(each, pawn) && SetOf(each) == set) others.Add(each);
        return others;
    }

    // ---- Made ----

    internal static void Queue(Pawn original, Pawn copy) => Kept?.copies.Add((original, copy));

    /// <summary>The copies made since the last tick: when, the practice they remember, and who hears of them.</summary>
    internal static void Settle(GameComponent_PhobosIdentity kept)
    {
        if (kept.copies.Count == 0) return;
        var made = kept.copies.ToList();
        kept.copies.Clear();
        foreach ((Pawn original, Pawn copy) in made)
        {
            if (copy.Destroyed && !copy.Dead) continue;
            kept.copiedAt[Persons.Of(copy)] = Find.TickManager.TicksAbs;
            // The game has written the body's number on both; where somebody else lives in that body, the set is theirs by their own.
            if (Persons.Of(original) is var who && who != original.thingIDNumber)
            {
                int set = SetOf(who, original);
                kept.copySets[who] = kept.copySets[Persons.Of(copy)] = set == int.MinValue ? who : set;
            }
            Tell(original, copy, Practice.CopyAll(original, copy) + " kinds of practice");
        }
    }

    static void Tell(Pawn original, Pawn copy, string what)
    {
        IdentityCards.Changed();
        if (Seen.Wants("framework.duplicate-made", copy, copy.Faction == Faction.OfPlayer ? "ours" : "other"))
            Seen.Note("framework.duplicate-made", copy, what, copy.Faction == Faction.OfPlayer ? "ours" : "other");
        if (Made == null) return;
        foreach (Action<Pawn, Pawn> handler in Made.GetInvocationList().Cast<Action<Pawn, Pawn>>())
            try { handler(original, copy); }
            catch (Exception e) { Log.Error("[D'thorga Framework] A mod's handler of a copied person failed (" + handler.Method.DeclaringType?.FullName + "): " + e); }
    }

    /// <summary>
    /// A mind is copied with no body made for the copy (Framework 0.1065.0): a person of a number of their own from now on, of the same set, who remembers what was
    /// practised until then. Others hear of them once they wake in a body, and only where the person copied has one too. For the tie-in with a mod that keeps minds.
    /// </summary>
    public static void CopyMind(int original, string originalText, int copy, string copyText)
    {
        if (Kept is not { } kept || original == copy) return;
        int set = kept.copySets.TryGetValue(original, out int known) ? known : Persons.LivingBody(original) is { } body && SetOf(original, body) is var on && on != int.MinValue ? on : original;
        kept.copySets[original] = kept.copySets[copy] = set;
        kept.copiedAt[copy] = Find.TickManager.TicksAbs;
        kept.copiesAsleep[copy] = original;
        Practice.CopyAll("Thing_" + originalText, "Thing_" + copyText);
        IdentityCards.Changed();
    }

    /// <summary>Somebody woke in a body: where they are a copied mind that never did before, others hear of the two.</summary>
    internal static void Woke(GameComponent_PhobosIdentity kept, int person, Pawn body)
    {
        if (!kept.copiesAsleep.Remove(person, out int of) || body.Dead) return;
        if (Persons.LivingBody(of) is { } original && original != body) Tell(original, body, "a copied mind woke");
    }

    // ---- Papers of their own (DU4) ----

    /// <summary>Whether this copy may be issued papers of its own, and if not, why not.</summary>
    public static AcceptanceReport MayBecomeOwn(Pawn pawn)
    {
        if (!IsCopy(pawn)) return "PhobosIdentity_OwnNotCopy".Translate(pawn.LabelShort.Named("NAME")).Resolve();
        if (OwnPapers(pawn)) return "PhobosIdentity_OwnAlready".Translate(pawn.LabelShort.Named("NAME")).Resolve();
        if (pawn.Dead || !IdentityCards.Ours(pawn)) return "PhobosIdentity_OwnNotOurs".Translate(pawn.LabelShort.Named("NAME")).Resolve();
        return true;
    }

    /// <summary>
    /// Issues this copy papers of its own, under a new name (DU4): its card from its own number, no longer mirrored, issued today. They are glad of
    /// it, behind the setting. Cannot be taken back. Says what it did, or why not.
    /// </summary>
    public static AcceptanceReport BecomeOwn(Pawn pawn, string first, string nick, string last)
    {
        AcceptanceReport may = MayBecomeOwn(pawn);
        first = first.Trim();
        nick = nick.Trim();
        last = last.Trim();
        if (may.Accepted && (first.Length == 0 || last.Length == 0)) may = "PhobosIdentity_OwnNeedsName".Translate().Resolve();
        var name = new NameTriple(first, nick.Length == 0 ? first : nick, last);
        if (may.Accepted && pawn.Name is NameTriple now && now.ToStringFull == name.ToStringFull) may = "PhobosIdentity_OwnSameName".Translate(now.ToStringFull.Named("NAME")).Resolve();
        if (Kept is not { } kept || !may.Accepted)
        {
            if (!may.Reason.NullOrEmpty()) Messages.Message(may.Reason, MessageTypeDefOf.RejectInput, historical: false);
            return may;
        }
        string was = pawn.LabelShort;
        pawn.Name = name;
        kept.ownPapers[Persons.Of(pawn)] = Find.TickManager.TicksAbs;
        IdentityCards.Changed();
        if (Noticed) pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(IdentityDefOf.PhobosIdentity_OwnPapers);
        Messages.Message("PhobosIdentity_OwnDone".Translate(was.Named("WAS"), name.ToStringShort.Named("NAME")), pawn, MessageTypeDefOf.PositiveEvent, historical: false);
        if (Seen.Wants("framework.duplicate-own-papers", pawn)) Seen.Note("framework.duplicate-own-papers", pawn, name.ToStringFull);
        return true;
    }

    // ---- Moods (DU6, DU7) ----

    /// <summary>
    /// A copy not of the colony has had its things looked through (DU6): those of the colony of the same set have seen their own papers on a monster.
    /// </summary>
    internal static void SawPapers(Pawn searched)
    {
        if (!Noticed || IdentityCards.Ours(searched) || OwnPapers(searched)) return;
        foreach (Pawn other in OthersOf(searched, SetOf(searched)))
        {
            other.needs?.mood?.thoughts?.memories?.TryGainMemory(IdentityDefOf.PhobosIdentity_SawMyPapers);
            if (Seen.Wants("framework.duplicate-saw-papers", other)) Seen.Note("framework.duplicate-saw-papers", other, searched.LabelShort);
        }
    }

    /// <summary>A body is dying. Whoever lived in it was of its set, or of their own where they came to it later; an old shell was nobody any more. Where a mind may be kept
    /// their set is kept too, for the body may be gone by the time they wake.</summary>
    internal static void BodyDied(Pawn body)
    {
        if (Persons.LeftBehind(body)) return;
        if (Persons.Answerer != null && Kept is { } kept) Remember(kept, body);
        int set = SetOf(Persons.SettledOf(body), body);
        if (set != int.MinValue) Died(body, set);
    }

    /// <summary>One of a set has died (DU7): the others of the colony lose something of themselves.</summary>
    internal static void Died(Pawn pawn, int set)
    {
        if (!Noticed) return;
        foreach (Pawn other in OthersOf(pawn, set))
        {
            other.needs?.mood?.thoughts?.memories?.TryGainMemory(IdentityDefOf.PhobosIdentity_LostMyself);
            if (Seen.Wants("framework.duplicate-lost", other)) Seen.Note("framework.duplicate-lost", other, pawn.LabelShort);
        }
    }
}

/// <summary>Papers of their own (DU4): a new name for a copy, its first, nickname and last. Presentation only: <see cref="Duplicates.BecomeOwn"/> decides.</summary>
public class Dialog_PhobosOwnPapers : KitDialog
{
    readonly Pawn pawn;
    string first, nick, last;

    public Dialog_PhobosOwnPapers(Pawn pawn)
    {
        this.pawn = pawn;
        var name = pawn.Name as NameTriple;
        first = name?.First ?? "";
        nick = name?.Nick ?? "";
        last = name?.Last ?? "";
    }

    protected override Vector2 WantedSize => new(420f, 316f);

    protected override string Title => "PhobosIdentity_OwnTitle".Translate(pawn.LabelShort.Named("NAME")).Resolve();

    protected override void DrawBody(Rect body, Rect whole)
    {
        var list = new Listing_Standard();
        list.Begin(body);
        list.Label("PhobosIdentity_OwnExplain".Translate(pawn.LabelShort.Named("NAME")));
        list.Gap(6f);
        first = list.TextEntryLabeled("PhobosIdentity_OwnFirst".Translate(), first);
        nick = list.TextEntryLabeled("PhobosIdentity_OwnNick".Translate(), nick);
        last = list.TextEntryLabeled("PhobosIdentity_OwnLast".Translate(), last);
        list.Gap(10f);
        if (list.ButtonText("PhobosIdentity_OwnConfirm".Translate()) && Duplicates.BecomeOwn(pawn, first, nick, last).Accepted) Close();
        list.End();
    }
}
