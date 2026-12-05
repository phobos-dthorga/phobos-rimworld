using System;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class DefWorkersTests
{
    public class Worker { }
    public class Special : Worker { }
    public abstract class Unfinished : Worker { }
    public class NeedsAnArgument : Worker { public NeedsAnArgument(int x) { } }
    public class Unrelated { }

    [Fact]
    public void AGoodClassIsMadeAndHasNoProblem()
    {
        Assert.IsType<Special>(DefWorkers.Make<Worker>(typeof(Special)));
        Assert.Null(DefWorkers.Problem<Worker>(typeof(Special)));
    }

    [Theory]
    [InlineData(typeof(Unfinished))]
    [InlineData(typeof(NeedsAnArgument))]
    [InlineData(typeof(Unrelated))]
    public void AClassThatCannotBeMadeIsNamedAtLoad(Type workerClass)
    {
        Assert.False(DefWorkers.CanMake<Worker>(workerClass));
        Assert.Contains(workerClass.FullName!, DefWorkers.Problem<Worker>(workerClass));
    }

    [Fact]
    public void AMissingClassIsSaidToBeMissing() => Assert.Equal("workerClass is missing", DefWorkers.Problem<Worker>(null));

    [Fact]
    public void ABadClassFallsBackToTheDefaultWorker() => Assert.IsType<Worker>(DefWorkers.Make<Worker>(typeof(Unfinished), typeof(Worker)));

    [Fact]
    public void ABadClassWithNoDefaultThrowsNamingIt()
    {
        var problem = Assert.Throws<InvalidOperationException>(() => DefWorkers.Make<Worker>(typeof(Unrelated)));
        Assert.Contains(nameof(Unrelated), problem.Message);
    }
}
