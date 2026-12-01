using Phobos.Framework.Health;
using Phobos.Framework.Sounds;
using Phobos.Medical.Services;
using Verse;

namespace Phobos.Medical.Comps;

/// <summary>
/// A machine that treats whoever lies in its beds (Medical 0.41.0, the code tidy's round two: the oxygen supply, the ventilator, the burn
/// unit bed and the bedside treatment wrote this four times). Every rare tick it makes its pass through its service, keeps a sound going
/// while it treats anyone, and its inspect text gives its status, then who the patient rule left alone. Each machine keeps what is its own:
/// its service's pass, its status words, its sound, and anything more (a chamber's start sound and its surgery line).
/// </summary>
public abstract class CompPhobosBedMachine : ThingComp
{
    protected const int RareTickInterval = 250;

    /// <summary>Its last pass, for the inspect text. Derived, so never saved.</summary>
    protected TreatmentPass pass = TreatmentPass.None;
    readonly SustainedSound working = new();

    /// <summary>The pass: who it treats now, through the machine's service.</summary>
    protected abstract TreatmentPass Treat();

    /// <summary>The loop it plays while it treats anyone; none by default.</summary>
    protected virtual SoundDef? WorkingSound => null;

    /// <summary>The status line, in the machine's own words.</summary>
    protected abstract string StatusLine();

    public override void CompTickRare()
    {
        base.CompTickRare();
        pass = Treat();
        working.Set(WorkingSound, pass.Treated.Count > 0, parent);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        working.End();
        base.PostDeSpawn(map, mode);
    }

    public override string CompInspectStringExtra() => StatusLine() + LinkedBeds.HeldLine(pass.Held);
}
