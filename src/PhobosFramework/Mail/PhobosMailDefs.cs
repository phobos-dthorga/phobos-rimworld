using System;
using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.Notices;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Phobos.Framework.Rules;

namespace Phobos.Framework.Mail;

/// <summary>
/// A way mail travels by (Framework 0.439.0; docs/development/radio-mail.md, ML2): the word on its postmark and the colour of its line on the map. The Framework has none
/// of its own; whoever carries mail brings them.
/// </summary>
public class PhobosMailWayDef : Def
{
    public Color colour = Color.white;
    /// <summary>It goes over the top, as by a satellite: its line on the map bows up, where the others lie nearly straight.</summary>
    public bool high;
    /// <summary>How it goes, in a sentence, where "by" and the label do not make one (Framework 0.1064.0): "by hand", "read out". Left out, it is "by" and the label.</summary>
    [MustTranslate] public string by = "";

    /// <summary>How something goes by it, in a sentence: "by satellite", "by hand".</summary>
    public string By => by.Length > 0 ? by : ByWords(label);

    /// <summary>"by" and a way's name, in the player's language.</summary>
    public static string ByWords(string way) => "PhobosMail_By".Translate(way.Named("WAY")).Resolve();
}

/// <summary>Something the player can do about a message: a button under it.</summary>
public sealed record MailAction(string Label, Action Do, string? Refusal = null, string? Tip = null);

/// <summary>
/// A folder of the mail (Framework 0.465.0; docs/development/radio-care-mail.md, CL4): a place beside the inbox for kinds of message that would crowd it. A kind names its
/// folder (<see cref="PhobosMailKindDef.folder"/>); a kind with none is in the inbox. In XML alone, so another mod adds a folder with a Def and puts its kinds in it.
/// </summary>
public class PhobosMailFolderDef : Def
{
    /// <summary>
    /// Mail in it tells nobody by itself: no alert, no lamp, no letter at the side, and it counts toward none of them. It waits in its folder, which shows its own
    /// count. A message delivered as loud (<see cref="PhobosMail.Deliver"/>) tells the player all the same. When the mailbox is full, read mail of a quiet folder goes first.
    /// </summary>
    public bool quiet;
    /// <summary>Where it stands in the row of folders, lowest first; the inbox is always first of all. Its description is what the mouse over it says.</summary>
    public int order;
}

/// <summary>A kind of message (Framework 0.439.0, ML1 and ML4): its picture in the list, and, by its worker, what can be done about one.</summary>
public class PhobosMailKindDef : Def
{
    public Type workerClass = typeof(PhobosMailWorker);
    /// <summary>The folder its messages are kept in (Framework 0.465.0); none is the inbox. Read from the kind each time, so a kind moved to a folder takes its old messages along.</summary>
    public PhobosMailFolderDef? folder;
    /// <summary>Its picture: a texture's path, or (since Framework 0.442.0) the picture of a thing.</summary>
    public string? iconPath;
    public ThingDef? iconThing;

    [Unsaved] PhobosMailWorker? worker;
    [Unsaved] Texture2D? icon;

    public PhobosMailWorker Worker => DefWorkers.Made(ref worker, workerClass, typeof(PhobosMailWorker), this, static (w, d) => w.Def = d);

    /// <summary>Its picture; the game's own letter when it has none.</summary>
    public Texture2D Icon => icon ??= (iconPath.NullOrEmpty() ? null : ContentFinder<Texture2D>.Get(iconPath, reportFailure: false))
        ?? iconThing?.uiIcon ?? KitIcons.Get("UI/Letters/LetterUnopened");

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<PhobosMailWorker>(workerClass) is { } workerProblem) yield return workerProblem;
    }
}

/// <summary>What can be done about a message, and what picture came with it. On its own: where it came from, and the thing that came with it.</summary>
public class PhobosMailWorker
{
    public PhobosMailKindDef Def { get; internal set; } = null!;

    /// <summary>The buttons under a message, worked out when it is opened and now and then while it is.</summary>
    public virtual IEnumerable<MailAction> Actions(PhobosMessage message)
    {
        foreach (MailAction action in Shows(message)) yield return action;
    }

    /// <summary>
    /// The replies its Answer offers (Framework 0.506.0; docs/development/radio-mail-answers.md, MA8): asked when the reply sheet opens. None keeps whatever Answer did before,
    /// such as a page to write on. Other mods add theirs with a <see cref="PhobosMailReplyDef"/>.
    /// </summary>
    public virtual IEnumerable<MailReply> Replies(PhobosMessage message) => System.Linq.Enumerable.Empty<MailReply>();

    /// <summary>A picture that came in it, or null.</summary>
    public virtual Texture? Picture(PhobosMessage message) => null;

    /// <summary>Where a message came from, and the thing that came with it.</summary>
    public static IEnumerable<MailAction> Shows(PhobosMessage message)
    {
        if (message.thing is { Destroyed: false } thing && CameraJumper.CanJump(thing))
            yield return new MailAction("PhobosMail_ShowThing".Translate(thing.LabelNoCount.Named("THING")).Resolve(), () => CameraJumper.TryJumpAndSelect(thing));
        if (message.place is { Destroyed: false } place)
            yield return new MailAction("PhobosMail_ShowPlace".Translate(place.LabelCap.Named("PLACE")).Resolve(), () => CameraJumper.TryJumpAndSelect(place));
        // Framework 0.978.0 (SI61): a gathered report's places, one jump or a list to choose from.
        List<NoticePlace> places = message.places.FindAll(static one => one.tile.Valid);
        if (places.Count == 1)
            yield return new MailAction("PhobosMail_ShowPlace".Translate(places[0].name.Named("PLACE")).Resolve(), () => Jump(places[0]));
        else if (places.Count > 1)
            yield return new MailAction("PhobosMail_ShowPlaces".Translate(places.Count.Named("COUNT")).Resolve(),
                () => Find.WindowStack.Add(new FloatMenu(places.ConvertAll(static one => new FloatMenuOption(one.name.CapitalizeFirst(), () => Jump(one))))), null, "PhobosMail_ShowPlacesTip".Translate().Resolve());
    }

    static void Jump(NoticePlace place)
    {
        CameraJumper.TryJumpAndSelect(new GlobalTargetInfo(place.tile));
        if (Seen.Wants("framework.mail-place-shown")) Seen.Note("framework.mail-place-shown", null, place.name);
    }
}

[DefOf]
public static class PhobosMailDefOf
{
    /// <summary>The letter at the side of the screen that stands for an important message.</summary>
    public static LetterDef PhobosFramework_Mail = null!;
    /// <summary>A kept notice of the colony's own (Framework 0.646.0; docs/development/notices.md), in the reports folder.</summary>
    public static PhobosMailKindDef PhobosFramework_Report = null!;

    static PhobosMailDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(PhobosMailDefOf));
}
