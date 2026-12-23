using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What closing a room does with one thing on its map (RL2 in docs/development/rooms-that-close.md).</summary>
public enum LiftChoice
{
    /// <summary>Lifted off and held in the ledger.</summary>
    Lift,
    /// <summary>Left to go with the map: a mote, a skyfaller, an ethereal thing that is no blueprint or frame, or a cell a larger thing only covers.</summary>
    Leave,
    /// <summary>It may not be lifted (its Def is not brought along on a gravship): closing waits, naming it.</summary>
    Refuse,
}

/// <summary>What is known of one thing when choosing whether to lift it: plain flags, filled by the game's side.</summary>
public readonly record struct LiftFacts(bool IsMote, bool IsSkyfaller, bool BroughtAlong, bool IsEthereal, bool IsBlueprintOrFrame, bool AtItsOwnCell);

/// <summary>Why closing a room waits, the first found (RL5). Saved nowhere; its name picks the reason's text.</summary>
public enum CloseWait
{
    None,
    /// <summary>A fire burns in the room.</summary>
    Fire,
    /// <summary>Someone hostile who can still fight is in it.</summary>
    Fight,
    /// <summary>Someone in it is in a mental break.</summary>
    MentalBreak,
    /// <summary>An operation is under way in it.</summary>
    Operation,
    /// <summary>Someone in it is giving birth.</summary>
    Birth,
    /// <summary>A thing in it may not be lifted (RL2).</summary>
    Unliftable,
    /// <summary>Someone in it has a condition that worsens untended: nothing is tended while held (PE31, Framework 0.835.0).</summary>
    Worsening,
}

/// <summary>What is known of a room's map when asking whether it may close: counts, filled by the game's side.</summary>
public readonly record struct CloseFacts(int Fires, int Hostiles, int InMentalBreak, int Operations, int Births, int Unliftable, int Worsening = 0);

/// <summary>
/// The ledger's game-free rules (RL1, RL2, RL5, RL6, RL7 in docs/development/rooms-that-close.md): its version and conversions, what is lifted,
/// what makes closing wait, the plan key, the check that nothing is in neither place, the order things are set down in, and a cell's place
/// packed in one number.
/// </summary>
public static class RoomLedgerRule
{
    /// <summary>The ledger's version, from its first save (RL1). Raised with a conversion step in <see cref="Convert"/> when the saved shape changes.</summary>
    public const int Version = 1;

    /// <summary>
    /// The conversions a ledger saved at <paramref name="saved"/> needs to reach <see cref="Version"/>, oldest first. A ledger with no version
    /// saved (0) is one from before the field: it is taken as version 1, with nothing to convert, since version 1 is the first shape saved.
    /// A ledger newer than this build is left as it is (a later build saved it): the steps are none and <paramref name="newer"/> says so.
    /// </summary>
    public static IReadOnlyList<int> Convert(int saved, out bool newer)
    {
        newer = saved > Version;
        var steps = new List<int>();
        for (int step = Math.Max(saved, 1) + 1; step <= Version; step++) steps.Add(step);
        return steps;
    }

    /// <summary>What closing does with a thing, as the game's gravship chooses (Gravship.ShouldBringOnGravship, AddThing).</summary>
    public static LiftChoice Choose(LiftFacts thing)
    {
        if (thing.IsMote || thing.IsSkyfaller) return LiftChoice.Leave;
        if (!thing.AtItsOwnCell) return LiftChoice.Leave;
        if (thing.IsEthereal && !thing.IsBlueprintOrFrame) return LiftChoice.Leave;
        return thing.BroughtAlong ? LiftChoice.Lift : LiftChoice.Refuse;
    }

    /// <summary>Why closing waits, the first reason in WB35's order, or <see cref="CloseWait.None"/>. Abandoning waits for nothing.</summary>
    public static CloseWait Wait(CloseFacts room, bool abandoning = false)
    {
        if (abandoning) return CloseWait.None;
        if (room.Fires > 0) return CloseWait.Fire;
        if (room.Hostiles > 0) return CloseWait.Fight;
        if (room.InMentalBreak > 0) return CloseWait.MentalBreak;
        if (room.Operations > 0) return CloseWait.Operation;
        if (room.Births > 0) return CloseWait.Birth;
        if (room.Worsening > 0) return CloseWait.Worsening;
        if (room.Unliftable > 0) return CloseWait.Unliftable;
        return CloseWait.None;
    }

    /// <summary>A short, stable key for a room's plan (RL6): FNV-1a over its rows, as eight hex digits. Empty rows give an empty key: no plan.</summary>
    public static string PlanKey(IEnumerable<string>? rows)
    {
        if (rows == null) return "";
        uint hash = 2166136261;
        bool any = false;
        foreach (string row in rows)
        {
            any = true;
            foreach (char c in row ?? "")
            {
                hash ^= c;
                hash *= 16777619;
            }
            hash ^= '\n';
            hash *= 16777619;
        }
        return any ? hash.ToString("x8") : "";
    }

    /// <summary>Whether a room closed under one plan opens bare, everything set down from the ledger (RL6): the same plan, or no plan at all.</summary>
    public static bool OpensBare(string closedUnder, string planNow) => string.Equals(closedUnder ?? "", planNow ?? "", StringComparison.Ordinal);

    /// <summary>
    /// The check before a map goes (RL7). <paramref name="lifted"/>: the ids chosen to lift; <paramref name="held"/>: the ids the ledger holds
    /// now; <paramref name="stillThere"/>: the ids of things the map still holds that the rules would lift. Missing are lifted but not held;
    /// stray are still on the map. The room may go only when both are empty.
    /// </summary>
    public static bool NothingInNeither(IEnumerable<int> lifted, ICollection<int> held, IEnumerable<int> stillThere, out List<int> missing, out List<int> stray)
    {
        missing = new List<int>();
        foreach (int id in lifted)
            if (!held.Contains(id)) missing.Add(id);
        stray = new List<int>(stillThere);
        return missing.Count == 0 && stray.Count == 0;
    }

    /// <summary>
    /// What a forced close could not keep (LS6 in strategic-submarine-loss.md, Framework 0.880.0), so it can be named as lost with the host: each
    /// thing chosen to lift that is held nowhere now, and each still on the map. Every id once, in the order given.
    /// </summary>
    public static List<int> LostWithHost(IEnumerable<int> lifted, ICollection<int> held, IEnumerable<int> stillThere)
    {
        NothingInNeither(lifted, held, stillThere, out List<int> missing, out List<int> stray);
        var lost = new List<int>();
        foreach (int id in missing) if (!lost.Contains(id)) lost.Add(id);
        foreach (int id in stray) if (!lost.Contains(id)) lost.Add(id);
        return lost;
    }

    /// <summary>The order things are set down in, lowest first (RL2): buildings by their Def's own figure, then attachments, then beds and items, as the gravship does.</summary>
    public static int SetDownOrder(bool isBed, bool isAttachment, bool isItem, int defPriority)
    {
        if (isBed || isItem) return 20;
        if (isAttachment) return 10;
        return defPriority;
    }

    /// <summary>The widest a room's side may be for <see cref="Pack"/>: the game's own largest map is far less.</summary>
    public const int CellSpan = 4096;

    /// <summary>A cell's place in one number, for the ledger's cell layers.</summary>
    public static int Pack(int x, int z) => z * CellSpan + x;

    /// <summary>A packed place back into its x and z.</summary>
    public static (int x, int z) Unpack(int packed) => (packed % CellSpan, packed / CellSpan);
}
