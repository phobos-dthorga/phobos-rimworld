using Phobos.Framework.Rules;
using System.Collections.Generic;
using Phobos.Radio.Physics;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>A far operator's signature, the same pen squiggle for the same name (<see cref="CardArtRule.Signature"/>): on QSL cards, and under a researcher's letters.</summary>
public static class PenSignature
{
    public static void Draw(Rect box, string name, Color ink)
    {
        List<(float X, float Y)> pen = CardArtRule.Signature(name);
        for (int i = 1; i < pen.Count; i++)
            Widgets.DrawLine(new Vector2(box.x + pen[i - 1].X * box.width, box.yMax - pen[i - 1].Y * box.height),
                new Vector2(box.x + pen[i].X * box.width, box.yMax - pen[i].Y * box.height), ink, 1.5f);
    }
}
