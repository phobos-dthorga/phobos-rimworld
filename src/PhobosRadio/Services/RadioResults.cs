using Phobos.Framework.Mail;
using RimWorld;

namespace Phobos.Radio.Services;

/// <summary>
/// The Radio's own kinds of result under a letter (Radio 0.270.0; docs/development/radio-mail-answers.md, MA11): a doctor's advice, what a counsellor's words did beyond a mood,
/// and what came with a friend's letter. Defs in MailResults.xml, beside the Framework's.
/// </summary>
[DefOf]
public static class RadioResultDefOf
{
    public static PhobosMailResultDef PhobosRadioResult_Advice = null!;
    public static PhobosMailResultDef PhobosRadioResult_Care = null!;
    public static PhobosMailResultDef PhobosRadioResult_Came = null!;
    public static PhobosMailResultDef PhobosRadioResult_Held = null!;
    public static PhobosMailResultDef PhobosRadioResult_Sent = null!;
    public static PhobosMailResultDef PhobosRadioResult_Learned = null!;

    static RadioResultDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioResultDefOf));
}
