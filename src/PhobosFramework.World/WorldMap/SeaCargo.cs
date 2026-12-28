using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.Trade;
using RimWorld;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Real cargo (Framework 0.652.0; docs/development/living-region.md, section I, LR47 to LR50; the owner's cards of 13 Dec 2026). A coaster's hold is
/// figures by goods kind (<see cref="CargoManifest"/>), loaded from her port's own state by the mod that sends her; nothing is made of them while she
/// sails. The first time somebody trades with her, boards her or she calls at a jetty, her goods are made from them here; from then on her hold is
/// what is really aboard, counted back into figures by <see cref="Reckon"/>, so what was bought, sold or taken is what she carries on.
/// <para>Cost: nothing while she sails; making her goods is a filter over the goods list (<see cref="GoodsWanted"/>, built once) at a meeting.</para>
/// </summary>
public static class SeaCargo
{
    /// <summary>The most different goods made of one kind, and the most things of one good (a weapon is a thing each) [A].</summary>
    public const int MostGoodsOfAKind = 3, MostThingsOfAGood = 20;

    /// <summary>The chance each good picked is a made one, where there are made goods of its kind (as <see cref="GoodsWanted.Pick"/>) [A].</summary>
    public const float MadeShare = 0.5f;

    /// <summary>Which kind of cargo a good is: weapons, then medicine and drugs, food, raw goods (anything things are made from), and the rest made.</summary>
    public static CargoKind KindOf(ThingDef def)
    {
        if (def.IsWeapon) return CargoKind.Weapons;
        if (def.IsMedicine || def.IsDrug) return CargoKind.Medicine;
        if (def.IsNutritionGivingIngestible) return CargoKind.Food;
        if (def.IsStuff || def.thingCategories?.Contains(ThingCategoryDefOf.ResourcesRaw) == true) return CargoKind.Raw;
        return CargoKind.Made;
    }

    /// <summary>What a hold of things is, in figures: each good's market value by its kind. Silver and living things are not cargo.</summary>
    public static CargoManifest Reckon(IEnumerable<Thing> things)
    {
        var manifest = new CargoManifest();
        foreach (Thing thing in things)
            if (thing is not Pawn && thing.def != ThingDefOf.Silver) manifest[KindOf(thing.def)] += thing.MarketValue * thing.stackCount;
        return manifest;
    }

    /// <summary>
    /// Goods made from a manifest: for each kind, a few goods a trader of <paramref name="kind"/> deals in (any trader's, where it deals in none of
    /// that kind) of the technology her people know, sharing the kind's silver. Which goods is drawn from <paramref name="seed"/>, so the same ship
    /// always carries the same; how much of each kind is the manifest's, never drawn.
    /// </summary>
    public static List<Thing> Make(CargoManifest manifest, TraderKindDef? kind, TechLevel tech, int seed)
    {
        var goods = new List<Thing>();
        foreach (CargoKind cargo in Enum.GetValues(typeof(CargoKind)))
        {
            double silver = manifest[cargo];
            if (silver < 1.0) continue;
            Rand.PushState(Gen.HashCombineInt(seed, (int)cargo + 1));
            try
            {
                List<ThingDef> picked = GoodsWanted.Pick(kind, tech, MostGoodsOfAKind, MadeShare, def => KindOf(def) == cargo);
                if (picked.Count == 0) picked = GoodsWanted.Pick(null, tech, MostGoodsOfAKind, MadeShare, def => KindOf(def) == cargo);
                foreach (ThingDef def in picked)
                {
                    int count = Math.Min(GoodsWanted.CountFor(def, (float)(silver / picked.Count)), MostThingsOfAGood * Math.Max(1, def.stackLimit));
                    while (count > 0)
                    {
                        Thing thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
                        thing.stackCount = Math.Min(count, Math.Max(1, def.stackLimit));
                        count -= thing.stackCount;
                        goods.Add(thing);
                    }
                }
            }
            finally
            {
                Rand.PopState();
            }
        }
        return goods;
    }

    /// <summary>A manifest as the player reads it: each kind that is a twentieth of it or more, with its share, largest first.</summary>
    public static string Words(CargoManifest manifest)
    {
        double total = manifest.Total;
        if (total < 1.0) return "";
        return Enum.GetValues(typeof(CargoKind)).Cast<CargoKind>()
            .Where(kind => manifest[kind] >= total / 20)
            .OrderByDescending(kind => manifest[kind])
            .Select(kind => "PhobosSea_CargoPart".Translate(KindLabel(kind).Named("KIND"), ((float)(manifest[kind] / total)).ToStringPercent().Named("SHARE")).Resolve())
            .ToCommaList();
    }

    /// <summary>A kind of cargo in words.</summary>
    public static string KindLabel(CargoKind kind) => kind switch
    {
        CargoKind.Food => "PhobosSea_CargoFood".Translate().Resolve(),
        CargoKind.Raw => "PhobosSea_CargoRaw".Translate().Resolve(),
        CargoKind.Made => "PhobosSea_CargoMade".Translate().Resolve(),
        CargoKind.Medicine => "PhobosSea_CargoMedicine".Translate().Resolve(),
        _ => "PhobosSea_CargoWeapons".Translate().Resolve(),
    };
}

/// <summary>A coaster's hold (LR47 to LR50): her manifest, her goods made from it, and what she carries now.</summary>
public partial class WorldObject_PhobosShip
{
    List<double> cargo = new();
    /// <summary>What her hold was worth when she was boarded (LR50), for her port's loss; -1 when she was not. Never saved: it is read at once.</summary>
    double takenValue = -1;

    /// <summary>The figures her port loaded (LR47); empty for a ship sailing before Framework 0.652.0, whose goods are the game's ordinary stock.</summary>
    public CargoManifest Manifest => CargoManifest.FromList(cargo);

    /// <summary>What she carries now: what is really aboard once her goods are made, her manifest until then.</summary>
    public CargoManifest CargoNow => Trader.GoodsMade ? SeaCargo.Reckon(Trader.Goods) : Manifest;

    /// <summary>What her port loses if she is lost or taken (LR50): her hold as it was when boarded, else as it is; null where she carries no
    /// figures, so the economy counts an ordinary arrival's worth as before.</summary>
    public double? LossValue => takenValue >= 0 ? takenValue : CargoNow is { Empty: false } now ? now.Total : Manifest.Empty ? null : 0.0;

    /// <summary>Her port loads her (LR47), as she sets out.</summary>
    public void Load(CargoManifest manifest) => cargo = manifest.ToList();

    /// <summary>Her call at a jetty is over (LR45): she sails on with what her skipper carried away, sold goods gone and bought ones aboard. Goods
    /// made for a meeting before the call are put back: her figures are what she carries now.</summary>
    public void Reloaded(IEnumerable<Thing> carried)
    {
        cargo = SeaCargo.Reckon(carried).ToList();
        Trader.Unmake();
    }

    /// <summary>She is being boarded (LR50): what her hold is worth now, before it is taken, is what her port loses.</summary>
    internal void Taking() => takenValue = CargoNow.Total;

    /// <summary>
    /// Her goods (LR47): a trader's stock of her kind for its silver and any animals aboard, with its goods put back and hers made from her manifest
    /// in their place. A ship with no manifest carries the ordinary stock.
    /// </summary>
    protected internal override List<Thing> MakeGoods(TraderKindDef kind)
    {
        List<Thing> stock = base.MakeGoods(kind);
        CargoManifest manifest = Manifest;
        if (manifest.Empty) return stock;
        foreach (Thing thing in stock.Where(static t => t is not Pawn && t.def != ThingDefOf.Silver).ToList())
        {
            stock.Remove(thing);
            thing.Destroy();
        }
        stock.AddRange(SeaCargo.Make(manifest, kind, Faction?.def.techLevel ?? TechLevel.Industrial, ID));
        if (Seen.Wants("sea.cargo", null, "made")) Seen.Note("sea.cargo", null, shipName + ": " + SeaCargo.Words(manifest), "made",
            new[] { new KeyValuePair<string, double>("silver", manifest.Total) });
        return stock;
    }

    /// <summary>The panel's line for her hold, once her port has loaded her: about how much, and of what.</summary>
    string CargoText()
    {
        CargoManifest now = CargoNow;
        return now.Empty ? "" : "PhobosSea_ShipCargo".Translate(((int)now.Total).Named("SILVER"), SeaCargo.Words(now).Named("GOODS")).Resolve();
    }

    void ExposeCargo()
    {
        Scribe_Collections.Look(ref cargo, "PhobosSea_Cargo", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) cargo ??= new List<double>();
    }
}
