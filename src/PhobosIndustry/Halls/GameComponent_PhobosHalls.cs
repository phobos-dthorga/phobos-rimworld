using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.Halls;

/// <summary>One hall as the book keeps it: its state, and why it opened, in the words told then.</summary>
public sealed class TownHall
{
    public HallState State = new();
    public string Why = "";
}

/// <summary>
/// The book of halls inside towns (D'thorga Industry 0.2.0; world industry IN9, IN15; piece 4 of docs/development/world-industry-slice-3.md): which town has
/// which hall, how large, and how its inputs were met and its goods sold these last quadrums. D'thorga Signals and Society's quadrum pass asks for a
/// town's halls and hands back what they did (<see cref="IndustryHalls"/>). A town gone takes its halls with it, and one that has a new master closes them.
/// <para>Cost: nothing per tick. Once a quadrum, one look at each town with a hall. Saved as one readable line a hall, about 60 bytes and its reason.</para>
/// </summary>
public sealed class GameComponent_PhobosHalls : GameComponent
{
    /// <summary>A hall whose inputs were met below this share, after a quadrum at or above it, is told as slowed [A].</summary>
    const double SlowShare = 0.7;

    // One line a hall: "town ID|kind|size|opened|met|sold|lacks|why".
    List<string> lines = new();
    // The halls by town ID. Not saved as such: worked out again from lines at load, and written back to them on saving.
    readonly Dictionary<int, List<TownHall>> halls = new();

    public GameComponent_PhobosHalls(Game game) => HallScores.NewGame();

    /// <summary>The book of the game in play, or null.</summary>
    public static GameComponent_PhobosHalls? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosHalls>();

    static readonly List<TownHall> none = new();

    public IReadOnlyList<TownHall> Of(int town) => halls.TryGetValue(town, out List<TownHall>? had) ? had : none;

    /// <summary>Every hall standing, by its town's ID and its kind.</summary>
    public IEnumerable<(int Town, string Kind)> All => halls.SelectMany(static pair => pair.Value.Select(hall => (pair.Key, hall.State.Kind)));

    /// <summary>The IDs of the towns with a hall.</summary>
    public IReadOnlyCollection<int> Towns => halls.Keys;

    /// <summary>A town's hall of a kind, or null.</summary>
    public TownHall? Of(int town, string kind) => halls.TryGetValue(town, out List<TownHall>? had) ? had.Find(hall => hall.State.Kind == kind) : null;

    public void Open(int town, string kind, string why)
    {
        if (Of(town, kind) != null) return;
        if (!halls.TryGetValue(town, out List<TownHall>? had)) halls[town] = had = new List<TownHall>();
        had.Add(new TownHall { State = new HallState { Kind = kind, Opened = GameComponent_PhobosEconomy.Current?.Quadrum ?? -1 }, Why = why });
    }

    public void Close(int town, string kind)
    {
        if (!halls.TryGetValue(town, out List<TownHall>? had)) return;
        had.RemoveAll(hall => hall.State.Kind == kind);
        if (had.Count == 0) halls.Remove(town);
    }

    /// <summary>A town's halls as the goods' sums take them; the book holds only kinds that are installed.</summary>
    internal IReadOnlyList<HallAt>? At(int town)
    {
        if (!halls.TryGetValue(town, out List<TownHall>? had)) return null;
        var at = new List<HallAt>(had.Count);
        foreach (TownHall hall in had)
            if (PhobosHallKindDef.Of(hall.State.Kind) is { } kind) at.Add(new HallAt(kind, hall.State.Size));
        return at;
    }

    /// <summary>What each town's halls did this quadrum, kept, and a hall that slowed told with what it lacks (IN15).</summary>
    internal void Ran(IReadOnlyDictionary<int, HallsRun> runs)
    {
        foreach (int id in halls.Keys.ToList())
        {
            Settlement? town = Find.WorldObjects.Settlements.Find(each => each.ID == id);
            if (town == null || !LivingEconomy.Counts(town))
            {
                halls.Remove(id);
                continue;
            }
            if (TownHolders.Occupied(town))
            {
                foreach (TownHall hall in halls[id])
                    HallNews.Closed(town, hall, "PhobosIndustry_WhyNewMaster".Translate().Resolve(), "new master");
                halls.Remove(id);
                continue;
            }
            if (!runs.TryGetValue(id, out HallsRun? did)) continue;
            foreach (HallRun run in did.Runs)
            {
                if (Of(id, run.Kind) is not { } hall) continue;
                bool slowed = run.Met < SlowShare && hall.State.LastMet is >= SlowShare;
                hall.State.Ran(run);
                if (slowed) HallNews.Slowed(town, hall);
            }
        }
        if (Seen.Wants("industry.halls-ran", null))
            Seen.Note("industry.halls-ran", null, runs.Count + " towns", null, new[]
            {
                new KeyValuePair<string, double>("halls", halls.Values.Sum(static had => had.Count)),
                new KeyValuePair<string, double>("short", halls.Values.Sum(static had => had.Count(static hall => hall.State.LastMet is < SlowShare))),
            });
    }

    static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public override void ExposeData()
    {
        base.ExposeData();
        if (Scribe.mode == LoadSaveMode.Saving)
            lines = halls.SelectMany(static pair => pair.Value.Select(hall => pair.Key.ToString(Invariant) + "|" + hall.State.ToLine() + "|" + hall.Why.Replace('\n', ' '))).ToList();
        Scribe_Collections.Look(ref lines, "PhobosHalls_Lines", LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        halls.Clear();
        int dropped = 0;
        foreach (string line in lines ?? new List<string>())
        {
            string[] f = line.Split(new[] { '|' }, 8);
            if (f.Length < 7 || !int.TryParse(f[0], NumberStyles.Integer, Invariant, out int town) || HallState.Parse(string.Join("|", f, 1, 6)) is not { } state
                || DefDatabase<PhobosHallKindDef>.GetNamedSilentFail(state.Kind) == null)
            {
                dropped++;
                continue;
            }
            if (!halls.TryGetValue(town, out List<TownHall>? had)) halls[town] = had = new List<TownHall>();
            had.Add(new TownHall { State = state, Why = f.Length > 7 ? f[7] : "" });
        }
        lines = new List<string>();
        if (dropped > 0) IndustryMod.Logger.Info(dropped + " halls dropped at load: their line does not read, or their kind is no longer installed");
    }
}

/// <summary>Registers the book with the Framework at start-up, so the goods' sums and the pages ask it.</summary>
[StaticConstructorOnStartup]
static class HallsStartup
{
    static HallsStartup() => IndustryHalls.Register(new HallsKeeper());

    // Asks the game in play's book each time, as a new game brings a new one.
    sealed class HallsKeeper : IIndustryHallsKeeper
    {
        public IReadOnlyList<HallAt>? At(int town) => GameComponent_PhobosHalls.Current?.At(town);

        public void Ran(int quadrum, IReadOnlyDictionary<int, HallsRun> runs) => GameComponent_PhobosHalls.Current?.Ran(runs);

        public IReadOnlyList<string> Lines(Settlement town) => HallNews.Lines(town);

        public string? MapLine(Settlement town) => HallNews.MapLine(town);
    }
}
