using System.Collections.Generic;
using System.Globalization;
using Phobos.Framework.Initiatives;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Towns' purses for works (Radio 0.532.0; world industry IN4, slice 3 piece 3 of docs/development/world-industry-slice-3.md): once a quadrum,
/// after the living economy's turn, each town puts by a share of the output it just closed, less in hard times and nothing while another holds
/// it (<see cref="PurseRule"/>). The initiative kit pays its choices from here, through the Framework's <see cref="TownPurses"/>. A town's own
/// silver is spent before what the player gave it, so a reason can say when a gift paid. Nothing spends it until a mod adds a choice that costs silver. It is its own purse: <see cref="TownSavings"/> keeps the radio
/// money apart, untouched. With the living economy off, nothing goes in.
/// <para>Cost: once a day, one comparison; once a quadrum, one sum a town.</para>
/// </summary>
public sealed class GameComponent_PhobosWorksPurses : GameComponent, ITownPurseKeeper
{
    /// <summary>The tick within each day the fill is looked for: off the hour, after the economy's hourly turn.</summary>
    public const int LookOffset = 2711;

    // Each town's purse, as saved: "ID:silver", one line a town.
    List<string> lines = new();
    // The economy's quadrum last filled for: -1 until the first look, which only notes it, so installing it puts nothing in at once.
    int filledFor = -1;
    // The purses by town ID. Not saved as such: worked out again from lines at load, and written back to them on saving.
    readonly Dictionary<int, double> purses = new();
    // What of each purse came from the player's gifts (Radio 0.543.0), by town ID, spent last; saved the same way in givenLines.
    readonly Dictionary<int, double> given = new();
    List<string> givenLines = new();

    public GameComponent_PhobosWorksPurses(Game game)
    {
    }

    /// <summary>The purses of the game in play, or null.</summary>
    public static GameComponent_PhobosWorksPurses? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosWorksPurses>();

    /// <summary>How many towns have a purse.</summary>
    public int Count => purses.Count;

    public double Has(Settlement town) => purses.TryGetValue(town.ID, out double has) ? has : 0.0;

    public bool Pay(Settlement town, double silver)
    {
        if (silver <= 0) return true;
        double has = Has(town);
        if (has < silver) return false;
        double left = PurseRule.GivenAfter(has, Given(town), silver);
        purses[town.ID] = has - silver;
        if (left > 0) given[town.ID] = left;
        else given.Remove(town.ID);
        return true;
    }

    public double Given(Settlement town) => given.TryGetValue(town.ID, out double silver) ? System.Math.Min(silver, Has(town)) : 0.0;

    /// <summary>
    /// A gift of the player's to a town, by its worth in silver: a share of it goes to the purse for works (the owner, card wi3-push, 18 Dec 2026), up to the
    /// most it holds, while a mod keeps halls for it to pay for. What it does towards a radio is untouched.
    /// </summary>
    public void Gift(Settlement town, double worth)
    {
        if (!IndustryHalls.Kept || !RadioMod.Settings.livingEconomy || !LivingEconomy.Counts(town)) return;
        double before = Has(town);
        Put(town, PurseRule.Gift(worth, PurseRule.GiftShare));
        double came = Has(town) - before;
        if (came <= 0) return;
        given[town.ID] = Given(town) + came;
        if (Seen.Wants("radio.works-gift", null))
            Seen.Note("radio.works-gift", null, town.LabelCap, null, new[] { new KeyValuePair<string, double>("silver", came) });
    }

    public void Put(Settlement town, double silver)
    {
        if (silver <= 0) return;
        double most = LivingEconomy.Of(town) is { } place ? PurseRule.Most(place.Output, PurseFigures.Standard) : 0.0;
        double has = Has(town);
        purses[town.ID] = System.Math.Max(has, System.Math.Min(most, has + silver));
    }

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % GenDate.TicksPerDay != LookOffset || !RadioMod.Settings.livingEconomy) return;
        if (GameComponent_PhobosEconomy.Current is not { Quadrum: >= 0 } economy || economy.Quadrum == filledFor) return;
        bool first = filledFor < 0;
        filledFor = economy.Quadrum;
        if (!first) Fill();
    }

    /// <summary>Each town's purse after the quadrum just closed; purses of towns gone are dropped.</summary>
    void Fill()
    {
        var standing = new HashSet<int>();
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (!LivingEconomy.Counts(town) || LivingEconomy.Of(town) is not { outputs.Count: > 0 } place) continue;
            standing.Add(town.ID);
            double after = PurseRule.After(Has(town), place.Output, place.run.Verdict, TownHolders.Occupied(town), PurseFigures.Standard);
            if (after > 0) purses[town.ID] = after;
        }
        var gone = new List<int>();
        foreach (int id in purses.Keys)
            if (!standing.Contains(id)) gone.Add(id);
        foreach (int id in gone)
        {
            purses.Remove(id);
            given.Remove(id);
        }
        if (Seen.Wants("radio.works-purse", null))
            Seen.Note("radio.works-purse", null, purses.Count + " towns", null, new[] { new KeyValuePair<string, double>("towns", purses.Count) });
    }

    public override void ExposeData()
    {
        base.ExposeData();
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            lines = Lines(purses);
            givenLines = Lines(given);
        }
        Scribe_Collections.Look(ref lines, "PhobosWorksPurses_Lines", LookMode.Value);
        Scribe_Collections.Look(ref givenLines, "PhobosWorksPurses_Given", LookMode.Value);
        Scribe_Values.Look(ref filledFor, "PhobosWorksPurses_FilledFor", -1);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        Read(lines, purses);
        Read(givenLines, given);
        (lines, givenLines) = (new List<string>(), new List<string>());
    }

    static List<string> Lines(Dictionary<int, double> silver)
    {
        var made = new List<string>(silver.Count);
        foreach (KeyValuePair<int, double> each in silver)
            made.Add(each.Key.ToString(CultureInfo.InvariantCulture) + ":" + each.Value.ToString("0.##", CultureInfo.InvariantCulture));
        return made;
    }

    static void Read(List<string>? from, Dictionary<int, double> into)
    {
        into.Clear();
        foreach (string line in from ?? new List<string>())
        {
            int colon = line.IndexOf(':');
            if (colon > 0 && int.TryParse(line.Substring(0, colon), NumberStyles.Integer, CultureInfo.InvariantCulture, out int id)
                && double.TryParse(line.Substring(colon + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out double silver) && silver > 0)
                into[id] = silver;
        }
    }
}

/// <summary>Registers the purses with the Framework at start-up, so the initiative kit pays from them.</summary>
[StaticConstructorOnStartup]
static class WorksPurseStartup
{
    static WorksPurseStartup() => TownPurses.Register(new WorksPurseKeeper());

    // Asks the game in play's purses each time, as a new game brings new ones.
    sealed class WorksPurseKeeper : ITownPurseKeeper
    {
        public double Has(Settlement town) => GameComponent_PhobosWorksPurses.Current?.Has(town) ?? 0.0;

        public bool Pay(Settlement town, double silver) => GameComponent_PhobosWorksPurses.Current?.Pay(town, silver) ?? silver <= 0;

        public void Put(Settlement town, double silver) => GameComponent_PhobosWorksPurses.Current?.Put(town, silver);

        public double Given(Settlement town) => GameComponent_PhobosWorksPurses.Current?.Given(town) ?? 0.0;
    }
}
