using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Health;
using Phobos.Medical.Care.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Medical.Care.Rules
{
    /// <summary>What a save and the game's naming window ask of a group; the sums are in the rule file beside it.</summary>
    public sealed partial class CareGroup : IExposable, IRenameable
    {
        public string RenamableLabel
        {
            get => Name;
            set => Name = value;
        }

        public string BaseLabel => Name;
        public string InspectLabel => Name;

        public void ExposeData()
        {
            Scribe_Values.Look(ref Number, "PhobosCare_Number");
            Scribe_Values.Look(ref Name, "PhobosCare_Name", "");
            Scribe_Collections.Look(ref Answers, "PhobosCare_Answers", LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                Name ??= "";
                Answers ??= new Dictionary<string, int>();
            }
        }
    }
}

namespace Phobos.Medical.Care
{
    /// <summary>
    /// The colony's care sheet as it is saved (SV165), and the only place that changes it: each change ends the rests between the doctors' looks, so it acts at the next
    /// one, and can be taken back once. Until the first change nothing is written and the settings rule. Who is in which group is saved on the person.
    /// </summary>
    public sealed class GameComponent_PhobosCareSheet : GameComponent
    {
        static GameComponent_PhobosCareSheet? current;
        static readonly string[] Standings = Enum.GetNames(typeof(CareStanding));

        [Unsaved] readonly Game game;
        CareTable table = new();
        // Taking a change back is for the sitting it was made in, so it is not saved.
        [Unsaved] CareUndo? undo;

        public GameComponent_PhobosCareSheet(Game game)
        {
            this.game = game;
            current = this;
        }

        public static GameComponent_PhobosCareSheet? Current => current != null && current.game == Verse.Current.Game ? current : null;

        public CareTable Table => table;

        /// <summary>Goes up with every change, for a screen that keeps what it drew.</summary>
        public int Revision { get; private set; }

        /// <summary>What the last change was, while it can be taken back.</summary>
        public string? UndoLabel => undo?.What;

        /// <summary>The state before a change: the table whole, and the group of each person it moved.</summary>
        sealed record CareUndo(string What, CareTable Before, List<(Pawn Person, int? Group)> People);

        public override void GameComponentOnGUI()
        {
            if (Event.current.type != EventType.KeyDown || !CareDefOf.PhobosCare_Open.KeyDownEvent) return;
            Event.current.Use();
            Window_PhobosCare.Toggle("key");
        }

        void Begin(string what, IReadOnlyList<Pawn>? people = null)
        {
            undo = new CareUndo(what, table.Copy(), people?.Select(p => (p, GroupNumber(p))).ToList() ?? new List<(Pawn, int?)>());
            IReadOnlyList<PhobosCareOrderDef> orders = CareSheet.Orders;
            table.Keep(Standings, orders.Select(o => o.defName).ToList(),
                (standing, order) => DefDatabase<PhobosCareOrderDef>.GetNamed(order).Worker.StartFor((CareStanding)Enum.Parse(typeof(CareStanding), standing)));
        }

        void Changed(PhobosCareOrderDef? only = null)
        {
            Revision++;
            List<Map> maps = Find.Maps;
            IReadOnlyList<PhobosCareOrderDef> orders = CareSheet.Orders;
            for (int m = 0; m < maps.Count; m++)
            {
                for (int i = 0; i < orders.Count; i++)
                {
                    if (only == null || orders[i] == only) orders[i].Worker.Changed(maps[m]);
                }
            }
        }

        static int? GroupNumber(Pawn pawn) => pawn.TryGetComp<CompPhobosPatient>()?.SavedChoice(CareSheet.GroupKey);

        static void Put(Pawn pawn, int? group) => pawn.TryGetComp<CompPhobosPatient>()?.SetChoice(CareSheet.GroupKey, group);

        public void SetCell(CareStanding standing, PhobosCareOrderDef order, int answer, string what)
        {
            if (CareSheet.CellOf(standing, order) == answer) return;
            Begin(what);
            table.Set(standing.ToString(), order.defName, answer);
            Changed(order);
            Noted(order, "standing", CareSheet.CellOf(standing, order) == answer);
        }

        /// <summary>Sets a group's answer; <see cref="CareAnswerRule.Unset"/> sends its people back to their standing's.</summary>
        public void SetCell(CareGroup group, PhobosCareOrderDef order, int answer, string what)
        {
            if (CareSheet.CellOf(group, order) == answer) return;
            Begin(what);
            CareTable.Set(group, order.defName, answer);
            Changed(order);
            Noted(order, "group", CareSheet.CellOf(group, order) == answer);
        }

        static void Noted(PhobosCareOrderDef order, string variant, bool held)
        {
            if (Seen.WantsResult("medical.care-cell", held, null, variant)) Seen.Result("medical.care-cell", held, null, order.defName, variant);
        }

        public CareGroup NewGroup(string name, IReadOnlyList<Pawn> people, string what)
        {
            Begin(what, people);
            CareGroup group = table.Add(name);
            for (int i = 0; i < people.Count; i++) Put(people[i], group.Number);
            Changed();
            if (Seen.On)
            {
                // Read back from the people, never from the list just given.
                int inIt = people.Count(p => CareSheet.PutIn(p) == group);
                bool held = inIt == people.Count && table.PlaceOf(group) == 0;
                if (Seen.WantsResult("medical.care-group", held)) Seen.Result("medical.care-group", held, null, name, "made",
                    new[] { new KeyValuePair<string, double>("people", inIt), new KeyValuePair<string, double>("groups", table.Groups.Count) });
            }
            return group;
        }

        /// <summary>Of the people listed, those chosen are in the group and the others are not. Nobody else is touched.</summary>
        public void SetPeople(CareGroup group, IReadOnlyList<Pawn> listed, ICollection<Pawn> chosen, string what)
        {
            Begin(what, listed);
            for (int i = 0; i < listed.Count; i++)
            {
                if (chosen.Contains(listed[i])) Put(listed[i], group.Number);
                else if (GroupNumber(listed[i]) == group.Number) Put(listed[i], null);
            }
            Changed();
        }

        /// <summary>A group has a new name, given in the game's own naming window.</summary>
        public void Renamed() => Revision++;

        public void Move(CareGroup group, int by, string what)
        {
            int at = table.PlaceOf(group);
            if (at + by < 0 || at + by >= table.Groups.Count) return;
            Begin(what);
            table.Move(group, by);
            Changed();
        }

        /// <summary>The people keep its number, which nobody is given again, so they go by their standing; taking it back brings them all in again.</summary>
        public void Remove(CareGroup group, string what)
        {
            Begin(what);
            table.Groups.Remove(group);
            Changed();
        }

        public void Undo()
        {
            if (undo is not { } last) return;
            undo = null;
            table.PutBack(last.Before);
            for (int i = 0; i < last.People.Count; i++) Put(last.People[i].Person, last.People[i].Group);
            Changed();
            if (Seen.Wants("medical.care-undo")) Seen.Note("medical.care-undo", null, last.What);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            // Nothing is written until this colony has a sheet of its own.
            if (Scribe.mode == LoadSaveMode.Saving && !table.Own) return;
            Scribe_Values.Look(ref table.Own, "PhobosCare_Own");
            Scribe_Values.Look(ref table.NextNumber, "PhobosCare_NextNumber", 1);
            Scribe_Collections.Look(ref table.Cells, "PhobosCare_Cells", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref table.Groups, "PhobosCare_Groups", LookMode.Deep);
            if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
            table.Cells ??= new Dictionary<string, int>();
            table.Groups ??= new List<CareGroup>();
            table.Groups.RemoveAll(group => group == null);
            // Never a number twice, whatever a save edited by hand holds.
            for (int i = 0; i < table.Groups.Count; i++) table.NextNumber = Math.Max(table.NextNumber, table.Groups[i].Number + 1);
        }
    }
}
