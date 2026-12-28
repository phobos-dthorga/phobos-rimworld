using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Mail;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Radio.UI;

/// <summary>
/// A place on the mail's map: a home of the colony's, a town, or a relay a letter has passed. Since Radio 0.189.0 also one of the colony's own who are away, at the place home last heard
/// them: that has no <paramref name="Place"/>, and <see cref="Road"/> says who.
/// </summary>
public sealed record MailMapPlace(WorldObject? Place, string Label, Color Colour, bool Ours, int Unread, string Tip)
{
    public PlanetTile Tile { get; init; } = Place?.Tile ?? PlanetTile.Invalid;
    public string? Road { get; init; }
}

/// <summary>
/// One stretch of a letter's way between two tiles, in the colour of how it was covered; <see cref="High"/> where it went over the top, by a satellite. One that is shut now is drawn
/// in dots, with when it opens (Radio 0.188.0): <paramref name="Opens"/> in short, and <paramref name="Tip"/> in full.
/// </summary>
/// <para>Since Radio 0.274.0 a leg may be drawn wider (<paramref name="Width"/>, nought for the usual) and fainter (its colour's alpha): the Ties tab's lines.</para>
public readonly record struct MailMapLeg(PlanetTile From, PlanetTile To, Color Colour, bool High, string? Opens = null, string? Tip = null, float Width = 0f, bool Jammed = false);

/// <summary>A letter's way on the map. Under way, <see cref="Item"/> says how far along it is; with none it is one that has come, and its way is run through over and over.
/// With no <paramref name="Icon"/> (Radio 0.254.0, the calls window's lines) nothing runs along it: it is only a line.</summary>
public sealed record MailMapWay(List<MailMapLeg> Legs, SatelliteMailItem? Item, Texture2D? Icon, string Tip);

/// <summary>
/// The mail's map (Radio 0.184.0; docs/development/radio-mail.md, "How it looks"; the owner's pick, the map on top): the colony's homes as lit diamonds, the towns it knows as
/// dots in their people's colours, and the mail itself on its way between them, as envelopes on lines in the colour of how they travel. What moves is moved by the game's own
/// clock, so it stands still while the game is paused.
/// <para>Since Radio 0.218.0 the player moves it: a click on empty ground brings that to the middle, a drag pulls it along, and the wheel or the buttons under it bring it closer or
/// take it further off. It then stays there until <b>Fit</b>. That, and the ground, are the UI kit's since 0.536.0 (<see cref="KitMap"/>); what is drawn over it is the mail's.</para>
/// <para>Cost: only while the mail is open. A line is <see cref="Steps"/> short strokes; with eight pieces under way and a letter's way shown, some hundred and fifty of them.</para>
/// </summary>
public sealed class MailMap
{
    const int Steps = 14, RunTicks = 420;
    const float EnvelopeSize = 22f;
    /// <summary>The strip under the map, with what the colours mean and the buttons.</summary>
    public const float FootHigh = KitMap.FootHigh;

    static readonly Color Label = new(0.90f, 0.92f, 0.93f), Shade = new(0f, 0f, 0f, 0.72f), Lit = new(1f, 0.90f, 0.62f);

    readonly KitMap map;
    readonly List<Rect> taken = new();
    /// <summary>The tiles the shown way passes, gathered once a draw (Radio 0.538.1): each place was asking every leg, twice a frame.</summary>
    readonly HashSet<PlanetTile> onWay = new();

    public MailMap(float aspect) => map = new KitMap(aspect) { FitTip = "PhobosRadioPost_MapFitTip".Translate().Resolve(), Painted = Note };

    /// <summary>What the seen-in-play notes say of a picture once it is painted.</summary>
    static void Note(KitMapPainted painted)
    {
        if (painted.Slow && Seen.Wants("radio.mail-map-slow")) Seen.Note("radio.mail-map-slow", null, "painted in " + painted.Seconds.ToString("0.0") + " s");
        if (painted.ByHand)
        {
            if (Seen.Wants("radio.mail-map-moved")) Seen.Note("radio.mail-map-moved", null, Words(painted));
        }
        else if (Seen.Wants("radio.mail-map")) Seen.Note("radio.mail-map", null, Words(painted));
    }

    static string Words(KitMapPainted painted) => "painted, " + painted.Tiles.ToString("0") + " tiles from its middle to its edge";

    /// <summary>What the strip under the map says the colours mean, in place of the mail's ways (Radio 0.254.0: the calls window's lines).</summary>
    public System.Action<Rect>? OwnLegend { get; set; }

    public void Free() => map.Free();

    /// <summary>Settles the stretch of the planet it shows.</summary>
    public void Show(IEnumerable<PlanetTile> tiles) => map.Show(tiles);

    /// <summary>The way a letter came, from its postmarks: a satellite's has no place of its own, and joins the places before and after it.</summary>
    public static List<MailMapLeg> LegsOf(IReadOnlyList<MailPostmark> marks)
    {
        var legs = new List<MailMapLeg>();
        PlanetTile from = PlanetTile.Invalid;
        PhobosMailWayDef? over = null;
        foreach (MailPostmark mark in marks)
        {
            if (!mark.tile.Valid)
            {
                over = mark.way ?? over;
                continue;
            }
            if (from.Valid && from != mark.tile)
                legs.Add(new MailMapLeg(from, mark.tile, (over ?? mark.way)?.colour ?? Color.grey, (over ?? mark.way) is { high: true }, Jammed: mark.jammedDb > 0f));
            from = mark.tile;
            over = null;
        }
        return legs;
    }

    /// <summary>The way a piece takes now, from its home to where it goes.</summary>
    public static List<MailMapLeg> LegsOf(SatelliteMailItem item)
    {
        var legs = new List<MailMapLeg>();
        if (item.bySteps && MailRule.GoesUp(item.Stage))
        {
            // Radio 0.188.0: where it has been, the step it is on, and the steps it would take from there.
            legs.AddRange(LegsOf(item.marks));
            foreach (MailStep step in item.step is { } on ? new[] { on }.Concat(item.plan ?? Enumerable.Empty<MailStep>()) : item.plan ?? Enumerable.Empty<MailStep>())
            {
                if (step.from is not { } one || step.to is not { } other || one.Tile == other.Tile) continue;
                int off = (int)(step.begins - Find.TickManager.TicksAbs);
                bool shut = step != item.step && off > SatelliteMail.LookTicks;
                legs.Add(new MailMapLeg(one.Tile, other.Tile, step.way?.colour ?? Color.grey, step.way is { high: true }, shut ? off.ToStringTicksToPeriod(allowSeconds: false, shortForm: true) : null, shut ? MailSteps.OpensText(step) : null));
            }
            if (legs.Count > 0) return legs;
        }
        if ((item.HomeMap?.Parent ?? item.home) is not { } home || item.Far is not { } far) return legs;
        PhobosMailWayDef way = MailRoutes.WayOf(item);
        PlanetTile from = home.Tile;
        foreach ((string _, PlanetTile tile) in MailRoutes.Passed(item))
        {
            if (!tile.Valid || tile == from) continue;
            legs.Add(new MailMapLeg(from, tile, way.colour, way.high));
            from = tile;
        }
        if (from != far.Tile) legs.Add(new MailMapLeg(from, far.Tile, way.colour, way.high));
        return legs;
    }

    /// <summary>How far along its way a piece is, from its home at 0 to where it goes at 1: half-way while it is in a satellite's memory.</summary>
    static float Along(SatelliteMailItem item, int legs)
    {
        if (item.bySteps && MailRule.GoesUp(item.Stage))
        {
            // It stands where it has come to, or along the step it is on.
            float done = LegsOf(item.marks).Count;
            if (item.step is { } step && step.ends > step.begins) done += Mathf.Clamp01((float)((Find.TickManager.TicksAbs - step.begins) / (step.ends - step.begins)));
            return Mathf.Clamp01(done / legs);
        }
        float share = SatelliteMail.LegShare(item);
        bool direct = item.byMicrowave || item.byRadio;
        return item.Stage switch
        {
            MailStage.UpFromHome => direct ? share : share * 0.5f,
            MailStage.DownToTown => 0.5f + share * 0.5f,
            MailStage.Answering => 1f,
            MailStage.UpFromTown => direct ? 1f - share : 1f - share * 0.5f,
            MailStage.DownToHome => 0.5f - share * 0.5f,
            _ => 0f,
        };
    }

    /// <summary>Draws it all, with its strip along the bottom of <paramref name="whole"/>; <paramref name="trail"/> is where somebody who is away was heard from, in order. The place the
    /// player has clicked, or null.</summary>
    public MailMapPlace? Draw(Rect whole, IReadOnlyList<MailMapPlace> places, IReadOnlyList<MailMapWay> ways, WorldObject? chosen, MailMapWay? shown, IReadOnlyList<PlanetTile> trail, string? road)
    {
        MailMapPlace? clicked = null;
        map.Draw(whole, (inside, click) =>
        {
            if (Event.current.type == EventType.Repaint)
            {
                foreach (MailMapWay way in ways)
                    if (way != shown) Line(way, inside, shown == null ? 0.75f : 0.35f);
                if (shown != null) Line(shown, inside, 1f);
                Trail(trail, inside);
            }
            clicked = Places(inside, places, chosen, shown, road, click);
            foreach (MailMapWay way in ways) Opens(way, inside);
            foreach (MailMapWay way in ways)
                if (way != shown) Envelope(way, inside, shown == null ? 1f : 0.6f);
            if (shown != null) Envelope(shown, inside, 1f);
            if (Seen.OnThisFrame && !map.ByHand && OwnLegend == null && Event.current.type == EventType.Repaint) NoteEnds(ways, inside);
            return clicked != null;
        }, foot =>
        {
            if (OwnLegend != null) OwnLegend(foot);
            else Legend(foot, ways, shown);
        });
        return clicked;
    }

    /// <summary>Test row 1827: while the map fits itself, where both ends of all that is under way come out on it, and how many lie outside. An end that is not on the ground has no place on it.</summary>
    void NoteEnds(IReadOnlyList<MailMapWay> ways, Rect inside)
    {
        int ends = 0, outside = 0;
        foreach (MailMapWay way in ways)
        {
            if (way.Item == null || way.Legs.Count == 0) continue;
            foreach (PlanetTile end in new[] { way.Legs[0].From, way.Legs[way.Legs.Count - 1].To })
            {
                if (map.Towards(end, inside) == null) continue;
                ends++;
                if (map.At(end, inside) == null) outside++;
            }
        }
        if (ends > 0 && Seen.WantsResult("radio.mail-map-ends", outside == 0))
            Seen.Result("radio.mail-map-ends", outside == 0, null, null, null, new[] { new KeyValuePair<string, double>("ends", ends), new KeyValuePair<string, double>("outside", outside) });
    }

    // ---- Lines ----

    static Vector2 Bow(Vector2 from, Vector2 to, bool high, float at)
    {
        Vector2 along = to - from;
        float lift = high ? Mathf.Min(64f, 14f + along.magnitude * 0.22f) : along.magnitude * 0.05f;
        Vector2 point = Vector2.Lerp(from, to, at);
        point.y -= 4f * at * (1f - at) * lift;
        return point;
    }

    void Line(MailMapWay way, Rect inside, float strength)
    {
        foreach (MailMapLeg leg in way.Legs)
        {
            if (map.Towards(leg.From, inside) is not { } from || map.Towards(leg.To, inside) is not { } to) continue;
            var colour = new Color(leg.Colour.r, leg.Colour.g, leg.Colour.b, 0.85f * strength * leg.Colour.a);
            float wide = leg.Width > 0f ? leg.Width : leg.Opens == null ? 1.4f : 1.2f;
            Vector2 last = from;
            for (int i = 1; i <= Steps; i++)
            {
                Vector2 next = Bow(from, to, leg.High, i / (float)Steps);
                // In dots while it is shut; Radio 0.311.0 (MA26): broken in its middle where jamming slowed it.
                bool gap = leg.Jammed && i > Steps * 2 / 5 && i <= Steps * 3 / 5;
                if (!gap && !KitMap.Off(last, next, inside) && (leg.Opens == null || i % 2 == 0))
                    Widgets.DrawLine(leg.Opens == null ? last : Vector2.Lerp(last, next, 0.25f), next, colour, wide);
                last = next;
            }
            if (leg.Jammed) JamMark(Bow(from, to, leg.High, 0.5f), strength);
        }
    }

    /// <summary>The jammer's mark where a way was broken by jamming (Radio 0.311.0, MA26): a small red cross.</summary>
    static void JamMark(Vector2 at, float strength)
    {
        const float Arm = 4f;
        var red = new Color(0.95f, 0.30f, 0.25f, strength);
        Widgets.DrawLine(at + new Vector2(-Arm, -Arm), at + new Vector2(Arm, Arm), red, 2f);
        Widgets.DrawLine(at + new Vector2(-Arm, Arm), at + new Vector2(Arm, -Arm), red, 2f);
    }

    /// <summary>Where somebody was heard from, hour by hour: a thin line with a dot at each place.</summary>
    void Trail(IReadOnlyList<PlanetTile> trail, Rect inside)
    {
        Vector2? last = null;
        foreach (PlanetTile tile in trail)
        {
            if (map.Towards(tile, inside) is not { } at) continue;
            if (last is { } from && !KitMap.Off(from, at, inside)) Widgets.DrawLine(from, at, new Color(0.55f, 0.78f, 1f, 0.7f), 1.2f);
            GUI.color = new Color(0.55f, 0.78f, 1f);
            GUI.DrawTexture(new Rect(at.x - 2f, at.y - 2f, 4f, 4f), MailPaper.Disc);
            GUI.color = Color.white;
            last = at;
        }
    }

    /// <summary>On each stretch that is shut now, when it opens.</summary>
    void Opens(MailMapWay way, Rect inside)
    {
        foreach (MailMapLeg leg in way.Legs)
        {
            if (leg.Opens is not { } opens || map.Towards(leg.From, inside) is not { } from || map.Towards(leg.To, inside) is not { } to) continue;
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, leg.Colour))
            {
                Vector2 middle = Bow(from, to, leg.High, 0.5f), size = Text.CalcSize(opens);
                if (!inside.Contains(middle)) continue;
                var box = new Rect(middle.x - size.x / 2f - 3f, middle.y - 8f, size.x + 6f, 16f);
                Widgets.DrawBoxSolid(box, Shade);
                Widgets.Label(box.ExpandedBy(2f), opens);
                if (leg.Tip is { } tip) TooltipHandler.TipRegion(box, tip);
            }
        }
    }

    void Envelope(MailMapWay way, Rect inside, float strength)
    {
        if (way.Legs.Count == 0 || way.Icon is not { } icon) return;
        // One that has come runs its way again, with a moment's rest at home.
        float along = way.Item is { } item ? Along(item, way.Legs.Count) : Mathf.Clamp01(Find.TickManager.TicksGame % RunTicks / (RunTicks * 0.82f));
        float at = along * way.Legs.Count;
        int which = Mathf.Min(way.Legs.Count - 1, (int)at);
        MailMapLeg leg = way.Legs[which];
        if (map.Towards(leg.From, inside) is not { } from || map.Towards(leg.To, inside) is not { } to) return;
        Vector2 point = Bow(from, to, leg.High, at - which);
        // At a place it stands beside the place's own mark, not on it.
        if (along is <= 0.001f or >= 0.999f) point += new Vector2(15f, -13f);
        var box = new Rect(point.x - EnvelopeSize / 2f, point.y - EnvelopeSize / 2f, EnvelopeSize, EnvelopeSize);
        if (!box.Overlaps(inside)) return;
        GUI.color = new Color(leg.Colour.r, leg.Colour.g, leg.Colour.b, strength);
        GUI.DrawTexture(box.ExpandedBy(3f), MailPaper.Disc);
        GUI.color = new Color(0.07f, 0.09f, 0.11f, strength);
        GUI.DrawTexture(box.ExpandedBy(1.5f), MailPaper.Disc);
        GUI.color = new Color(1f, 1f, 1f, strength);
        GUI.DrawTexture(box.ContractedBy(2f), icon, ScaleMode.ScaleToFit);
        GUI.color = Color.white;
        if (way.Tip.Length > 0 && Mouse.IsOver(box)) TooltipHandler.TipRegion(box, way.Tip);
    }

    // ---- Places ----

    MailMapPlace? Places(Rect inside, IReadOnlyList<MailMapPlace> places, WorldObject? chosen, MailMapWay? shown, string? road, Vector2? click)
    {
        MailMapPlace? clicked = null;
        taken.Clear();
        onWay.Clear();
        if (shown != null)
            foreach (MailMapLeg leg in shown.Legs)
            {
                onWay.Add(leg.From);
                onWay.Add(leg.To);
            }
        // The colony's own and what is looked at have their names first; the rest where there is room left.
        for (int turn = 0; turn < 2; turn++)
        {
            foreach (MailMapPlace place in places)
            {
                bool looked = place.Road != null ? place.Road == road : place.Place == chosen;
                bool on = looked || onWay.Contains(place.Tile);
                if (turn == 0 != (place.Ours || on) || map.At(place.Tile, inside) is not { } at) continue;
                // Beside a home or a town on the same spot, not on it.
                if (place.Road != null) at.y -= 9f;
                var box = new Rect(at.x - 11f, at.y - 11f, 22f, 22f);
                bool over = Mouse.IsOver(box);
                if (place.Ours) Home(at, place);
                else if (place.Road != null)
                {
                    MailPaper.Diamond(at, looked || over ? 12f : 10f, new Color(0.03f, 0.04f, 0.05f));
                    MailPaper.Diamond(at, looked || over ? 9f : 7f, place.Colour);
                    GUI.color = Color.white;
                }
                else Town(at, place, on || over);
                if (looked || over)
                {
                    GUI.color = over ? Color.white : Lit;
                    Widgets.DrawBox(box);
                    GUI.color = Color.white;
                }
                Name(at, place.Label, inside, on || over || place.Ours);
                if (over) TooltipHandler.TipRegion(box, place.Tip);
                MouseoverSounds.DoRegion(box);
                if (click is { } point && box.Contains(point)) clicked ??= place;
            }
        }
        return clicked;
    }

    static void Home(Vector2 at, MailMapPlace place)
    {
        if (place.Unread > 0)
        {
            // Something waits to be read there: rings go out from it, as from a mast.
            float share = Find.TickManager.TicksGame % 90 / 90f, size = 12f + share * 30f;
            GUI.color = new Color(Lit.r, Lit.g, Lit.b, (1f - share) * 0.30f);
            GUI.DrawTexture(new Rect(at.x - size / 2f, at.y - size / 2f, size, size), MailPaper.Disc);
        }
        GUI.color = new Color(Lit.r, Lit.g, Lit.b, 0.18f);
        GUI.DrawTexture(new Rect(at.x - 12f, at.y - 12f, 24f, 24f), MailPaper.Disc);
        MailPaper.Diamond(at, 13f, new Color(0.05f, 0.05f, 0.06f));
        MailPaper.Diamond(at, 10f, Lit);
        GUI.color = Color.white;
        if (place.Unread <= 0) return;
        string count = place.Unread > 99 ? "99+" : place.Unread.ToString();
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, Color.black))
        {
            var badge = new Rect(at.x + 5f, at.y + 4f, 8f + count.Length * 7f, 14f);
            Widgets.DrawBoxSolid(badge, PhobosWidgets.Caution);
            Widgets.Label(badge.ExpandedBy(2f), count);
        }
    }

    static void Town(Vector2 at, MailMapPlace place, bool large)
    {
        float size = large ? 12f : 9f;
        GUI.color = new Color(0.03f, 0.04f, 0.05f);
        GUI.DrawTexture(new Rect(at.x - size / 2f - 1.5f, at.y - size / 2f - 1.5f, size + 3f, size + 3f), MailPaper.Disc);
        GUI.color = place.Colour;
        GUI.DrawTexture(new Rect(at.x - size / 2f, at.y - size / 2f, size, size), MailPaper.Disc);
        GUI.color = Color.white;
    }

    void Name(Vector2 at, string name, Rect inside, bool always)
    {
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, always ? Label : new Color(Label.r, Label.g, Label.b, 0.7f)))
        {
            Vector2 size = Text.CalcSize(name);
            var box = new Rect(at.x + 12f, at.y - size.y / 2f, size.x + 4f, size.y);
            if (box.xMax > inside.xMax - 2f) box.x = at.x - 14f - box.width;
            if (!always && taken.Any(other => other.Overlaps(box))) return;
            taken.Add(box);
            Widgets.DrawBoxSolid(box.ExpandedBy(1f, -2f), new Color(0f, 0f, 0f, always ? 0.5f : 0.28f));
            Widgets.Label(new Rect(box.x + 2f, box.y, box.width + 4f, box.height), name);
        }
    }

    // ---- Under it: what the colours mean ----

    static void Legend(Rect foot, IReadOnlyList<MailMapWay> ways, MailMapWay? shown)
    {
        float x = foot.x + 8f, y = foot.y + 4f;
        foreach (PhobosMailWayDef way in DefDatabase<PhobosMailWayDef>.AllDefsListForReading)
        {
            bool used = ways.Any(each => each.Legs.Any(leg => leg.Colour == way.colour)) || shown != null && shown.Legs.Any(leg => leg.Colour == way.colour);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, used ? Color.white : new Color(1f, 1f, 1f, 0.45f)))
            {
                string word = way.LabelCap;
                float wide = Text.CalcSize(word).x;
                Widgets.DrawBoxSolid(new Rect(x, y + 7f, 16f, 3f), used ? way.colour : new Color(way.colour.r, way.colour.g, way.colour.b, 0.5f));
                Widgets.Label(new Rect(x + 20f, y - 2f, wide + 6f, 20f), word);
                x += wide + 34f;
            }
        }
    }
}
