using Phobos.Framework.Computing;
using RimWorld;

namespace Phobos.Radio.Services;

/// <summary>The kinds of file the radio's homes keep (Radio 0.635.0; docs/development/mail-and-data/files-and-sizes.md, DF9).</summary>
[DefOf]
public static class RadioFileKinds
{
    public static PhobosFileKindDef PhobosFile_Picture = null!, PhobosFile_Copy = null!, PhobosFile_Intercept = null!;

    static RadioFileKinds() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioFileKinds));
}
