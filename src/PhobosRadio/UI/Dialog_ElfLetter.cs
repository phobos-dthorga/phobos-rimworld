using Phobos.Framework.Kit;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A slow letter on the ELF line (Radio 0.508.0; docs/development/submarine-signals.md, VL16; the owner's card, "Code groups, and slow letters"): a few words, to every
/// boat in reach, spelled out at the line's pace. It shows how many letters it holds and how long it takes. Presentation only: posting is
/// <see cref="GameComponent_PhobosElfBell.PostLetter"/>.
/// </summary>
public class Dialog_ElfLetter : KitDialog
{
    readonly CompElfTransmitter line;
    string text = "";

    protected override Vector2 WantedSize => new(480f, 260f);

    protected override string? Title => "PhobosElf_DialogTitle".Translate(line.parent.LabelCap.Named("STATION"));

    public Dialog_ElfLetter(CompElfTransmitter line) => this.line = line;

    protected override void DrawBody(Rect inRect, Rect whole)
    {
        ElfFigures f = RadioRulesDef.Current.elf;
        float y = inRect.y;
        using (new TextBlock(GameFont.Tiny, KitColours.Quiet))
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 44f), "PhobosElf_DialogIntro".Translate(f.mostLetters.Named("MOST"), f.lettersPerHour.Named("RATE")));
        y += 48f;
        text = Widgets.TextField(new Rect(inRect.x, y, inRect.width, 30f), text);
        y += 36f;
        int letters = ElfRule.Letters(text);
        using (new TextBlock(GameFont.Tiny, KitColours.Quiet))
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 24f), "PhobosElf_DialogCount".Translate(letters.Named("COUNT"), f.mostLetters.Named("MOST"),
                GameComponent_PhobosElfBell.ToClock(ElfRule.LetterMinutes(letters, f.lettersPerHour)).Named("TIME")));
        y += 28f;
        string? refused = GameComponent_PhobosElfBell.LetterRefusal(line, text);
        using (new TextBlock(GameFont.Small, refused == null ? KitColours.Good : KitColours.Caution))
            Widgets.Label(new Rect(inRect.x, y, inRect.width - 180f, 50f), refused ?? "PhobosVlf_Ready".Translate().Resolve());
        var button = new Rect(inRect.xMax - 170f, inRect.yMax - 36f, 170f, 34f);
        bool pressed;
        using (new TextBlock(refused == null ? Color.white : KitColours.Quiet))
            pressed = Widgets.ButtonText(button, "");
        GUI.DrawTexture(new Rect(button.x + 6f, button.y + 5f, 24f, 24f), ElfIcons.Letter);
        using (new TextBlock(TextAnchor.MiddleCenter, refused == null ? Color.white : KitColours.Quiet))
            Widgets.Label(new Rect(button.x + 30f, button.y, button.width - 32f, button.height), "PhobosElf_SendButton".Translate());
        if (!pressed) return;
        if (GameComponent_PhobosElfBell.PostLetter(line, text) is { } why) Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
        else Close();
    }
}
