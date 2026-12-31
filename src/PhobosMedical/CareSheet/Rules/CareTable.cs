using System;
using System.Collections.Generic;

namespace Phobos.Medical.Care.Rules;

/// <summary>A care group of the player's own (SV162): its number, which people's bodies keep and which is never used again, its name, and the answers set for it.</summary>
public sealed partial class CareGroup
{
    public int Number;
    public string Name = "";
    /// <summary>By order. An order that is not here goes by each person's own standing.</summary>
    public Dictionary<string, int> Answers = new();

    public CareGroup() { }

    public CareGroup(int number, string name)
    {
        Number = number;
        Name = name;
    }

    public CareGroup Copy() => new(Number, Name) { Answers = new Dictionary<string, int>(Answers) };
}

/// <summary>
/// The care sheet's table (SV160, SV162 and SV165; docs/development/medical/care-sheet.md): an answer for each standing and order, and the player's own groups, the first
/// served first. Until the first change it holds nothing and the settings answer; then every cell is copied from them once. It knows nothing of RimWorld.
/// </summary>
public sealed class CareTable
{
    /// <summary>This colony keeps answers of its own.</summary>
    public bool Own;
    public Dictionary<string, int> Cells = new();
    public List<CareGroup> Groups = new();
    public int NextNumber = 1;

    static string Key(string standing, string order) => standing + "/" + order;

    /// <summary>What a standing's cell says: what is set here, else <paramref name="start"/>, the settings' answer. An order newer than the copy has no cell and so goes by the settings.</summary>
    public int CellOf(string standing, string order, int answers, int start)
    {
        if (!Own || !Cells.TryGetValue(Key(standing, order), out int saved)) return start;
        int known = CareAnswerRule.Known(saved, answers);
        return known == CareAnswerRule.Unset ? start : known;
    }

    /// <summary>What a group's own cell says, or <see cref="CareAnswerRule.Unset"/>.</summary>
    public static int CellOf(CareGroup? group, string order, int answers) =>
        group != null && group.Answers.TryGetValue(order, out int saved) ? CareAnswerRule.Known(saved, answers) : CareAnswerRule.Unset;

    /// <summary>Copies every cell from the settings, once: from here on this colony keeps its own.</summary>
    public void Keep(IReadOnlyList<string> standings, IReadOnlyList<string> orders, Func<string, string, int> start)
    {
        if (Own) return;
        for (int s = 0; s < standings.Count; s++)
        {
            for (int o = 0; o < orders.Count; o++) Cells[Key(standings[s], orders[o])] = start(standings[s], orders[o]);
        }
        Own = true;
    }

    public void Set(string standing, string order, int answer) => Cells[Key(standing, order)] = answer;

    public static void Set(CareGroup group, string order, int answer)
    {
        if (answer == CareAnswerRule.Unset) group.Answers.Remove(order);
        else group.Answers[order] = answer;
    }

    public CareGroup? Group(int number)
    {
        for (int i = 0; i < Groups.Count; i++)
        {
            if (Groups[i].Number == number) return Groups[i];
        }
        return null;
    }

    /// <summary>A group's place in the order people are served in, from 0. Behind them all come the standings.</summary>
    public int PlaceOf(CareGroup group) => Groups.IndexOf(group);

    /// <summary>A new group, served first.</summary>
    public CareGroup Add(string name)
    {
        var group = new CareGroup(NextNumber++, name);
        Groups.Insert(0, group);
        return group;
    }

    /// <summary>Moves a group one place sooner (-1) or later (1). False at the end of the row.</summary>
    public bool Move(CareGroup group, int by)
    {
        int from = Groups.IndexOf(group), to = from + by;
        if (from < 0 || to < 0 || to >= Groups.Count) return false;
        Groups.RemoveAt(from);
        Groups.Insert(to, group);
        return true;
    }

    public CareTable Copy()
    {
        var copy = new CareTable { Own = Own, Cells = new Dictionary<string, int>(Cells), NextNumber = NextNumber };
        for (int i = 0; i < Groups.Count; i++) copy.Groups.Add(Groups[i].Copy());
        return copy;
    }

    /// <summary>Takes back a change. A number once given is not given again, or somebody away with it would wake in another group.</summary>
    public void PutBack(CareTable older)
    {
        Own = older.Own;
        Cells = new Dictionary<string, int>(older.Cells);
        Groups = older.Copy().Groups;
        if (older.NextNumber > NextNumber) NextNumber = older.NextNumber;
    }
}
