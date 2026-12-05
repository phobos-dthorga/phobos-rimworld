using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Identity;

/// <summary>
/// Somebody's personal effects (Framework 0.473.0; docs/development/identity-keepsakes-and-duplicates.md, KS5 to KS9): one small item for each
/// person, made only when asked for, that never stacks and is never traded. It keeps their cards as plain values, as they were when kept, and shows
/// them in its own Identity tab; never a reference to the person, so a person the game forgets later loses nothing here.
/// </summary>
public class PhobosPersonalEffects : ThingWithComps
{
    internal int personId = -1;
    internal string personName = "?";
    internal Faction? faction;
    /// <summary>Whether the colony killed them, as far as it can tell: they were hostile to it, or its prisoner, when their effects were kept [A].</summary>
    internal bool byColony;
    internal long keptAt = -1;
    internal PlanetTile keptTile = PlanetTile.Invalid;
    internal string how = "destroyed";
    internal string? givenTo;
    internal long givenAt = -1;
    internal List<int> closeIds = new();
    internal List<KeptCard> cards = new();

    [Unsaved] List<IdentityCard>? shown;

    /// <summary>Who these were: their name, their people, and when and how they were kept.</summary>
    public string PersonName => personName;
    public Faction? PersonFaction => faction;

    internal void Fill(Pawn pawn, string how, IReadOnlyList<IdentityCard> from, List<int> close)
    {
        personId = pawn.thingIDNumber;
        personName = pawn.Name?.ToStringShort ?? pawn.LabelShort;
        faction = pawn.Faction is { IsPlayer: false } theirs ? theirs : pawn.Faction;
        byColony = pawn.Faction is { IsPlayer: false } other && (other.HostileTo(Faction.OfPlayer) || pawn.guest?.HostFaction == Faction.OfPlayer && pawn.IsPrisoner);
        keptAt = Find.TickManager.TicksAbs;
        keptTile = pawn.Corpse?.Tile ?? pawn.Tile;
        this.how = how;
        closeIds = close;
        cards = from.Select(static card => KeptCard.Of(card)).ToList();
        shown = null;
    }

    /// <summary>The cards as kept, made again from their values the first time they are shown: the identity card's front muted, for one who is gone (KS9).</summary>
    public IReadOnlyList<IdentityCard> Cards => shown ??= cards.Select(card => card.Back(this)).Where(static card => card != null).Select(static card => card!).ToList();

    public override string LabelNoCount => "PhobosIdentity_EffectsLabel".Translate(personName.Named("NAME")).Resolve();

    public override string GetInspectString()
    {
        string text = base.GetInspectString();
        string line = "PhobosIdentity_EffectsKept".Translate(IdentityCards.DateAt(keptAt, keptTile).Named("DATE")).Resolve();
        if (faction is { IsPlayer: false }) line += "\n" + "PhobosIdentity_EffectsOfPeople".Translate(faction.Name.Named("FACTION")).Resolve();
        if (givenTo != null) line += "\n" + "PhobosIdentity_EffectsGivenTo".Translate(givenTo.Named("PAWN")).Resolve();
        return text.NullOrEmpty() ? line : text + "\n" + line;
    }

    public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selPawn)
    {
        foreach (FloatMenuOption option in base.GetFloatMenuOptions(selPawn)) yield return option;
        if (!selPawn.IsColonistPlayerControlled) yield break;
        string label = "PhobosIdentity_GiveTo".Translate(selPawn.LabelShort.Named("PAWN"), personName.Named("NAME"));
        if (!selPawn.CanReach(this, PathEndMode.Touch, Danger.Deadly)) yield return new FloatMenuOption(label + ": " + "NoPath".Translate().CapitalizeFirst(), null);
        else yield return new FloatMenuOption(label, () => Keepsakes.OrderGive(selPawn, this));
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref personId, "PhobosEffectsPerson", -1);
        Scribe_Values.Look(ref personName, "PhobosEffectsName", "?");
        Scribe_References.Look(ref faction, "PhobosEffectsFaction");
        Scribe_Values.Look(ref byColony, "PhobosEffectsByColony");
        Scribe_Values.Look(ref keptAt, "PhobosEffectsKeptAt", -1);
        Scribe_Values.Look(ref keptTile, "PhobosEffectsKeptTile");
        Scribe_Values.Look(ref how, "PhobosEffectsHow", "destroyed");
        Scribe_Values.Look(ref givenTo, "PhobosEffectsGivenTo");
        Scribe_Values.Look(ref givenAt, "PhobosEffectsGivenAt", -1);
        Scribe_Collections.Look(ref closeIds, "PhobosEffectsClose", LookMode.Value);
        Scribe_Collections.Look(ref cards, "PhobosEffectsCards", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        closeIds ??= new List<int>();
        cards ??= new List<KeptCard>();
        cards.RemoveAll(static card => card == null);
    }
}

/// <summary>
/// One card as kept in somebody's personal effects (KS5): everything its front is painted from and its back says, as plain values. Its kind is
/// kept by its Def; a mark by the Def whose icon it shows, else dropped; <see cref="IdentityCard.Data"/> is never kept.
/// </summary>
public sealed class KeptCard : IExposable
{
    public PhobosIdentityCardDef? def;
    public string key = "", title = "", headline = "", subline = "";
    public bool empty, gilt, mirrored;
    public int seed, tick;
    public float cracks;
    public PlanetTile tile = PlanetTile.Invalid;
    public TechLevel tech = TechLevel.Industrial;
    public bool tinted;
    public Color tint = Color.white;
    public long issuedAt = -1;
    public List<string> labels = new(), values = new();
    public List<KeptMark> marks = new();

    public static KeptCard Of(IdentityCard card)
    {
        var kept = new KeptCard
        {
            def = card.Def, key = card.Key, title = card.Title, headline = card.Headline, subline = card.Subline, empty = card.Empty, gilt = card.Gilt,
            mirrored = card.Mirrored, cracks = card.Cracks, seed = card.Seed, tick = card.Tick, tile = card.Tile, tech = card.Tech, tinted = card.Tint.HasValue,
            tint = card.Tint ?? Color.white, issuedAt = card.IssuedAt,
        };
        foreach (IdentityLine line in card.Back)
        {
            kept.labels.Add(line.Label);
            kept.values.Add(line.Value);
        }
        foreach (IdentityMark mark in card.Marks)
            if (mark.Source is { } source) kept.marks.Add(new KeptMark { defType = source.GetType().FullName, defName = source.defName, colour = mark.Colour, tip = mark.Tip });
        return kept;
    }

    /// <summary>The card again, to be shown; null where its kind no longer exists (its mod was removed).</summary>
    public IdentityCard? Back(PhobosPersonalEffects effects)
    {
        if (def == null) return null;
        var card = new IdentityCard
        {
            Def = def, Key = "kept:" + effects.thingIDNumber + ":" + key, Title = title, Headline = headline, Subline = subline, Empty = empty, Gilt = gilt,
            Mirrored = mirrored, Cracks = cracks, Seed = seed, Tick = tick, Tile = tile, Tech = tech, Tint = tinted ? tint : null, IssuedAt = issuedAt,
            Muted = def == IdentityDefOf.PhobosIdentity_Card,
        };
        for (int i = 0; i < labels.Count && i < values.Count; i++) card.Back.Add(new IdentityLine(labels[i], values[i]));
        foreach (KeptMark mark in marks)
            if (mark.Icon() is { } icon) card.Marks.Add(new IdentityMark(icon, mark.colour, mark.tip));
        return card;
    }

    public void ExposeData()
    {
        Scribe_Defs.Look(ref def, "def");
        Scribe_Values.Look(ref key, "key", "");
        Scribe_Values.Look(ref title, "title", "");
        Scribe_Values.Look(ref headline, "headline", "");
        Scribe_Values.Look(ref subline, "subline", "");
        Scribe_Values.Look(ref empty, "empty");
        Scribe_Values.Look(ref gilt, "gilt");
        Scribe_Values.Look(ref mirrored, "mirrored");
        Scribe_Values.Look(ref cracks, "cracks");
        Scribe_Values.Look(ref seed, "seed");
        Scribe_Values.Look(ref tick, "tick");
        Scribe_Values.Look(ref tile, "tile");
        Scribe_Values.Look(ref tech, "tech", TechLevel.Industrial);
        Scribe_Values.Look(ref tinted, "tinted");
        Scribe_Values.Look(ref tint, "tint", Color.white);
        Scribe_Values.Look(ref issuedAt, "issuedAt", -1);
        Scribe_Collections.Look(ref labels, "labels", LookMode.Value);
        Scribe_Collections.Look(ref values, "values", LookMode.Value);
        Scribe_Collections.Look(ref marks, "marks", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        labels ??= new List<string>();
        values ??= new List<string>();
        marks ??= new List<KeptMark>();
    }
}

/// <summary>A card's mark as kept (KS5): the Def whose <c>Icon</c> it shows, by type and name, its colour and what the mouse over it says.</summary>
public sealed class KeptMark : IExposable
{
    public string? defType, defName;
    public Color colour = Color.white;
    public string tip = "";

    /// <summary>The Def's icon, read from its <c>Icon</c> property; null where the Def or its icon is gone.</summary>
    public Texture2D? Icon()
    {
        if (defType == null || defName == null || GenTypes.GetTypeInAnyAssembly(defType) is not { } type || !typeof(Def).IsAssignableFrom(type)) return null;
        if (GenDefDatabase.GetDefSilentFail(type, defName, specialCaseForSoundDefs: false) is not { } def) return null;
        try
        {
            return type.GetProperty("Icon", BindingFlags.Public | BindingFlags.Instance)?.GetValue(def) as Texture2D
                ?? type.GetField("Icon", BindingFlags.Public | BindingFlags.Instance)?.GetValue(def) as Texture2D;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref defType, "type");
        Scribe_Values.Look(ref defName, "name");
        Scribe_Values.Look(ref colour, "colour", Color.white);
        Scribe_Values.Look(ref tip, "tip", "");
    }
}

/// <summary>"Has something of NAME's" (KS6): a mood for somebody close to the dead who keeps their effects, by the dead person's name.</summary>
public class Thought_PhobosKeepsake : Thought_Memory
{
    public string person = "?";

    public override string LabelCap => CurStage.label.Formatted(person.Named("NAME")).CapitalizeFirst();

    public override string Description => CurStage.description.Formatted(person.Named("NAME")).Resolve();

    public override bool GroupsWith(Thought other) => other is Thought_PhobosKeepsake same && same.person == person && base.GroupsWith(other);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref person, "PhobosKeepsakePerson", "?");
    }
}

/// <summary>The icons the Identity cards' buttons use: the game's own, each confirmed to exist, with a search glass where one is missing.</summary>
[StaticConstructorOnStartup]
public static class IdentityTextures
{
    public static readonly Texture2D Keep = Get("UI/Designators/Strip");
    public static readonly Texture2D Return = Get("UI/Commands/OfferGifts");
    public static readonly Texture2D Rename = Get("UI/Buttons/Rename");
    /// <summary>The mark over a body whose effects will be kept, as the game draws a designation.</summary>
    public static readonly Material KeepMark = MaterialPool.MatFrom("UI/Designators/Strip", ShaderDatabase.MetaOverlay);

    static Texture2D Get(string path) => ContentFinder<Texture2D>.Get(path, false) ?? TexButton.Search;
}

/// <summary>On every humanlike body (KS1): the button that marks it. The mark over it is drawn by <see cref="KeepsakeBodyMark"/>, since a body
/// never asks its comps to draw.</summary>
public class CompPhobosKeepsakeMark : ThingComp
{
    Pawn? Person => (parent as Corpse)?.InnerPawn;

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (Person is not { RaceProps.Humanlike: true } pawn) yield break;
        AcceptanceReport may = Keepsakes.MayMark(pawn);
        var toggle = new Command_Toggle
        {
            defaultLabel = "PhobosIdentity_KeepCommand".Translate(),
            defaultDesc = "PhobosIdentity_KeepCommandDesc".Translate(pawn.LabelShort.Named("NAME")),
            icon = IdentityTextures.Keep,
            isActive = () => Keepsakes.Marked(pawn),
            toggleAction = () => Keepsakes.Toggle(pawn),
        };
        if (!may.Accepted) toggle.Disable(may.Reason);
        yield return toggle;
    }

    /// <summary>Draws the mark over a marked body, a little above it, as the game draws a designation.</summary>
    internal static void DrawMark(Corpse corpse)
    {
        if (corpse.InnerPawn is not { } pawn || !Keepsakes.Marked(pawn)) return;
        Vector3 at = corpse.DrawPos;
        at.y = AltitudeLayer.MetaOverlays.AltitudeFor();
        at.z += 0.35f;
        Graphics.DrawMesh(MeshPool.plane05, at, Quaternion.identity, IdentityTextures.KeepMark, 0);
    }
}

/// <summary>On every bench whose bills take people's bodies (KS4): keep everyone's effects, as each body its bills take goes. Off until ticked.</summary>
public class CompPhobosKeepEffects : ThingComp
{
    public bool keepAll;

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (parent.Faction != Faction.OfPlayer) yield break;
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosIdentity_KeepAllCommand".Translate(),
            defaultDesc = "PhobosIdentity_KeepAllCommandDesc".Translate(parent.LabelShort.Named("BENCH")),
            icon = IdentityTextures.Keep,
            isActive = () => keepAll,
            toggleAction = () => Keepsakes.SetKeepAll(this, !keepAll),
        };
    }

    public override string? CompInspectStringExtra() => keepAll ? "PhobosIdentity_KeepAllOn".Translate().Resolve() : null;

    public override void PostExposeData() => Scribe_Values.Look(ref keepAll, "PhobosIdentityKeepAll");
}

/// <summary>Walks to somebody's effects and takes them into their own things (KS6).</summary>
public class JobDriver_PhobosTakeEffects : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, errorOnFailed: errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDestroyedOrNull(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch).FailOnSomeonePhysicallyInteracting(TargetIndex.A);
        yield return Toils_General.Do(() =>
        {
            if (job.targetA.Thing is PhobosPersonalEffects effects) Keepsakes.Give(pawn, effects);
        });
    }
}

/// <summary>Puts the keepsake's parts on the game's things at start-up (KS1, KS4). Cost: once, one pass over the thing Defs.</summary>
[StaticConstructorOnStartup]
public static class KeepsakeStartup
{
    static KeepsakeStartup()
    {
        ThingDef? human = ThingDefOf.Human.race?.corpseDef;
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def.IsCorpse && def.ingestible?.sourceDef?.race is { Humanlike: true }) Add(def, typeof(CompPhobosKeepsakeMark));
            else if (human != null && def.building != null && def.AllRecipes.Any(recipe => TakesBodies(recipe, human))) Add(def, typeof(CompPhobosKeepEffects));
        }
    }

    static bool TakesBodies(RecipeDef recipe, ThingDef body) =>
        recipe.fixedIngredientFilter?.Allows(body) == true && recipe.ingredients.Any(ingredient => ingredient.filter.Allows(body));

    static void Add(ThingDef def, Type comp)
    {
        def.comps ??= new List<CompProperties>();
        if (def.comps.Any(each => each.compClass == comp)) return;
        def.comps.Add(new CompProperties { compClass = comp });
    }
}
