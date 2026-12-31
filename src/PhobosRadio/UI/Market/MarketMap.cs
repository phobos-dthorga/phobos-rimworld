using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The map of markets (the owner's word of 1 Jan 2027: "a Map of Markets would be right at home as an alternative overlay, too! Give a real feel to how the world breathes and
/// lives"): the land at night, every town a light as bright as its fortunes, the parties and ships the colony knows of moving between them by the game's own clock, the chosen
/// town's trade as lines to its partners, and a ring spreading from each place in the news. Nothing on it is made up: a light is a town's price and verdict, a line its trade.
/// <para>Cost: only while shown. A soft dot or two for each town in view; what travels is gathered anew twice a second.</para>
/// </summary>
public sealed class MarketMap
{
    const int FirstTowns = 24, MostPartners = 8;
    static readonly Color Night = new(0.02f, 0.03f, 0.10f, 0.62f), Road = new(1f, 0.93f, 0.70f), Sea = new(0.55f, 0.85f, 1f), Route = new(0.95f, 0.78f, 0.35f, 0.55f), Home = new(0.62f, 0.90f, 1f);

    readonly KitMap map = new(1.5f);
    readonly List<WorldObject_PhobosRoadTraveller> moving = new();
    float movingAt = -1f;
    bool shown;

    public MarketMap() => map.FitTip = "PhobosMarket_MapFitTip".Translate().Resolve();

    public void Free() => map.Free();

    /// <summary>Draws it. The key of the town clicked, or null.</summary>
    public string? Draw(Rect rect, IReadOnlyList<MarketLine> lines, string? chosen, IReadOnlyList<KitKeyEntry> key)
    {
        if (!shown)
        {
            shown = true;
            IEnumerable<PlanetTile> near = lines.Where(static each => each.Tile.Valid && !float.IsInfinity(each.Away)).OrderBy(static each => each.Away).Take(FirstTowns).Select(static each => each.Tile);
            map.Show(Find.Maps.Where(static each => each.IsPlayerHome).Select(static each => each.Tile).Concat(near));
        }
        string? picked = null;
        map.Draw(rect, (inside, click) =>
        {
            picked = Over(inside, click, lines, chosen);
            return picked != null;
        }, foot => KitKey.Line(new Rect(foot.x + 6f, foot.y + 5f, foot.width - 190f, KitKey.LineHeight), key));
        if (Seen.Wants("radio.market-map", null)) Seen.Note("radio.market-map", null, lines.Count.ToString());
        return picked;
    }

    string? Over(Rect inside, Vector2? click, IReadOnlyList<MarketLine> lines, string? chosen)
    {
        bool repaint = Event.current.type == EventType.Repaint;
        if (!repaint && click == null) return null;
        float clock = MarketHall.Clock;
        if (repaint) Widgets.DrawBoxSolid(inside, Night);
        MarketLine? pick = lines.FirstOrDefault(each => each.Key == chosen);
        if (repaint && pick is { Tile.Valid: true }) Partners(inside, pick, clock);
        if (repaint) News(inside, clock);
        string? clicked = null;
        float nearest = 20f;
        MarketLine? hovered = null;
        float over = 16f;
        foreach (MarketLine line in lines)
        {
            if (!line.Tile.Valid || map.At(line.Tile, inside) is not { } at || !inside.Contains(at)) continue;
            // A town in good times burns bright and steady; one in hard times is dim and flickers slowly.
            float beat = line.Key.GetHashCode() % 628 / 100f, breath = line.Verdict == EconomyVerdict.Recession ? 0.55f + 0.25f * Mathf.Sin(clock * 0.9f + beat) : 0.88f + 0.12f * Mathf.Sin(clock * 2.1f + beat);
            float size = line.Price == null ? 7f : line.Verdict switch { EconomyVerdict.Boom => 22f, EconomyVerdict.Recession => 11f, _ => 15f };
            Color colour = line.Price == null ? new Color(0.6f, 0.62f, 0.68f) : MarketWords.ColourOf(line.Change);
            if (repaint)
            {
                Dot(at, size * 2.4f, new Color(colour.r, colour.g, colour.b, 0.20f * breath));
                Dot(at, size, new Color(colour.r, colour.g, colour.b, breath));
                Dot(at, size * 0.45f, new Color(1f, 1f, 0.95f, breath));
                if (line.Held > 0) Ring(at, size / 2f + 5f, line.Frozen ? KitColours.Planned : MarketHall.Brass);
                if (line.Key == chosen) Ring(at, size / 2f + 9f + Mathf.Sin(clock * 3f), Color.white);
                if ((Event.current.mousePosition - at).magnitude is var far && far < over) (over, hovered) = (far, line);
                if (line.Price != null && line.Key != chosen && (line.Held > 0 || MarketWords.Way(line.Change) != 0 && System.Math.Abs(line.Change) >= 0.1)) Label(at + new Vector2(size / 2f + 3f, 0f), MarketWords.Move(line.Change), colour, inside);
            }
            if (click is { } point && (point - at).magnitude is var off && off < nearest) (nearest, clicked) = (off, line.Key);
        }
        if (repaint)
        {
            Moving(inside);
            foreach (Map home in Find.Maps)
                if (home.IsPlayerHome && map.At(home.Tile, inside) is { } at)
                {
                    Dot(at, 26f, new Color(Home.r, Home.g, Home.b, 0.25f));
                    Dot(at, 11f, Home);
                    Label(at + new Vector2(9f, 0f), home.Parent.LabelCap, Home, inside);
                }
            if (pick != null && map.At(pick.Tile, inside) is { } on && pick != hovered) Card(on, pick, inside);
            if (hovered != null && map.At(hovered.Tile, inside) is { } under) Card(under, hovered, inside);
        }
        return clicked;
    }

    /// <summary>The chosen town's trade: a line to each of its largest partners, as wide as the silver, with a light running along it.</summary>
    void Partners(Rect inside, MarketLine pick, float clock)
    {
        if (Market.Row(pick.Key)?.Town is not { } town || !LivingEconomy.Known(town) || LivingEconomy.Of(town) is not { partners.Count: > 0 } place) return;
        double most = place.partners.Values.Max();
        List<(Settlement Town, double Silver)> partners = place.partners.OrderByDescending(static each => each.Value).Take(MostPartners)
            .Select(each => (Find.WorldObjects.Settlements.FirstOrDefault(other => other.ID == each.Key), each.Value)).Where(static each => each.Item1 != null).Select(static each => (each.Item1!, each.Value)).ToList();
        map.Lines(partners.Select(each => KitGlobeLine.Arc(town.Tile, each.Town.Tile, place.seaPartners.Contains(each.Town.ID) ? new Color(Sea.r, Sea.g, Sea.b, 0.5f) : Route, 0.12f + 0.35f * (float)(each.Silver / System.Math.Max(1.0, most)))), inside);
        foreach ((Settlement other, double _) in partners)
        {
            if (map.Towards(town.Tile, inside) is not { } a || map.Towards(other.Tile, inside) is not { } b) continue;
            float along = Mathf.Repeat(clock * 0.22f + other.ID % 97 / 97f, 1f);
            Dot(Vector2.Lerp(b, a, along), 6f, new Color(1f, 0.92f, 0.65f, 0.9f * Mathf.Sin(along * Mathf.PI)));
        }
    }

    /// <summary>A ring spreads from each place in this week's public news, for as long as it is news.</summary>
    void News(Rect inside, float clock)
    {
        if (Market.Store is not { } store) return;
        foreach (MarketNews news in store.News)
        {
            if (Market.Row(news.Key) is not { Town: { } town } || map.At(town.Tile, inside) is not { } at) continue;
            for (int i = 0; i < 2; i++)
            {
                float grown = Mathf.Repeat(clock * 0.35f + i * 0.5f, 1f);
                Ring(at, 8f + 46f * grown, new Color(MarketWords.Down.r, MarketWords.Down.g, MarketWords.Down.b, 0.8f * (1f - grown)));
            }
        }
    }

    /// <summary>The parties and ships the colony has found out about, where they are now.</summary>
    void Moving(Rect inside)
    {
        if (Time.realtimeSinceStartup - movingAt > 0.5f || Time.realtimeSinceStartup < movingAt)
        {
            movingAt = Time.realtimeSinceStartup;
            moving.Clear();
            foreach (WorldObject each in Find.WorldObjects.AllWorldObjects)
                if (each is WorldObject_PhobosRoadTraveller { Shown: true } party) moving.Add(party);
        }
        foreach (WorldObject_PhobosRoadTraveller party in moving)
        {
            if (party.Destroyed || map.Towards(party.DrawPos, inside) is not { } at || !inside.Contains(at)) continue;
            Color colour = party is WorldObject_PhobosShip ? Sea : Road;
            Dot(at, 14f, new Color(colour.r, colour.g, colour.b, 0.3f));
            GUI.color = colour;
            GUI.DrawTexture(new Rect(at.x - 7f, at.y - 7f, 14f, 14f), party.ExpandingIcon);
            GUI.color = Color.white;
            var near = new Rect(at.x - 9f, at.y - 9f, 18f, 18f);
            if (Mouse.IsOver(near)) TooltipHandler.TipRegion(near, "PhobosMarket_MapParty".Translate(party.fromName.Named("FROM"), party.toName.Named("TO"), party.TicksLeft.ToStringTicksToPeriod(allowSeconds: false).Named("TIME")).Resolve());
        }
    }

    static void Dot(Vector2 at, float size, Color colour)
    {
        GUI.color = colour;
        GUI.DrawTexture(new Rect(at.x - size / 2f, at.y - size / 2f, size, size), KitGlobe.SoftDot);
        GUI.color = Color.white;
    }

    static void Ring(Vector2 at, float radius, Color colour)
    {
        const int Pieces = 28;
        Vector2 last = at + new Vector2(radius, 0f);
        for (int i = 1; i <= Pieces; i++)
        {
            float angle = i * 2f * Mathf.PI / Pieces;
            Vector2 next = at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            Widgets.DrawLine(last, next, colour, 1.5f);
            last = next;
        }
    }

    static void Label(Vector2 at, string text, Color colour, Rect inside)
    {
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft))
        {
            float wide = Text.CalcSize(text).x + 6f;
            var box = new Rect(Mathf.Min(at.x, inside.xMax - wide), at.y - 9f, wide, 18f);
            Widgets.DrawBoxSolid(box, new Color(0f, 0f, 0f, 0.55f));
            GUI.color = colour;
            Widgets.Label(new Rect(box.x + 3f, box.y, wide, 18f), text);
            GUI.color = Color.white;
        }
    }

    static void Card(Vector2 at, MarketLine line, Rect inside)
    {
        string text = line.Name + "\n" + "PhobosMarket_MapCard".Translate(MarketWords.Price(line.Price).Named("PRICE"), MarketWords.Move(line.Change).Named("MOVE"), line.Heard.Named("HEARD")).Resolve();
        if (line.Why.Length > 0 && line.Cause != EconomyCause.None) text += "\n" + line.Why.CapitalizeFirst();
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
        {
            Vector2 size = Text.CalcSize(text);
            var box = new Rect(Mathf.Clamp(at.x + 16f, 4f, inside.xMax - size.x - 18f), Mathf.Clamp(at.y - size.y - 16f, 4f, inside.yMax - size.y - 12f), size.x + 14f, size.y + 8f);
            Widgets.DrawBoxSolid(box, new Color(0.05f, 0.04f, 0.03f, 0.93f));
            MarketHall.Frame(box);
            Widgets.Label(new Rect(box.x + 7f, box.y + 4f, size.x + 4f, size.y + 2f), text);
        }
    }
}
