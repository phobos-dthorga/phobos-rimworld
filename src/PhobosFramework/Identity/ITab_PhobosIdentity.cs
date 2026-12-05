using System.Collections.Generic;
using Phobos.Framework.Interface;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Identity;

/// <summary>
/// The Identity tab (Framework 0.472.0; docs/development/identity-cards.md, ID1 to ID4): a person's cards in a row, one shown large; a click turns it
/// over to its back. On every person, their body and their grave. A stranger's cards wait until somebody has looked through their things, and the
/// tab says so, with a button that sends the nearest free colonist. Presentation only: it reads <see cref="IdentityCards"/> and asks it to send.
/// <para>Cost: nothing while closed. Open, the cards are gathered at most once a game hour, and each picture is painted once and kept.</para>
/// </summary>
public class ITab_PhobosIdentity : ITab
{
    const string GuardKey = "The Identity tab";
    const float RowHeight = 84f;
    const float ThumbWidth = 92f;
    const float ThumbGap = 8f;
    const float CardWidth = 432f;
    const float BandHeight = 26f;
    const float HeadBand = 56f;
    const float MarkSize = 28f;
    const float LineHeight = 24f;
    const float FootHeight = 34f;
    /// <summary>How much colour a kept card of one who is gone loses (agent's figure, KS9).</summary>
    const float MutedShare = 0.7f;

    static readonly CardPictures pictures = new();
    static Game? picturesOf;
    static Thing? shownFor;
    static int chosen;
    static bool turned;
    Vector2 rowScroll, backScroll;

    public ITab_PhobosIdentity()
    {
        size = new Vector2(CardWidth + 40f, 520f);
        labelKey = "PhobosIdentity_Tab";
    }

    /// <summary>The person shown: the one selected, the one in a selected body, or the one in a selected grave.</summary>
    Pawn? Person => PersonIn(SelThing);

    public static Pawn? PersonIn(Thing? thing) => thing switch
    {
        Pawn pawn => pawn,
        Corpse corpse => corpse.InnerPawn,
        Building_CorpseCasket { Corpse: { } corpse } => corpse.InnerPawn,
        _ => null,
    };

    /// <summary>Somebody's personal effects, selected: their cards as kept (Framework 0.473.0, KS5).</summary>
    PhobosPersonalEffects? Effects => SelThing as PhobosPersonalEffects;

    public override bool IsVisible => Effects != null || Person is { RaceProps.Humanlike: true };

    protected override void FillTab()
    {
        if (UiGuard.Resting(GuardKey)) return;
        try
        {
            if (Current.Game != picturesOf)
            {
                pictures.Clear();
                picturesOf = Current.Game;
            }
            Thing? shown = (Thing?)Effects ?? Person;
            if (shown == null) return;
            if (shown != shownFor)
            {
                shownFor = shown;
                chosen = 0;
                turned = false;
            }
            Rect rect = new Rect(0f, 0f, size.x, size.y).ContractedBy(14f);
            if (Effects is { } effects) DrawKept(rect, effects);
            else if (Person is { } person) Draw(rect, person);
        }
        catch (System.Exception e) { UiGuard.Report(GuardKey, e); }
    }

    void Draw(Rect rect, Pawn person)
    {
        if (!IdentityCards.Readable(person))
        {
            DrawUnread(rect, person);
            return;
        }
        IReadOnlyList<IdentityCard> cards = IdentityCards.For(person);
        if (cards.Count == 0)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, ColoredText.SubtleGrayColor)) Widgets.Label(rect, "PhobosIdentity_NoCards".Translate(person.LabelShort.Named("NAME")));
            return;
        }
        DrawCards(new Rect(rect.x, rect.y, rect.width, rect.height - FootHeight), cards);
        DrawFoot(new Rect(rect.x, rect.yMax - FootHeight + 4f, rect.width, FootHeight - 4f), person);
    }

    /// <summary>Somebody's personal effects (KS5, KS9): their cards as kept, and when and how they were kept.</summary>
    void DrawKept(Rect rect, PhobosPersonalEffects effects)
    {
        IReadOnlyList<IdentityCard> cards = effects.Cards;
        if (cards.Count == 0)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, ColoredText.SubtleGrayColor)) Widgets.Label(rect, "PhobosIdentity_KeptNoCards".Translate(effects.PersonName.Named("NAME")));
            return;
        }
        DrawCards(new Rect(rect.x, rect.y, rect.width, rect.height - FootHeight), cards);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, ColoredText.SubtleGrayColor))
            Widgets.Label(new Rect(rect.x, rect.yMax - FootHeight + 4f, rect.width, FootHeight), effects.GetInspectString());
        if (Seen.Wants("framework.keepsake-tab", null, cards.Count > 0 ? "cards" : "none")) Seen.Note("framework.keepsake-tab", null, effects.PersonName, "cards");
    }

    /// <summary>
    /// Under a colonist's cards, what may be asked of them: to keep their effects should they die (KS3), and for a copy, papers of its own (DU4).
    /// Presentation only: each asks <see cref="Keepsakes"/> or <see cref="Duplicates"/>.
    /// </summary>
    static void DrawFoot(Rect rect, Pawn person)
    {
        if (person.Dead || !IdentityCards.Ours(person)) return;
        float right = rect.xMax;
        if (Duplicates.IsCopy(person) && !Duplicates.OwnPapers(person))
        {
            var button = new Rect(right - 220f, rect.y, 220f, 28f);
            AcceptanceReport may = Duplicates.MayBecomeOwn(person);
            if (Widgets.ButtonText(button, "      " + "PhobosIdentity_OwnButton".Translate(), active: may.Accepted))
                Find.WindowStack.Add(new Dialog_PhobosOwnPapers(person));
            GUI.DrawTexture(new Rect(button.x + 6f, button.y + 4f, 20f, 20f), IdentityTextures.Rename);
            TooltipHandler.TipRegion(button, may.Accepted ? "PhobosIdentity_OwnTip".Translate(person.LabelShort.Named("NAME")).Resolve() : may.Reason);
            right = button.x - 10f;
        }
        bool on = Keepsakes.Marked(person), was = on;
        var box = new Rect(rect.x, rect.y + 2f, right - rect.x, 24f);
        Widgets.CheckboxLabeled(box, "PhobosIdentity_KeepLiving".Translate(), ref on, disabled: !Keepsakes.MayMark(person).Accepted);
        TooltipHandler.TipRegion(box, "PhobosIdentity_KeepLivingTip".Translate(person.LabelShort.Named("NAME")));
        if (on != was) Keepsakes.Toggle(person);
    }

    void DrawCards(Rect rect, IReadOnlyList<IdentityCard> cards)
    {
        if (chosen >= cards.Count) chosen = 0;

        // The row of cards, small; the chosen one marked.
        var row = new Rect(rect.x, rect.y, rect.width, RowHeight);
        var inner = new Rect(0f, 0f, cards.Count * (ThumbWidth + ThumbGap), RowHeight - 16f);
        Widgets.ScrollHorizontal(row, ref rowScroll, inner);
        Widgets.BeginScrollView(row, ref rowScroll, inner);
        for (int i = 0; i < cards.Count; i++)
        {
            var thumb = new Rect(i * (ThumbWidth + ThumbGap), 0f, ThumbWidth, ThumbWidth * CardLandscape.Height / CardLandscape.Width);
            DrawFace(thumb, cards[i], small: true);
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperCenter, i == chosen ? Color.white : ColoredText.SubtleGrayColor))
                Widgets.Label(new Rect(thumb.x - 4f, thumb.yMax + 1f, thumb.width + 8f, 16f), cards[i].Title.Truncate(thumb.width + 8f));
            if (i == chosen) Widgets.DrawBox(thumb.ExpandedBy(2f), 2);
            else Widgets.DrawHighlightIfMouseover(thumb);
            if (Widgets.ButtonInvisible(thumb))
            {
                chosen = i;
                turned = false;
                backScroll = Vector2.zero;
            }
        }
        Widgets.EndScrollView();

        // The chosen card, large. A click turns it over.
        IdentityCard card = cards[chosen];
        float width = Mathf.Min(CardWidth, rect.width);
        var face = new Rect(rect.x + (rect.width - width) / 2f, row.yMax + 8f, width, width * CardLandscape.Height / CardLandscape.Width);
        if (turned) DrawBack(face, card);
        else DrawFace(face, card, small: false);
        TooltipHandler.TipRegion(face, (turned ? "PhobosIdentity_TurnToFront" : "PhobosIdentity_TurnToBack").Translate());
        if (Widgets.ButtonInvisible(face))
        {
            turned = !turned;
            backScroll = Vector2.zero;
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperCenter, ColoredText.SubtleGrayColor))
            Widgets.Label(new Rect(rect.x, face.yMax + 6f, rect.width, 20f), "PhobosIdentity_Hint".Translate());
    }

    /// <summary>A stranger nobody has looked through yet: why their cards are closed, and the button to send somebody.</summary>
    static void DrawUnread(Rect rect, Pawn person)
    {
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
            Widgets.Label(new Rect(rect.x, rect.y, rect.width, 60f), "PhobosIdentity_Unread".Translate(person.LabelShort.Named("NAME")));
        AcceptanceReport may = IdentityCards.MaySearch(person);
        var button = new Rect(rect.x, rect.y + 70f, 260f, 34f);
        if (!may.Accepted || IdentityCards.Spot(person) is not { Spawned: true })
        {
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, ColoredText.SubtleGrayColor))
                Widgets.Label(new Rect(rect.x, button.y, rect.width, 60f), may.Reason.NullOrEmpty() ? "PhobosIdentity_NotNow".Translate(person.LabelShort.Named("NAME")).Resolve() : may.Reason);
            return;
        }
        if (Widgets.ButtonText(button, "      " + "PhobosIdentity_SearchButton".Translate(person.LabelShort.Named("NAME"))))
            IdentityCards.Order(person);
        GUI.DrawTexture(new Rect(button.x + 8f, button.y + 7f, 20f, 20f), TexButton.Search);
        TooltipHandler.TipRegion(button, "PhobosIdentity_SearchTip".Translate(person.LabelShort.Named("NAME")));
    }

    static void DrawFace(Rect rect, IdentityCard card, bool small)
    {
        if (card.Empty)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.08f, 0.08f, 0.09f, 0.9f));
            using (new TextBlock(ColoredText.SubtleGrayColor)) Widgets.DrawBox(rect, 1);
            if (!small)
                using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, ColoredText.SubtleGrayColor)) Widgets.Label(rect, card.Subline);
            return;
        }
        GUI.DrawTexture(rect, Picture(card), ScaleMode.StretchToFill);
        if (small) return;

        var top = new Rect(rect.x, rect.y, rect.width, BandHeight);
        Widgets.DrawBoxSolid(top, new Color(0f, 0f, 0f, 0.45f));
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, Color.white)) Widgets.Label(top.ContractedBy(8f, 0f), card.Title);

        float x = rect.xMax - 6f;
        foreach (IdentityMark mark in card.Marks)
        {
            x -= MarkSize;
            var at = new Rect(x, top.yMax + 6f, MarkSize, MarkSize);
            Widgets.DrawBoxSolid(at.ExpandedBy(2f), new Color(0f, 0f, 0f, 0.4f));
            using (new TextBlock(mark.Colour)) GUI.DrawTexture(at, mark.Icon);
            TooltipHandler.TipRegion(at, mark.Tip);
            x -= 6f;
        }

        var bottom = new Rect(rect.x, rect.yMax - HeadBand, rect.width, HeadBand);
        Widgets.DrawBoxSolid(bottom, new Color(0f, 0f, 0f, 0.5f));
        using (new TextBlock(GameFont.Medium, TextAnchor.UpperLeft, Color.white))
            Widgets.Label(new Rect(bottom.x + 10f, bottom.y + 2f, bottom.width - 20f, 32f), card.Headline.Truncate(bottom.width - 20f));
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, new Color(0.85f, 0.85f, 0.85f)))
            Widgets.Label(new Rect(bottom.x + 10f, bottom.y + 33f, bottom.width - 20f, 20f), card.Subline.Truncate(bottom.width - 20f));
    }

    void DrawBack(Rect rect, IdentityCard card)
    {
        (Color paper, Color ink, Color edge, int edgeWidth) = PaperStock.Of(card.Tech, card.Tint ?? Color.grey, card.Gilt);
        Widgets.DrawBoxSolid(rect, paper);
        using (new TextBlock(edge)) Widgets.DrawBox(rect, edgeWidth);
        Rect inner = rect.ContractedBy(12f);
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, ink)) Widgets.Label(new Rect(inner.x, inner.y, inner.width, 24f), card.Title);
        var list = new Rect(inner.x, inner.y + 28f, inner.width, inner.height - 28f);
        float labelWidth = inner.width * 0.36f;
        float valueWidth = list.width - labelWidth - 16f;
        float height = 0f;
        using (new TextBlock(GameFont.Small)) foreach (IdentityLine line in card.Back) height += Mathf.Max(LineHeight, Text.CalcHeight(line.Value, valueWidth));
        var view = new Rect(0f, 0f, list.width - 16f, height);
        Widgets.BeginScrollView(list, ref backScroll, view);
        float y = 0f;
        foreach (IdentityLine line in card.Back)
        {
            float tall;
            using (new TextBlock(GameFont.Small)) tall = Mathf.Max(LineHeight, Text.CalcHeight(line.Value, valueWidth));
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, new Color(ink.r, ink.g, ink.b, 0.7f))) Widgets.Label(new Rect(0f, y + 3f, labelWidth, tall), line.Label);
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, ink)) Widgets.Label(new Rect(labelWidth, y, valueWidth, tall), line.Value);
            y += tall;
        }
        Widgets.EndScrollView();
    }

    /// <summary>
    /// A card's front, painted by its worker the first time and kept; a plain card where the worker cannot paint it. Then, for every kind, what the
    /// card itself asks (0.473.0): turned over for a copy (DU1), cracked by a hidden fault (DU3), muted for one who is gone (KS9).
    /// </summary>
    static Texture2D Picture(IdentityCard card) => pictures.Get(card.Key + (card.Mirrored ? "|m" : "") + (card.Muted ? "|q" : "") + (card.Cracks > 0f ? "|c" + Mathf.RoundToInt(card.Cracks * 10f) : ""), () =>
    {
        PhobosIdentityCardDef kind = card.Def;
        Color[]? pixels = OthersCode.Ask<Color[]?>(kind, () => kind.Worker.Paint(card), null);
        if (pixels == null || pixels.Length != CardLandscape.Width * CardLandscape.Height)
        {
            pixels = new Color[CardLandscape.Width * CardLandscape.Height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(0.3f, 0.3f, 0.32f);
        }
        if (card.Mirrored) CardLandscape.Mirror(pixels);
        if (card.Cracks > 0f) CardLandscape.Crack(pixels, card.Seed, Mathf.RoundToInt(card.Cracks * 10f) / 10f);
        if (card.Muted) CardLandscape.Mute(pixels, MutedShare);
        return CardLandscape.Texture(pixels);
    });
}

/// <summary>
/// Adds the Identity tab to every kind of person, their bodies and graves (Framework 0.472.0, ID1). Cost: once at start-up, one pass over the thing
/// Defs.
/// </summary>
[StaticConstructorOnStartup]
public static class IdentityTabStartup
{
    static IdentityTabStartup()
    {
        InspectTabBase tab = InspectTabManager.GetSharedInstance(typeof(ITab_PhobosIdentity));
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            bool person = def.race is { Humanlike: true };
            bool body = def.IsCorpse && def.ingestible?.sourceDef?.race is { Humanlike: true };
            bool grave = def.thingClass != null && typeof(Building_CorpseCasket).IsAssignableFrom(def.thingClass);
            if (!person && !body && !grave) continue;
            def.inspectorTabs ??= new List<System.Type>();
            if (!def.inspectorTabs.Contains(typeof(ITab_PhobosIdentity))) def.inspectorTabs.Add(typeof(ITab_PhobosIdentity));
            def.inspectorTabsResolved ??= new List<InspectTabBase>();
            if (!def.inspectorTabsResolved.Contains(tab)) def.inspectorTabsResolved.Add(tab);
        }
    }
}
