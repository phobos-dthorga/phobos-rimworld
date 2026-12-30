using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What happened in a life, for <see cref="LifeNews"/>.</summary>
public enum LifeEvent
{
    Birth,
    Wedding,
    Death,
}

/// <summary>
/// News of a life (Radio 0.301.0; docs/development/radio-mail-answers.md, MA47). When one of ours has a child, marries or dies at a home with a station, those dear to them at the
/// colony's other homes (<see cref="RoadLetters.Kin"/>: a partner, family or a friend) hear it by a letter in the hand of someone there who knew them, not from a report. Those who
/// hear of a birth or a wedding this way are glad of it; two or more who hear of a death together grieve with company, a small comfort. **The game's own thoughts at a death are not
/// changed**, and nobody alone with the news is given anything beyond them.
/// <para>Cost: nothing until a birth, a wedding or a colonist's death; then a look over the colony's other homes and their colonists, once.</para>
/// </summary>
public static class LifeNews
{
    /// <summary>Who must read a death's letter together for it to be grieved with company.</summary>
    public const int CompanyFrom = 2;

    /// <summary>The thought's stages: a birth, a wedding, and a death grieved with company.</summary>
    const int StageBirth = 0, StageWedding = 1, StageCompany = 2;

    const string FactLife = "life", FactAbout = "about", FactReaders = "readers";

    static bool warned;

    /// <summary>Called by the game's birth, wedding and death; never fails them.</summary>
    /// <param name="at">Where, for somebody who may be nowhere by now; where they are, if left out.</param>
    internal static void Happened(LifeEvent life, Pawn one, Pawn? other = null, Map? at = null)
    {
        try
        {
            // The colony's paper hears of it too (GZ1), whatever the letters do.
            Gazette.Life(life, one, other);
            Send(life, one, other, at ?? one.MapHeld);
        }
        catch (Exception error)
        {
            if (!warned) Log.Error("[D'thorga Radio Framework] news of a life could not be written: " + error);
            warned = true;
        }
    }

    static void Send(LifeEvent life, Pawn one, Pawn? other, Map? at)
    {
        if (Current.ProgramState != ProgramState.Playing || one.RaceProps?.Humanlike != true || one.Faction is not { IsPlayer: true }) return;
        if (at is not { IsPlayerHome: true } from || !SatelliteMail.HasStation(from)) return;
        // Whose news it is: the one it happened to, and for a wedding the other too (a newborn is too young to be dear to anyone far away yet).
        Pawn[] about = life == LifeEvent.Wedding && other != null ? new[] { one, other } : new[] { one };
        foreach (MapParent far in SatelliteMail.Homes(from))
        {
            if (far.Map is not { } to || !SatelliteMail.HasStation(to)) continue;
            List<Pawn> readers = to.mapPawns.FreeColonistsSpawned.Where(reader => !about.Any(each => Persons.Same(each, reader)) && about.Any(each => RoadLetters.Kin(reader, each) != LetterKin.None)).ToList();
            if (readers.Count == 0) continue;
            if (WriterAt(from, about, life) is not { } writer || SatelliteMail.Estimate(RoadDefOf.PhobosRadio_OwnPost, from, far, OwnPost.LetterKilobytes, 0f) == null) continue;
            if (Compose(life, writer, one, other, from, readers) is not { } letter) continue;
            SatelliteMail.SendReport(letter, from, far);
            if (Seen.Wants("radio.life-news", one, life.ToString()))
                Seen.Note("radio.life-news", one, from.Parent.LabelCap + " to " + far.LabelCap + ", " + readers.Count + " dear to them", life.ToString(),
                    new[] { new KeyValuePair<string, double>("readers", readers.Count) });
        }
    }

    /// <summary>Who writes it: the one it happened to, if alive and able; else whoever at that home thought most of them.</summary>
    static Pawn? WriterAt(Map from, Pawn[] about, LifeEvent life) =>
        from.mapPawns.FreeColonistsSpawned.Where(RoadPost.Able)
            .OrderByDescending(pawn => life != LifeEvent.Death && about.Any(each => Persons.Same(each, pawn)) ? int.MaxValue : about.Where(each => !Persons.Same(each, pawn)).Select(each => pawn.relations?.OpinionOf(each) ?? 0).DefaultIfEmpty(0).Max())
            .FirstOrDefault();

    static PhobosMessage? Compose(LifeEvent life, Pawn writer, Pawn one, Pawn? other, Map from, List<Pawn> readers)
    {
        string key = WorldPost.KeyOf(writer), name = writer.LabelShortCap;
        if (PhobosMail.SenderOf(key) is { } sender && OwnPost.Unwanted(sender)) return null;
        NamedArgument person = one.LabelShortCap.Named("NAME"), home = from.Parent.LabelCap.Named("HOME"), partner = (other?.LabelShortCap ?? "").Named("OTHER");
        (string subject, string words) = life switch
        {
            LifeEvent.Birth => ("PhobosRadioLife_BirthSubject".Translate(person).Resolve(), "PhobosRadioLife_Birth".Translate(person, partner, home).Resolve()),
            LifeEvent.Wedding => ("PhobosRadioLife_WeddingSubject".Translate(person, partner).Resolve(), "PhobosRadioLife_Wedding".Translate(person, partner, home).Resolve()),
            _ => ("PhobosRadioLife_DeathSubject".Translate(person).Resolve(), "PhobosRadioLife_Death".Translate(person, home).Resolve()),
        };
        string data = MailFactsRule.Set("", FactLife, new[] { life.ToString() });
        data = MailFactsRule.Set(data, FactAbout, new[] { Persons.Of(one).ToString(CultureInfo.InvariantCulture) });
        data = MailFactsRule.Set(data, FactReaders, readers.Select(static reader => Persons.Of(reader).ToString(CultureInfo.InvariantCulture)));
        return OwnPost.From(new PhobosMessage(LifeNewsDefOf.PhobosRadio_LifeNews, life == LifeEvent.Death ? MailGrade.Priority : MailGrade.Routine, subject, words)
        {
            signed = writer.LabelShort, kilobytes = OwnPost.LetterKilobytes, data = data,
        }, key, name);
    }

    /// <summary>It has come: those it was for who are at this home read it, and what it did to them stands under it.</summary>
    internal static void Read(PhobosMessage message, Map home)
    {
        if (!Enum.TryParse(MailFactsRule.Get(message.data, FactLife).FirstOrDefault() ?? "", out LifeEvent life)) return;
        var ids = new HashSet<int>(MailFactsRule.Numbers(message.data, FactReaders));
        List<Pawn> readers = Persons.Once(home.mapPawns.FreeColonistsSpawned).Where(pawn => ids.Contains(Persons.Of(pawn))).ToList();
        int stage = life switch
        {
            LifeEvent.Birth => StageBirth,
            LifeEvent.Wedding => StageWedding,
            _ => readers.Count >= CompanyFrom ? StageCompany : -1,
        };
        ThoughtDef thought = LifeNewsDefOf.PhobosRadio_LifeNewsRead;
        if (stage >= 0)
            foreach (Pawn reader in readers)
                reader.needs?.mood?.thoughts?.memories?.TryGainMemory((Thought_Memory)ThoughtMaker.MakeThought(thought, stage));
        message.note = (readers.Count == 0 ? "PhobosRadioLife_NobodyHere" : stage < 0 ? "PhobosRadioLife_ReadAlone" : "PhobosRadioLife_Read")
            .Translate(readers.Count.Named("COUNT"), home.Parent.LabelCap.Named("HOME"), (readers.FirstOrDefault()?.LabelShortCap ?? "").Named("READER")).Resolve();
        if (stage >= 0 && readers.Count > 0)
            message.results.Add(new MailResult(PhobosMailResultDefOf.PhobosMailResult_Mood, thought.stages[stage].baseMoodEffect,
                "PhobosRadioLife_ResultWho".Translate(readers.Count.Named("COUNT"), home.Parent.LabelCap.Named("HOME")).Resolve(), home.Parent, readers.Count, thought.durationDays));
        if (Seen.Wants("radio.life-news-read", null, life.ToString()))
            Seen.Note("radio.life-news-read", null, home.Parent.LabelCap + ": " + readers.Count + " read it", life.ToString(), new[] { new KeyValuePair<string, double>("readers", readers.Count) });
    }
}

[DefOf]
public static class LifeNewsDefOf
{
    public static PhobosMailKindDef PhobosRadio_LifeNews = null!;
    public static ThoughtDef PhobosRadio_LifeNewsRead = null!;

    static LifeNewsDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(LifeNewsDefOf));
}
