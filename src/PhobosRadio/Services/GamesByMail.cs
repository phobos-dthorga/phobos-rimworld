using System.Collections.Generic;
using System.Globalization;
using Phobos.Framework.Correspondence;
using Phobos.Framework.Identity;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A game by mail (Radio 0.302.0; docs/development/radio-mail-answers.md, MA45): two who write to each other, one of ours and a far friend or two of ours at different homes, play
/// a board game by letter, each letter carrying the reader's last move and the writer's answer. Each letter of moves is a little recreation for whoever reads it, and brings the two a little closer; the letter says where the game stands. After
/// <see cref="GameByMailRule.Moves"/> moves, about a season, whoever is ahead has won. Started by a reply on a friend's letter. Kept as facts on the correspondence: nothing new
/// is saved.
/// <para>Cost: nothing until a letter of a game comes; then one move worked out and a line added to it.</para>
/// </summary>
public static class GamesByMail
{
    /// <summary>The recreation a move gives whoever reads it, and the share of a letter's closeness it adds (authored).</summary>
    public const float JoyAMove = 0.06f, CloserShare = 0.5f;
    /// <summary>The thought at the end: won, lost, drawn.</summary>
    const int StageWon = 0, StageLost = 1, StageDrawn = 2;

    const string FactStanding = "game", FactMoves = "gameMoves", FactFirst = "gameFirst";

    /// <summary>Whether the two have a game under way.</summary>
    public static bool Playing(PhobosCorrespondence pair) => pair.Fact(FactStanding).Length > 0;

    /// <summary>How many moves have been made, and where it stands.</summary>
    public static (int Moves, int Standing) Board(PhobosCorrespondence pair) => (Int(pair.Fact(FactMoves)), Int(pair.Fact(FactStanding)));

    static int Int(string text) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : 0;

    static string Text(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Why a game cannot start, or null.</summary>
    public static string? StartRefusal(PhobosCorrespondence pair) =>
        Playing(pair) ? "PhobosRadioGame_AlreadyPlaying".Translate((pair.other?.LabelShort ?? pair.otherName).Named("WHO")).Resolve()
        : pair.ours is not { Dead: false } ? "PhobosRadioGame_NobodyToPlay".Translate().Resolve() : null;

    /// <summary>Ours sends the first move with the next letter: the game is on, ours the first side.</summary>
    public static void Start(PhobosCorrespondence pair, PhobosMessage letter)
    {
        if (StartRefusal(pair) != null) return;
        pair.SetFact(FactStanding, Text(0));
        pair.SetFact(FactMoves, Text(0));
        pair.SetFact(FactFirst, Text(pair.OursPerson));
        MailAnswers.MarkDone(letter, "game");
        if (Seen.Wants("radio.mail-game", pair.ours, "start")) Seen.Note("radio.mail-game", pair.ours, "with " + pair.otherName, "start");
    }

    /// <summary>A letter of theirs has come with a move: worked out, said on the letter, enjoyed by whoever reads it here; at the last move, the game ends.</summary>
    internal static void Move(PhobosCorrespondence pair, PhobosMessage letter, bool fromOurs, Map home)
    {
        if (!Playing(pair) || pair.ours is not { } ours) return;
        (int moves, int standing) = Board(pair);
        // A letter carries two moves: the reader's, sent with their last letter, and the writer's answer to it.
        Pawn? writer = fromOurs ? ours : pair.other, other = fromOurs ? pair.other : ours;
        bool writerFirst = writer != null && (fromOurs ? pair.OursPerson : pair.OtherPerson) == Int(pair.Fact(FactFirst));
        standing = GameByMailRule.Step(standing, !writerFirst, Level(other), Level(writer), Rand.Value);
        standing = GameByMailRule.Step(standing, writerFirst, Level(writer), Level(other), Rand.Value);
        moves += 2;
        pair.SetFact(FactStanding, Text(standing));
        pair.SetFact(FactMoves, Text(moves));
        Correspondences.Closer(pair, (pair.def?.trustEachTime ?? 0f) * CloserShare);
        Pawn? reader = other is { Spawned: true } && other.Map == home ? other : ours.Map == home ? ours : null;
        reader?.needs?.joy?.GainJoy(JoyAMove, GamesDefOf.Gaming_Cerebral);
        string where = StandingWords(standing, Name(pair, first: true), Name(pair, first: false));
        letter.words += "\n\n" + "PhobosRadioGame_Move".Translate(moves.Named("MOVE"), GameByMailRule.Moves.Named("MOVES"), where.Named("BOARD")).Resolve();
        if (Seen.Wants("radio.mail-game", ours, "move"))
            Seen.Note("radio.mail-game", ours, "move " + moves + ", standing " + standing, "move", new[] { new KeyValuePair<string, double>("moves", moves) });
        if (GameByMailRule.Over(moves)) End(pair, letter, standing, home);
    }

    static int Level(Pawn? pawn) => pawn?.skills?.GetSkill(SkillDefOf.Intellectual) is { TotallyDisabled: false } skill ? skill.Level : 5;

    static string Name(PhobosCorrespondence pair, bool first)
    {
        bool oursFirst = pair.OursPerson == Int(pair.Fact(FactFirst));
        return first == oursFirst ? pair.ours?.LabelShort ?? "?" : pair.other?.LabelShort ?? pair.otherName;
    }

    /// <summary>Where the game stands, in words: level, or who is ahead and by how much.</summary>
    static string StandingWords(int standing, string first, string second)
    {
        string leader = standing > 0 ? first : second;
        return System.Math.Abs(standing) switch
        {
            0 => "PhobosRadioGame_Level".Translate().Resolve(),
            1 => "PhobosRadioGame_AheadLittle".Translate(leader.Named("WHO")).Resolve(),
            <= 3 => "PhobosRadioGame_Ahead".Translate(leader.Named("WHO")).Resolve(),
            _ => "PhobosRadioGame_AheadFar".Translate(leader.Named("WHO")).Resolve(),
        };
    }

    /// <summary>The last move: who won, felt by those of ours who played, under the letter; the game is put away.</summary>
    static void End(PhobosCorrespondence pair, PhobosMessage letter, int standing, Map home)
    {
        int outcome = GameByMailRule.Outcome(standing);
        int firstId = Int(pair.Fact(FactFirst));
        ThoughtDef thought = GamesDefOf.PhobosRadio_GameByMail;
        foreach ((Pawn? player, int person) in new[] { (pair.ours, pair.OursPerson), (pair.BothOurs ? pair.other : null, pair.OtherPerson) })
        {
            if (player is not { Dead: false } || player.needs?.mood == null) continue;
            int mine = person == firstId ? outcome : -outcome;
            int stage = mine > 0 ? StageWon : mine < 0 ? StageLost : StageDrawn;
            player.needs.mood.thoughts.memories.TryGainMemory((Thought_Memory)ThoughtMaker.MakeThought(thought, stage));
            letter.results.Add(new MailResult(PhobosMailResultDefOf.PhobosMailResult_Mood, thought.stages[stage].baseMoodEffect, player.LabelShortCap, home.Parent, 1, thought.durationDays));
        }
        string winner = outcome == 0 ? "" : Name(pair, first: outcome > 0);
        letter.note = (outcome == 0 ? "PhobosRadioGame_EndDrawn" : "PhobosRadioGame_EndWon").Translate(winner.Named("WHO"), GameByMailRule.Moves.Named("MOVES")).Resolve();
        pair.SetFact(FactStanding, "");
        pair.SetFact(FactMoves, "");
        pair.SetFact(FactFirst, "");
        if (Seen.Wants("radio.mail-game", pair.ours, "end")) Seen.Note("radio.mail-game", pair.ours, outcome > 0 ? "first side won" : outcome < 0 ? "second side won" : "drawn", "end");
    }
}

[DefOf]
public static class GamesDefOf
{
    public static ThoughtDef PhobosRadio_GameByMail = null!;
    /// <summary>The game's own recreation of a board game.</summary>
    public static JoyKindDef Gaming_Cerebral = null!;

    static GamesDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(GamesDefOf));
}
