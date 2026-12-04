using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>A picture that came: shown on the paper for as long as the album keeps it.</summary>
public sealed class RadioMailPicture : PhobosMailWorker
{
    static SstvPicture? Of(PhobosMessage message) => int.TryParse(message.data, out int id) ? RadioSstv.Album.FirstOrDefault(picture => picture.Id == id) : null;

    public override Texture? Picture(PhobosMessage message) => Of(message) is { } picture ? SstvArt.Picture(picture) : null;

    public override IEnumerable<MailAction> Actions(PhobosMessage message)
    {
        yield return new MailAction("PhobosRadioPost_OpenAlbum".Translate().Resolve(), static () => Find.WindowStack.Add(new Dialog_SstvAlbum()), Of(message) == null ? "PhobosRadioPost_NotInAlbum".Translate().Resolve() : null);
        foreach (MailAction action in base.Actions(message)) yield return action;
    }
}

/// <summary>A researcher's letter: the work shared with them is a press away.</summary>
public class RadioMailResearch : PhobosMailWorker
{
    public override IEnumerable<MailAction> Actions(PhobosMessage message)
    {
        if (message.home is { HasMap: true } home && message.place is Settlement { Destroyed: false } town)
            yield return new MailAction("PhobosRadioJoint_Button".Translate().Resolve(), () => Window_JointResearch.Open(home.Map, town), null, "PhobosRadioJoint_ButtonTip".Translate().Resolve());
        foreach (MailAction action in base.Actions(message)) yield return action;
    }
}

/// <summary>A researcher asks something that the player may say yes or no to.</summary>
public sealed class RadioMailOffer : RadioMailResearch
{
    public override IEnumerable<MailAction> Actions(PhobosMessage message)
    {
        if (RadioMail.Asking(message) is { } partner)
        {
            bool check = JointInitiative.IsCheck(partner.ask);
            yield return new MailAction((check ? "PhobosRadioJoint_CheckYes" : "PhobosRadioJoint_OfferYes").Translate().Resolve(), () => JointInitiative.Accept(partner));
            yield return new MailAction((check ? "PhobosRadioJoint_CheckNo" : "PhobosRadioJoint_OfferNo").Translate().Resolve(), () => JointAsks.Refuse(partner));
        }
        foreach (MailAction action in base.Actions(message)) yield return action;
    }
}

/// <summary>From one of the colony's own who are away, or about them (Radio 0.189.0): where home last heard them, and a page back to them.</summary>
public sealed class RadioMailRoad : PhobosMailWorker
{
    public override IEnumerable<MailAction> Actions(PhobosMessage message)
    {
        if (LastHeard.WithKey(message.data) is { } track)
        {
            if (track.Last is { } last)
                yield return new MailAction("PhobosRadioAway_ShowLastLabel".Translate().Resolve(), () => CameraJumper.TryJump(new GlobalTargetInfo(last.tile)), null, "PhobosRadioAway_ShowLastTip".Translate().Resolve());
            yield return new MailAction("PhobosRadioAway_WriteBackLabel".Translate().Resolve(), () => Window_RadioMail.OpenRoad(track.key), null, "PhobosRadioAway_WriteBackTip".Translate(track.name.Named("NAME")).Resolve());
        }
        foreach (MailAction action in base.Actions(message)) yield return action;
    }
}

/// <summary>What the world writes of its own accord (Radio 0.196.0): its answers, while it waits for one.</summary>
public sealed class RadioMailWorld : PhobosMailWorker
{
    public override IEnumerable<MailAction> Actions(PhobosMessage message) => WorldPost.Choices(message).Concat(base.Actions(message));
}

/// <summary>A letter in somebody's own hand, from wherever they are (Radio 0.189.0).</summary>
public sealed class RadioMailLetterHome : PhobosMailWorker
{
    public override IEnumerable<MailAction> Actions(PhobosMessage message)
    {
        if (RoadLetters.WriterOf(message) is { } writer && LastHeard.Of(writer) is { } track)
            yield return new MailAction("PhobosRadioAway_WriteBackLabel".Translate().Resolve(), () => Window_RadioMail.OpenRoad(track.key), null, "PhobosRadioAway_WriteBackTip".Translate(track.name.Named("NAME")).Resolve());
        foreach (MailAction action in base.Actions(message)) yield return action;
    }
}

/// <summary>A letter between two who write to each other (Radio 0.225.0; docs/development/radio-care-mail.md, CL38): an answer to whoever asks to come and live here, and the two themselves.</summary>
public class RadioMailPenPal : PhobosMailWorker
{
    public override IEnumerable<MailAction> Actions(PhobosMessage message)
    {
        if (RadioCarrier.PairOf(message) is { def.Worker: PenPalWorker worker, ours: { } ours, other: { } other } pair)
        {
            if (PenPalWorker.Waits(pair, message))
            {
                yield return new MailAction("PhobosRadioPen_Yes".Translate().Resolve(), () => worker.Answer(pair, yes: true), null, "PhobosRadioPen_YesTip".Translate(pair.otherName.Named("OTHER")).Resolve());
                yield return new MailAction("PhobosRadioPen_No".Translate().Resolve(), () => worker.Answer(pair, yes: false), null, "PhobosRadioPen_NoTip".Translate(pair.otherName.Named("OTHER")).Resolve());
            }
            if (!pair.BothOurs) yield return new MailAction("PhobosRadioPen_LookAt".Translate(pair.otherName.Named("OTHER")).Resolve(), () => Find.WindowStack.Add(new Dialog_InfoCard(other)));
            yield return new MailAction("PhobosRadioPen_ShowOurs".Translate(ours.LabelShortCap.Named("OURS")).Resolve(), () => CameraJumper.TryJumpAndSelect(ours));
            yield return new MailAction("PhobosRadioPen_Stop".Translate().Resolve(), () => Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                "PhobosRadioPen_StopSure".Translate(ours.LabelShortCap.Named("OURS"), pair.otherName.Named("OTHER")), () => PenPals.Stop(pair), destructive: true)), null, "PhobosRadioPen_StopTip".Translate().Resolve());
        }
        foreach (MailAction action in base.Actions(message)) yield return action;
    }
}

/// <summary>Another home's report (Radio 0.189.0): a button for each thing it asks for, which puts that in a caravan's load.</summary>
public sealed class RadioMailHomeReport : PhobosMailWorker
{
    public override IEnumerable<MailAction> Actions(PhobosMessage message)
    {
        if (message.place is MapParent { HasMap: true } asks && message.home is { HasMap: true } home && home != asks)
            foreach ((ThingDef thing, int count) in HomeReports.Asked(message))
            {
                int here = HomeReports.InStore(home.Map, thing);
                yield return new MailAction("PhobosRadioAway_SendLabel".Translate(count.Named("COUNT"), thing.label.Named("THING")).Resolve(), () => HomeReports.Load(home.Map, asks, thing, count),
                    here == 0 ? "PhobosRadioAway_SendNone".Translate(home.LabelCap.Named("HOME"), thing.label.Named("THING")).Resolve() : null,
                    "PhobosRadioAway_SendTip".Translate(home.LabelCap.Named("HOME"), here.Named("HERE"), thing.label.Named("THING"), asks.LabelCap.Named("ASKS")).Resolve());
            }
        foreach (MailAction action in base.Actions(message)) yield return action;
    }
}
