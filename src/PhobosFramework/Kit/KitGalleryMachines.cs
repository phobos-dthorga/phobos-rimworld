using System.Collections.Generic;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// The gallery's samples of the pieces for one machine's screen (Framework 0.910.0; first for a machine's parts window and its tab). Each uses only
/// the kit's public calls, so a modder can copy one. The machine and its figures are made up.
/// </summary>
static class KitGalleryMachines
{
    const float DialWide = 118f;
    public const float StageHeight = 110f;
    public const float BannersHeight = 3f * KitBanner.LeastHeight + 12f;
    public static readonly float DialsHeight = KitDials.HeightFor(DialWide) + 12f;
    public static readonly float SlotsHeight = KitTiles.HeightOf(4, 2, KitSlots.Height);
    public const float TraceHeight = 24f;

    /// <summary>One of the game's own pictures, for the samples: steel.</summary>
    static Texture2D Sample => KitIcons.Get("Things/Item/Resource/Metal/Metal_a", "UI/Commands/DesirePower");

    static readonly KitEase ease = new();

    public static void Dials(Rect rect)
    {
        KitStage.Board(rect);
        var marks = new[] { new KitDialMark(0.7f, KitColours.Caution), new KitDialMark(0.85f, KitColours.Bad) };
        KitDial[] dials =
        {
            new("PhobosKit_SampleDialLoad".Translate(), "PhobosKit_SampleDialLoadValue".Translate(), 0.47f) { Note = "PhobosKit_SampleDialLoadOf".Translate() },
            new("PhobosKit_SampleDialHeat".Translate(), "PhobosKit_SampleDialHeatValue".Translate(), 0.75f) { Colour = KitColours.Caution, Marks = marks },
            new("PhobosKit_SampleDialSpeed".Translate(), 1f.ToStringPercent(), 1f) { Next = 0.6f, NextValue = 0.6f.ToStringPercent() },
            new("PhobosKit_SampleDialFuel".Translate(), "PhobosKit_SampleDialNone".Translate(), float.NaN),
        };
        for (int i = 0; i < dials.Length; i++)
            KitDials.Draw(new Rect(rect.x + 8f + i * (DialWide + 10f), rect.y + 6f, DialWide, rect.height - 12f), dials[i], ease.To(dials[i].Label, dials[i].Share));
    }

    public static void Slots(Rect rect)
    {
        KitSlot[] slots =
        {
            new("PhobosKit_SampleSlotPart".Translate(), KitSlotState.Filled)
            {
                Gives = "PhobosKit_SampleSlotGives".Translate(), Words = "PhobosKit_SampleSlotWorn".Translate(), Life = 0.88f, Picture = Sample, Button = "PhobosKit_SampleSlotOut".Translate(),
            },
            new("PhobosKit_SampleSlotPart".Translate(), KitSlotState.Failed)
            {
                Gives = "PhobosKit_SampleSlotGives".Translate(), Words = "PhobosKit_SampleSlotFailed".Translate(), Life = 0f, Picture = Sample, Button = "PhobosKit_SampleSlotOut".Translate(),
            },
            new("PhobosKit_SampleSlotPart".Translate(), KitSlotState.Ordered)
            {
                Gives = "PhobosKit_SampleSlotGives".Translate(), Words = "PhobosKit_SampleSlotOrdered".Translate(), Picture = Sample, Button = "PhobosKit_SampleSlotCancel".Translate(),
            },
            new("PhobosKit_SampleSlotFree".Translate(), KitSlotState.Free) { Gives = "PhobosKit_SampleSlotFreeHow".Translate(), Picture = Sample },
        };
        // A real screen acts on what comes back: its button pressed, or the slot itself clicked.
        for (int i = 0; i < slots.Length; i++) KitSlots.Draw(KitTiles.Cell(rect, i, 2, KitSlots.Height), slots[i]);
    }

    public static void Stage(Rect rect) => KitStage.Picture(new Rect(rect.x, rect.y, 180f, rect.height), Sample);

    public static void Banners(Rect rect)
    {
        (KitLampState State, string Words)[] banners =
        {
            (KitLampState.Good, "PhobosKit_SampleBannerGood".Translate()), (KitLampState.Waiting, "PhobosKit_SampleBannerWaiting".Translate()),
            (KitLampState.Bad, "PhobosKit_SampleBannerBad".Translate()),
        };
        for (int i = 0; i < banners.Length; i++)
            KitBanner.Draw(new Rect(rect.x, rect.y + i * (KitBanner.LeastHeight + 6f), rect.width, KitBanner.LeastHeight), banners[i].State, banners[i].Words);
    }

    static HistoryRing? ring;

    public static void Trace(Rect rect)
    {
        if (ring == null)
        {
            ring = new HistoryRing(48);
            for (int hour = 0; hour < 48; hour++) ring.Push(hour is > 12 and < 20 ? 0.3f : hour is > 30 and < 38 ? 0.6f + (hour - 30) * 0.04f : 0.6f);
        }
        KitTrace.Draw(new Rect(rect.x, rect.y, 240f, rect.height), ring, 0f, 1f, KitColours.Quiet);
    }
}
