using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Radio.Services;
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
