using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a long hot kiln does when it stops turning, and what its standby drive burns (Framework 0.1050.0; docs/development/machines-and-chemistry/kiln-and-cement.md,
/// HM289 to HM291). A shell that lies still over its own heat sags between its tyres; every figure is authored.
/// </summary>
public static class KilnRule
{
    /// <summary>The hours a hot kiln may stand still before its shell bends, and the heat of its burning zone below which it never does, °C.</summary>
    public const double BendsAfter = 4, HotAbove = 400;

    /// <summary>The turns an hour of its own drive, and of the standby drive, which only creeps.</summary>
    public const double Turns = 60, CreepTurns = 6;

    /// <summary>The hours it has now stood hot and still: counted on while it stands, and forgotten once it turns or has cooled.</summary>
    public static double Stood(double before, double hours, bool turns, double celsius) => turns || celsius < HotAbove ? 0 : before + Math.Max(0, hours);

    public static bool Bends(double stood) => stood >= BendsAfter;

    /// <summary>What the standby drive burns in these hours, and whether there was enough for all of them.</summary>
    public static (double burns, bool enough) Creeps(double held, double perDay, double hours)
    {
        double wants = perDay * hours / 24;
        return (Math.Min(held, wants), held >= wants);
    }

    /// <summary>
    /// How far across the shell its band of light lies, -1 to 1, and how strong it is, 0 to 1: it comes up over one side and goes down over the other, as a mark on a
    /// turning drum does seen from above.
    /// </summary>
    public static (double across, double strength) Shine(double turned)
    {
        double angle = (turned - Math.Floor(turned)) * Math.PI;
        return (-Math.Cos(angle), Math.Sin(angle));
    }
}
