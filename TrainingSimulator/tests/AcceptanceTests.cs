using Xunit;

namespace Simulation.Tests;

public sealed class AcceptanceTests
{
    [Fact] public void TS01() => Checks.TS01();
    [Fact] public void TS02() => Checks.TS02();
    [Fact] public void TS03() => Checks.TS03();
    [Fact] public void TS04() => Checks.TS04();
    [Fact] public void TS05() => Checks.TS05();
    [Fact] public void TS06() => Checks.TS06();
    [Fact] public void TS07() => Checks.TS07();
    [Fact] public void TS08() => Checks.TS08();
    [Fact] public void TS09() => Checks.TS09();
    [Fact] public Task TS10() => Checks.TS10();
}
