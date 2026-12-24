using System.Collections.Generic;
using Phobos.Framework.Defs;

namespace Phobos.Framework.WorldLines;

/// <summary>How the work at a stretch divides, by hand, into carrying, digging and raising or laying in place. Only the proportions count.</summary>
public class LineWorkShares
{
    public float carry;
    public float dig;
    public float raise;

    internal const string Error = "each kind of work needs shares of at least 0 that come to more than 0";

    public bool Valid => carry >= 0f && dig >= 0f && raise >= 0f && carry + dig + raise > 0f;

    public double[] ToArray() => new double[] { carry, dig, raise };
}

/// <summary>What the machines in a caravan are worth along a line (Framework 0.849.0; docs/development/world-lines.md, WL6 and WL7). One Def; the first loaded wins. Every figure is authored.</summary>
public class PhobosWorldLineRulesDef : PhobosRulesDef
{
    // ---- How each kind of work divides; a kind of line may say otherwise in its own Def ----
    public LineWorkShares lay = new() { carry = 0.4f, dig = 0.3f, raise = 0.3f };
    public LineWorkShares mend = new() { carry = 0.5f, dig = 0.1f, raise = 0.4f };
    public LineWorkShares tend = new() { carry = 0.9f, raise = 0.1f };
    public LineWorkShares takeDown = new() { carry = 0.5f, raise = 0.5f };

    /// <summary>Any work at a stretch under the sea (Framework 0.895.0): the boat brings the cable, it is dug into the bed, and it goes over the side or comes back up.</summary>
    public LineWorkShares sea = new() { carry = 0.5f, dig = 0.3f, raise = 0.2f };

    /// <summary>Building a place on the world map in stages, such as a radar site (Framework 0.896.0, WL21): its materials are brought by hand-over, so there is less to carry than along a line.</summary>
    public LineWorkShares site = new() { carry = 0.2f, dig = 0.3f, raise = 0.5f };

    // ---- How many times as fast as by hand ----
    /// <summary>What a person walks, in cells a second: a vehicle carries as much faster as it is than this, up to the limit.</summary>
    public float walkingSpeed = 4.6f;
    public float mostCarry = 4f;
    /// <summary>The least a vehicle must be able to carry, in kilograms, to be of use for carrying.</summary>
    public float leastCargoKilograms = 100f;
    public float drillRigDigs = 4f;
    public float toolArmDigs = 5f;
    public float hoveringRaises = 3f;
    /// <summary>At sea (Framework 0.895.0): a boat puts the cable over the side and lifts it again, and a submersible digs it into the bed and finds the break.</summary>
    public float boatRaises = 3f;
    public float submersibleDigs = 5f;
    /// <summary>The most all machines together make of any one step.</summary>
    public float mostTogether = 8f;

    /// <summary>A machine stops helping when its tank is down to this share, so that it can still drive or fly on.</summary>
    public float fuelKept = 0.25f;

    /// <summary>How long a caravan stands still on its way before it is said, in steps of 250 ticks.</summary>
    public int stuckSteps = 4;

    public static PhobosWorldLineRulesDef Current => Current<PhobosWorldLineRulesDef>();

    public LineWorkShares SharesOf(LineWorkKind kind) => kind switch { LineWorkKind.Lay => lay, LineWorkKind.Mend => mend, LineWorkKind.Tend => tend, _ => takeDown };

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        foreach (LineWorkShares shares in new[] { lay, mend, tend, takeDown, sea, site })
            if (!shares.Valid) yield return LineWorkShares.Error;
        if (walkingSpeed <= 0f) yield return "walkingSpeed must be above 0";
        if (fuelKept is < 0f or >= 1f) yield return "fuelKept must be from 0 to below 1";
    }
}
