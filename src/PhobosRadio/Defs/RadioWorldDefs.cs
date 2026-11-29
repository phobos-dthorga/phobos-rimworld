using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// Lines of everyday news (life on the air, slice 4, Radio 0.80.0): what the gossip hour and a radio friend say when the world has nothing
/// new. Creative content, in XML so writers and translators can add to it.
/// </summary>
public class RadioNewsLinesDef : Def
{
    public List<string> lines = new();
}

[DefOf]
public static class RadioWorldDefOf
{
    public static RadioNewsLinesDef PhobosRadio_EverydayNews = null!;
    public static JobDef PhobosRadio_GossipHour = null!;
    public static JobDef PhobosRadio_ListenBroadcast = null!;
    public static JobDef PhobosRadio_Broadcast = null!;
    public static ThoughtDef PhobosRadio_HeardBroadcastAway = null!;
    public static ThoughtDef PhobosRadio_MemorialNet = null!;
    public static ThoughtDef PhobosRadio_HeardRantOnRadio = null!;
    public static ThoughtDef PhobosRadio_LonelyCallAnswered = null!;
    public static ThoughtDef PhobosRadio_FriendNews = null!;
    /// <summary>Why a faction's goodwill rose: it took part in the colony's gossip hour.</summary>
    public static HistoryEventDef PhobosRadio_GossipHourGoodwill = null!;

    static RadioWorldDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioWorldDefOf));
}
