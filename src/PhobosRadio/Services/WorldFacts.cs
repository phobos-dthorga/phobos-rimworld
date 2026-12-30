using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Identity;
using Phobos.Framework.Initiatives;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Says whether something of the world's is so (Radio 0.588.0, RW39). One object for each Def: what it is asked about is in the <see cref="WorldAffair"/>.
/// <para>Cost: asked once a day for each letter that waits for it, of which there are at most 24 a home, and at once where whatever happened says so (<see cref="LongAffairs.Look"/>).</para>
/// </summary>
public abstract class WorldFactWorker
{
    public WorldFactDef Def = null!;

    /// <summary>Whether it has come true for this letter. It may put on the affair what made it so, such as whose town it was.</summary>
    public abstract bool Check(WorldAffair affair);
    /// <summary>Whether it still can: one that cannot is let go, and says so under its letter.</summary>
    public virtual bool CanBe(WorldAffair affair) => true;
    /// <summary>For testing: makes it so, where the world can be told to.</summary>
    public virtual void Make(WorldAffair affair) { }
}

/// <summary>The town a letter came from is no more, or is another people's now.</summary>
public sealed class WorldFactTownFell : WorldFactWorker
{
    public override bool Check(WorldAffair affair) => affair.town is not { Destroyed: false } town || affair.whose != null && town.Faction != affair.whose;
    // No town is taken from the world for a test: only the researcher there, as if it had fallen.
    public override void Make(WorldAffair affair) => JointResearch.FallNow(affair.about);
}

/// <summary>Somebody leads their people.</summary>
public sealed class WorldFactLeads : WorldFactWorker
{
    public override bool Check(WorldAffair affair) => affair.pawn is { Dead: false, Faction: { IsPlayer: false } faction } pawn && Persons.Same(faction.leader, pawn);
    public override bool CanBe(WorldAffair affair) => affair.pawn is { Dead: false, Destroyed: false, Faction: { IsPlayer: false, defeated: false, temporary: false } };
    public override void Make(WorldAffair affair)
    {
        if (affair.pawn is { Dead: false, Faction: { IsPlayer: false } faction } pawn) faction.leader = pawn;
    }
}

/// <summary>A year has passed since it began to wait. [For letters of other mods' and of later ones: none that ships waits for this alone.]</summary>
public sealed class WorldFactYear : WorldFactWorker
{
    public override bool Check(WorldAffair affair) => affair.WaitedDays >= LongAffairRule.YearDays;
}

/// <summary>
/// Whoever took the colony's silver has taken another's (RW48). They work through one place and then the next: whichever town near where their letters are posted is doing well, and has as much put by
/// as the colony lost. Which town that is, is on the affair as its other.
/// </summary>
public sealed class WorldFactVictim : WorldFactWorker
{
    public override bool Check(WorldAffair affair)
    {
        if (affair.WaitedDays < LongAffairRule.VictimLeastDays) return false;
        affair.other = Nearest(affair, town => LongAffairRule.Pays(WorldPlaces.TilesApart(affair.tile, town.Tile), LivingEconomy.Of(town)?.run.Verdict == EconomyVerdict.Boom,
            TownPurses.Kept ? TownPurses.Has(town) : null, affair.paid));
        return affair.other != null;
    }

    public override bool CanBe(WorldAffair affair) => affair.WaitedDays < LongAffairRule.VictimMostDays;

    /// <summary>A town that is not where the letters are posted, and that would write to the colony about it.</summary>
    static bool Asked(WorldAffair affair, Settlement town) => town != affair.town && town.Faction is { IsPlayer: false } faction && JointJourneys.Shares(faction) && affair.tile.Valid && WorldPlaces.SameLayer(affair.tile, town.Tile) && MailPlaces.Passes(town);

    static Settlement? Nearest(WorldAffair affair, System.Predicate<Settlement> which) =>
        Find.WorldObjects.Settlements.Where(town => Asked(affair, town) && which(town)).OrderBy(town => WorldPlaces.TilesApart(affair.tile, town.Tile)).FirstOrDefault();

    public override void Make(WorldAffair affair) => affair.other = Nearest(affair, static _ => true);
}
