using System.Collections.Generic;
using Phobos.Radio.Services;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A mailbag (Radio 0.197.0; docs/development/radio-mail.md, ML13): one piece of mail that is too big for any way there is by air, on its way by hand. The piece is in it, whole, and
/// is lost with it. What becomes of it is <see cref="Mailbags"/>' affair.
/// </summary>
public sealed class Mailbag : ThingWithComps
{
    internal SatelliteMailItem? item;
    internal string fromName = "?", toName = "?";

    public override string LabelNoCount => "PhobosRadioBag_Label".Translate((item?.def?.label ?? "?").Named("WHAT"), toName.Named("PLACE")).Resolve();

    public override string GetInspectString()
    {
        string text = base.GetInspectString(), what = Mailbags.BagText(this);
        return text.NullOrEmpty() ? what : text + "\n" + what;
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (!Mailbags.Addressed(this)) yield break;
        var unpack = new Command_Action { defaultLabel = "PhobosRadioBag_Unpack".Translate(), defaultDesc = "PhobosRadioBag_UnpackDesc".Translate(toName.Named("PLACE")), icon = def.uiIcon, defaultIconColor = def.uiIconColor, action = () => Mailbags.Unpack(this) };
        // Radio 0.248.1: away from the home it is for, greyed out, saying where (phobos-modkit rules/designs.md, "What is possible stays in view").
        if (!Mailbags.CanUnpack(this)) unpack.Disable("PhobosRadioBag_UnpackElsewhere".Translate(toName.Named("PLACE")).Resolve());
        yield return unpack;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Deep.Look(ref item, "PhobosBagMail");
        Scribe_Values.Look(ref fromName, "PhobosBagFrom", "?");
        Scribe_Values.Look(ref toName, "PhobosBagTo", "?");
    }
}
