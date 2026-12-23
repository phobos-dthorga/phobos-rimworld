using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>The chance of a part by how many people live in a town, for factions of a tech level and above.</summary>
public class TownRadioOdds
{
    public TechLevel minTechLevel = TechLevel.Industrial;
    /// <summary>People against the chance, 0 to 1.</summary>
    public SimpleCurve byPeople = new();
}

/// <summary>What a belief of the town's ideoligion adds to the chance.</summary>
public class TownRadioBelief
{
    public MemeDef? meme;
    public float adds;
}

/// <summary>
/// One thing a town may have on the air (Radio 0.199.0; docs/development/living-region.md, LR1): the bands it brings, or the modems, or the sky, or only a receiver. A town's set is its
/// faction's kit (<see cref="SettlementRadioKitDef"/>: how strong, how tall a mast) with the parts the town has. Data, so another modder adds a part, or changes the odds.
/// </summary>
public class PhobosTownRadioPartDef : Def
{
    /// <summary>Its place in a list the player reads.</summary>
    public int order;
    /// <summary>The bands a town with it works. They need not be the kit's.</summary>
    public List<BandDef> bands = new();
    /// <summary>The modems a town with it has, of those its kit has.</summary>
    public List<ModeDef> modems = new();
    /// <summary>Somebody there works satellites: a small beam turned up at them, on the town's own bands from VHF up.</summary>
    public bool satellites;
    /// <summary>It hears and cannot answer. Only where the town has nothing that sends.</summary>
    public bool receiveOnly;
    /// <summary>Only for a town by the sea.</summary>
    public bool needsCoast;
    /// <summary>Whether people on foot carry a set for it (Radio 0.546.0): not one meant for aircraft or boats.</summary>
    public bool onFoot = true;
    /// <summary>The chances, by tech level: those of the highest level a faction has reached are used.</summary>
    public List<TownRadioOdds> odds = new();
    /// <summary>What is added to the chance by the sea, in large hills and mountains, and where no other town is near.</summary>
    public float coastAdds, hillsAdds, lonelyAdds;
    public List<TownRadioBelief> beliefs = new();
    /// <summary>What a town pays for it, in silver (Radio 0.208.0, LR29). With none, no town ever buys it.</summary>
    public float price;
    /// <summary>The thing itself, as in "they bought an HF set": without it, the label with "set" is never made up in code, so the label alone stands.</summary>
    [MustTranslate] public string? setLabel;
    public string SetLabel => setLabel ?? label;
    /// <summary>The player's own things that put it on the air there, given or sold to a town (LR4).</summary>
    public List<ThingDef> sets = new();

    /// <summary>Whether it brings a band that is not HF: what carries near, and up to a satellite.</summary>
    public bool Near => bands.Exists(static band => band.path != BandPath.Hf && !band.Microwave);
    /// <summary>Whether it is of use only beside such a band.</summary>
    public bool NeedsNear => bands.Count == 0 && !receiveOnly;

    static List<PhobosTownRadioPartDef>? inOrder;
    public static List<PhobosTownRadioPartDef> InOrder
    {
        get
        {
            if (inOrder != null) return inOrder;
            inOrder = new List<PhobosTownRadioPartDef>(DefDatabase<PhobosTownRadioPartDef>.AllDefsListForReading);
            inOrder.SortBy(static part => part.order, static part => part.defName);
            return inOrder;
        }
    }

    /// <summary>The part that brings a band, or null for one no part does.</summary>
    public static PhobosTownRadioPartDef? For(BandDef? band)
    {
        if (band != null)
            foreach (PhobosTownRadioPartDef part in InOrder)
                if (part.bands.Contains(band)) return part;
        return null;
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (bands.Count == 0 && modems.Count == 0 && !satellites && !receiveOnly) yield return "it brings nothing: no bands, modems, satellites or receiver";
        if (receiveOnly && bands.Count > 0) yield return "a receiver brings no bands to send on";
        if (odds.Count == 0) yield return "no odds: no town ever has it";
    }
}

/// <summary>The figures for towns' sets that belong to no one part (Radio 0.199.0). One Def.</summary>
public class PhobosTownRadioRulesDef : Def
{
    /// <summary>A town with no other within this many tiles is on its own.</summary>
    public float lonelyTiles = 5f;
    /// <summary>People against the share of its kit's power, and of its mast's height.</summary>
    public SimpleCurve powerByPeople = new();
    public SimpleCurve mastByPeople = new();
    /// <summary>How likely a friend is to speak of a town of theirs in a chat of an hour or more.</summary>
    public float friendTellsChance = 0.35f;
    /// <summary>How likely a call with a town is to bring something of its past (Radio 0.201.0), once a day at most.</summary>
    public float callTellsChance = 0.3f;

    // ---- How towns change (Radio 0.208.0; LR3, LR4, LR29) ----

    /// <summary>What a town of a faction that keeps no radio builds on once it was given one: how strong, how tall a mast.</summary>
    public SettlementRadioKitDef? givenKit;
    /// <summary>The share of what is bought and sold in a town that goes to its savings, and of a trade with its people at the player's home. A gift goes there whole.</summary>
    public float tradeShare = 0.05f, visitorShare = 0.025f;
    /// <summary>The silver each of its people puts by in a year, from the town's own trade.</summary>
    public float ownPerPersonYear = 0.25f;
    /// <summary>The silver a town takes from its savings for each of its people lost to a beaten raid (Radio 0.233.0, LM3): to arm and keep the next.</summary>
    public float lossSilver = 15f;
    /// <summary>The hours after a town's last loss before its own radio is heard speaking of it (Radio 0.253.0, LM5) [A].</summary>
    public float lossNewsHours = 6f;
    /// <summary>The days after a town's last loss that its radio still speaks of it; after that it is old news, never heard (LM5) [A].</summary>
    public float lossNewsDays = 2f;
    /// <summary>People against the days a fallen mast takes to mend.</summary>
    public SimpleCurve mendDaysByPeople = new();
    /// <summary>The longest a town the colony works with is silent, in days.</summary>
    public int worstDaysInUse = 7;
    /// <summary>What mending costs, as a share of the part's price.</summary>
    public float mendCostShare = 0.4f;
    /// <summary>How far an enemy's town may be, in tiles, and still send raiders.</summary>
    public float enemyTiles = 40f;
    /// <summary>The components a colonist uses to mend a town's radio on a visit, and the goodwill it earns.</summary>
    public int mendComponents = 2, mendGoodwill = 8;
    /// <summary>How many days a careful voice waits between whispers, on average.</summary>
    public float whisperDays = 12f;

    static PhobosTownRadioRulesDef? only;
    public static PhobosTownRadioRulesDef Only => only ??= DefDatabase<PhobosTownRadioRulesDef>.GetNamed("PhobosRadio_TownRules");
}
