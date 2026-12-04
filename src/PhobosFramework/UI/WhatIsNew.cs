using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Interface;

/// <summary>
/// A small dot on each row that says something else than when the player last looked (Framework 0.461.0; docs/development/history-views.md, HV6; the owner's card of 5 Dec 2026, "Yes, a small mark"), with
/// what it said before in a tooltip. It goes by itself once they have looked. Whoever draws a row calls <see cref="Mark"/> beside it and needs to know nothing else.
/// <para>Cost: one look-up for each marked row of a window that is open; with the setting off, nothing.</para>
/// </summary>
public static class WhatIsNew
{
    static readonly Color Dot = new(1f, 0.78f, 0.25f);

    /// <summary>The dot's width; a row that has room for it at its left edge needs no more.</summary>
    public const float Size = 8f;

    /// <param name="at">The middle of the dot.</param>
    /// <param name="row">Where the tooltip shows, if what was said before should be told there.</param>
    /// <param name="view">The window or tab, and what it is open for: "town:123".</param>
    /// <param name="key">The row in it. Never a text the player reads: those change with the language.</param>
    /// <param name="says">What the row says now, as the player reads it.</param>
    public static void Mark(Vector2 at, Rect row, string view, string key, string says)
    {
        if (!FrameworkMod.Settings.markWhatIsNew || RememberedPart.Of<GameComponent_PhobosWhatIsNew>(Current.Game) is not { } kept) return;
        if (kept.Of(view).Changed(key, says, Time.realtimeSinceStartupAsDouble) is not { } before) return;
        GUI.color = Dot;
        GUI.DrawTexture(new Rect(at.x - Size / 2f, at.y - Size / 2f, Size, Size), Face);
        GUI.color = Color.white;
        if (Mouse.IsOver(row))
            TooltipHandler.TipRegion(row, before.Length == 0 ? "PhobosNew_Added".Translate() : "PhobosNew_Before".Translate(before.Named("BEFORE")));
        if (Seen.Wants("ui.what-is-new", null, view.Split(':')[0])) Seen.Note("ui.what-is-new", null, key + ": " + says, view.Split(':')[0]);
    }

    static Texture2D? face;

    /// <summary>A round dot, drawn once.</summary>
    static Texture2D Face
    {
        get
        {
            if (face != null) return face;
            const int size = 16;
            face = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, name = "PhobosNewDot" };
            var pixels = new Color32[size * size];
            float centre = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(centre - Mathf.Sqrt((x - centre) * (x - centre) + (y - centre) * (y - centre))));
            face.SetPixels32(pixels);
            face.Apply(false, true);
            return face;
        }
    }
}

/// <summary>What each window and tab said when last looked at. Saved, so a dot waits over a load.</summary>
public sealed class GameComponent_PhobosWhatIsNew : GameComponent
{
    /// <summary>The most windows and tabs remembered, and rows of one (authored): the longest not looked at are forgotten first.</summary>
    const int MostViews = 200, MostRows = 60;

    readonly Dictionary<string, LookedAt> views = new();

    public GameComponent_PhobosWhatIsNew(Game game) { }

    internal LookedAt Of(string view)
    {
        if (views.TryGetValue(view, out LookedAt? looked)) return looked;
        if (views.Count >= MostViews) views.Remove(views.MinBy(static each => each.Value.LastDrawn).Key);
        return views[view] = new LookedAt();
    }

    /// <summary>For a test: every row said something else before.</summary>
    public void Forget() => views.Clear();

    public override void ExposeData()
    {
        List<SavedView>? saved = Scribe.mode != LoadSaveMode.Saving ? null
            : views.Where(static each => each.Value.Said.Count > 0).Select(static each => new SavedView(each.Key, each.Value.Said.Take(MostRows))).ToList();
        Scribe_Collections.Look(ref saved, "PhobosWhatIsNew", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.LoadingVars || saved == null) return;
        views.Clear();
        foreach (SavedView each in saved)
            if (each?.view is { Length: > 0 } view) views[view] = new LookedAt(each.Rows());
    }

    sealed class SavedView : IExposable
    {
        public string view = "";
        List<string> rows = new(), says = new();

        public SavedView() { }

        public SavedView(string view, IEnumerable<KeyValuePair<string, string>> said)
        {
            this.view = view;
            foreach (KeyValuePair<string, string> row in said)
            {
                rows.Add(row.Key);
                says.Add(row.Value);
            }
        }

        public IEnumerable<KeyValuePair<string, string>> Rows()
        {
            for (int i = 0; i < System.Math.Min(rows.Count, says.Count); i++) yield return new KeyValuePair<string, string>(rows[i], says[i]);
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref view!, "view", "");
            Scribe_Collections.Look(ref rows!, "rows", LookMode.Value);
            Scribe_Collections.Look(ref says!, "says", LookMode.Value);
            rows ??= new List<string>();
            says ??= new List<string>();
        }
    }
}
