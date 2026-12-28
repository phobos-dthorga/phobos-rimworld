using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// Something of the world's that a letter can wait for (Radio 0.588.0; docs/development/research-letters-and-payback.md, RW39): a town has fallen, somebody has become a leader, a year has passed. A
/// letter names one in its <see cref="WorldLetterDef.waitsFor"/>. <b>It is looked at, never drawn for</b>: some never come true.
/// </summary>
public class WorldFactDef : Def
{
    public Type? workerClass;

    [Unsaved] WorldFactWorker? worker;

    public WorldFactWorker Worker => DefWorkers.Made(ref worker, workerClass, null, this, static (w, d) => w.Def = d);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<WorldFactWorker>(workerClass) is { } problem) yield return problem;
    }
}
