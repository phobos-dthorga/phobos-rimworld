using HarmonyLib;
using Phobos.Framework.Identity;
using Verse;

namespace Phobos.Framework.AlteredCarbon;

/// <summary>
/// D'thorga Framework's Altered Carbon part (Framework 0.1065.0; docs/development/other-mods/altered-carbon-plans.md, step 11), switched on only while Altered
/// Carbon 2: ReSleeved is active, for this assembly lives in its load folder. With it a person's letters, licence, hours and keepsakes follow their mind into a new
/// body, and nobody whose mind is kept in a stack is told as dead. Where one of their names has changed, all of it stays off with one line in the log, and a
/// death of a body is a death, as it was before this part was made.
/// </summary>
public class AlteredCarbonTieIn : Mod
{
    const string Feature = "people follow their neural stack into a new body";

    static string? notReady;

    public AlteredCarbonTieIn(ModContentPack content) : base(content)
    {
        notReady = Theirs.Find() ?? MindPatches.Apply(new Harmony("PhobosDthorga.Framework.AlteredCarbon"));
        if (notReady == null) Persons.Answerer = new StackAnswerer();
        LongEventHandler.ExecuteWhenFinished(static () =>
        {
            var report = new LoadReport("[D'thorga Framework]", FrameworkMod.ModVersion, "Altered Carbon");
            if (notReady == null) report.On(Feature);
            else report.Off(Feature, notReady);
            report.Log();
        });
    }
}
