using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Health;
using Phobos.Framework.Items;
using Phobos.Framework.Kit;
using Phobos.Framework.PowerLines;
using Phobos.Framework.WorldLines;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Pits;

/// <summary>
/// What a pit fire is to the towns in its smoke (D'thorga Industry 0.14.0; HM391): they think less of the colony, their fields give less while it lasts, they send no hands, and they remember it until it is put right, by
/// silver, by medicine or by a doctor who comes with some. Taking their people in waits for the design of settling people.
/// </summary>
public static class PitTowns
{
    static GameComponent_PhobosPits? Book => GameComponent_PhobosPits.Current;

    /// <summary>What a town still thinks less of the colony for smoke, in goodwill; 0 once it was put right.</summary>
    public static int Owed(Settlement town) => Book?.Owed(town.ID) ?? 0;

    /// <summary>The towns in the smoke think less of whose pit it is, and remember it. Those that are enemies already think no worse.</summary>
    internal static void Mind(WorldObject_PhobosPit pit, List<Settlement> towns, int less)
    {
        var said = new List<string>();
        foreach (Settlement town in towns.Where(static town => town.Faction is { } faction && !faction.HostileTo(Faction.OfPlayer) && !faction.def.permanentEnemy))
        {
            int before = town.Faction.PlayerGoodwill;
            town.Faction.TryAffectGoodwillWith(Faction.OfPlayer, -less, canSendMessage: false, canSendHostilityLetter: true, PitDefOf.PhobosIndustry_PitSmoke);
            Book?.Remember(town.ID, less);
            said.Add("PhobosPit_SmokeTown".Translate(town.LabelCap.Named("TOWN"), town.Faction.Name.Named("FACTION"), (-less).ToStringWithSign().Named("GOODWILL")).Resolve());
            if (Seen.Wants("industry.pit-smoke", null, "minded")) Seen.Note("industry.pit-smoke", null, town.LabelCap, "minded", new[] { new KeyValuePair<string, double>("before", before), new KeyValuePair<string, double>("after", town.Faction.PlayerGoodwill), new KeyValuePair<string, double>("owed", Owed(town)) });
        }
        if (said.Count == 0) return;
        PitWords.Letter("PhobosPit_SmokeLabel", "PhobosPit_Smoke".Translate(pit.Label.Named("PIT"), pit.FireDays.Named("DAYS")) + "\n\n" + string.Join("\n", said) + "\n\n" + "PhobosPit_SmokeRight".Translate(), LetterDefOf.NegativeEvent, pit);
    }

    /// <summary>A pit fire is news to everybody, in the colony's own paper and the radio log.</summary>
    internal static void News(WorldObject_PhobosPit pit, string sentence) => PitFireNews.Tell(pit.Label, sentence);

    // ---- What it does to their fields ----

    static (Game? Game, int Tick, List<(HashSet<int> Towns, double Lost)> Fires) burning;

    /// <summary>What part of a day's harvest the smoke costs the farms of a town, 0 to 1. Asked once a day for each town, so the fires are looked up once a tick.</summary>
    internal static double HarvestLost(Settlement town)
    {
        int now = Find.TickManager.TicksGame;
        if (burning.Game != Verse.Current.Game || burning.Tick != now)
            burning = (Verse.Current.Game, now, Find.WorldObjects.AllWorldObjects.OfType<WorldObject_PhobosPit>().Where(static pit => pit.Burning)
                .Select(static pit => (new HashSet<int>(pit.Smoked().Select(static each => each.ID)), pit.Bare * pit.FireFigures!.harvestLost)).ToList());
        if (burning.Fires.Count == 0) return 0.0;
        double lost = burning.Fires.Where(fire => fire.Towns.Contains(town.ID)).Select(static fire => fire.Lost).DefaultIfEmpty(0.0).Max();
        if (lost > 0.0 && Seen.Wants("industry.pit-smoke", null, "harvest")) Seen.Note("industry.pit-smoke", null, town.LabelCap, "harvest", new[] { new KeyValuePair<string, double>("lost", lost) });
        return lost;
    }

    // ---- Fire brought by others ----

    /// <summary>What can set a pit alight from outside, where bare coal lies: both reach such a tile by themselves, and neither is sent because of the pit.</summary>
    internal static void Register()
    {
        LivingEconomy.FieldsHarmed.Add(HarvestLost);
        PowerLineDangers.Burnt += static ends => Light(pit => ends.Contains(pit.Tile), PitFireCause.PowerLine);
        SkyBlackouts.Happened += static (tile, _, _) => Light(pit => pit.Tile.Layer == tile.Layer && Find.WorldGrid.IsNeighborOrSame(pit.Tile, tile), PitFireCause.Burst);
    }

    static void Light(Func<WorldObject_PhobosPit, bool> where, PitFireCause why)
    {
        foreach (WorldObject_PhobosPit pit in Find.WorldObjects.AllWorldObjects.OfType<WorldObject_PhobosPit>().Where(where).ToList()) pit.Catch(why);
    }

    // ---- Putting it right ----

    static PitFireFigures F => PitGround.Kinds.Select(static def => def.GetModExtension<PhobosPitExtension>().fire).FirstOrDefault(static fire => fire != null) ?? new PitFireFigures();

    static List<Thing> Medicine(Caravan caravan) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(static thing => thing.def.IsMedicine).OrderBy(static thing => thing.GetStatValue(StatDefOf.MedicalPotency)).ToList();

    static Pawn? Doctor(Caravan caravan) => CaravanHands.All(caravan).Where(static pawn => !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Doctor) && pawn.skills?.GetSkill(SkillDefOf.Medicine) is { TotallyDisabled: false } skill && skill.Level >= F.doctorSkill)
        .OrderByDescending(static pawn => pawn.skills.GetSkill(SkillDefOf.Medicine).Level).FirstOrDefault();

    /// <summary>How many pieces of a caravan's medicine come to so much potency, the plainest first; null when it carries too little.</summary>
    static List<(Thing Thing, int Count)>? Packed(Caravan caravan, double potency)
    {
        var given = new List<(Thing, int)>();
        foreach (Thing thing in Medicine(caravan))
        {
            double each = thing.GetStatValue(StatDefOf.MedicalPotency);
            if (potency <= 1e-6 || each <= 0.0) continue;
            int count = Math.Min(thing.stackCount, (int)Math.Ceiling(potency / each - 1e-6));
            given.Add((thing, count));
            potency -= count * each;
        }
        return potency <= 1e-6 ? given : null;
    }

    static void Settle(Caravan caravan, Settlement town, string how, string text)
    {
        int owed = Owed(town), before = town.Faction.PlayerGoodwill;
        Book?.Settle(town.ID);
        FactionThanks.Give(town.Faction, owed, PitDefOf.PhobosIndustry_PitSmokePutRight);
        Messages.Message(text, caravan, MessageTypeDefOf.PositiveEvent, historical: false);
        if (Seen.WantsResult("industry.pit-amends", Owed(town) == 0, null, how)) Seen.Result("industry.pit-amends", Owed(town) == 0, null, town.LabelCap, how, new[] { new KeyValuePair<string, double>("owed", owed), new KeyValuePair<string, double>("before", before), new KeyValuePair<string, double>("after", town.Faction.PlayerGoodwill) });
    }

    static List<FloatMenuOption> Menu(Caravan caravan, Settlement town)
    {
        int owed = Owed(town), silver = PitFireRule.Silver(owed, F);
        NamedArgument name = town.LabelCap.Named("TOWN");
        var menu = new List<FloatMenuOption>();
        string pay = "PhobosPit_AmendsPay".Translate(silver.Named("SILVER")).Resolve();
        menu.Add(WorldObject_PhobosPit.SilverOf(caravan) < silver ? new FloatMenuOption(pay + ": " + "PhobosPit_AmendsShort".Translate().Resolve(), null) : new FloatMenuOption(pay, () =>
        {
            if (Owed(town) == 0 || WorldObject_PhobosPit.SilverOf(caravan) < silver) return;
            Stacks.Spend(SiteBuild.Carried(caravan, ThingDefOf.Silver), silver);
            Settle(caravan, town, "paid", "PhobosPit_AmendsPaid".Translate(name, silver.Named("SILVER")).Resolve());
        }));
        Pawn? doctor = Doctor(caravan);
        double potency = PitFireRule.Medicine(owed, doctor != null, F);
        int pieces = Packed(caravan, potency)?.Sum(static one => one.Count) ?? 0;
        string help = doctor != null ? "PhobosPit_AmendsDoctor".Translate(doctor.LabelShortCap.Named("DOCTOR"), potency.ToString("0.#").Named("MEDICINE")).Resolve()
            : "PhobosPit_AmendsMedicine".Translate(potency.ToString("0.#").Named("MEDICINE"), F.doctorSkill.Named("SKILL")).Resolve();
        menu.Add(pieces == 0 ? new FloatMenuOption(help + ": " + "PhobosPit_AmendsShort".Translate().Resolve(), null) : new FloatMenuOption(help, () =>
        {
            if (Owed(town) == 0 || Packed(caravan, potency) is not { } given) return;
            foreach ((Thing thing, int count) in given) thing.SplitOff(count).Destroy();
            doctor?.skills.Learn(SkillDefOf.Medicine, 500f);
            Settle(caravan, town, doctor != null ? "doctor" : "medicine", (doctor != null ? "PhobosPit_AmendsTreated".Translate(doctor.LabelShortCap.Named("DOCTOR"), name) : "PhobosPit_AmendsGiven".Translate(name)).Resolve());
        }));
        return menu;
    }

    /// <summary>The button on a caravan that stands at a town which remembers smoke; null anywhere else.</summary>
    internal static Command_Action? Button(Caravan caravan)
    {
        if (Book is not { AnyOwed: true } || CaravanVisitUtility.SettlementVisitedNow(caravan) is not { } town || Owed(town) == 0) return null;
        return new Command_Action
        {
            defaultLabel = "PhobosPit_Amends".Translate(),
            defaultDesc = "PhobosPit_AmendsDesc".Translate(town.LabelCap.Named("TOWN"), Owed(town).Named("GOODWILL")).Resolve(),
            icon = KitIcons.Get("UI/Commands/OfferGifts"),
            action = () => Find.WindowStack.Add(new FloatMenu(Menu(caravan, town))),
        };
    }
}

[DefOf]
public static class PitDefOf
{
    public static HistoryEventDef PhobosIndustry_PitSmoke = null!;
    public static HistoryEventDef PhobosIndustry_PitSmokePutRight = null!;

    static PitDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(PitDefOf));
}
