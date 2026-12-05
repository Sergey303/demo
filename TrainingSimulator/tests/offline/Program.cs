using System.Text.Json;
using Simulation.Core;
using Simulation.Scenarios;
using Simulation.Tests;

if (args is ["--frame-replay-results"])
{
    string scenarioPath = Path.Combine(AppContext.BaseDirectory, "scenarios", "basic.json");
    Scenario scenario = RouteFiles.LoadExercise(scenarioPath);
    var completed = new World(scenario);
    completed.StartOrResume();
    foreach (Leg leg in RouteFiles.Load(Path.ChangeExtension(scenarioPath, ".route.json")))
        for (int i = 0; i < leg.Ticks; i++) completed.Step(leg.Input);

    var timeout = new World(scenario);
    timeout.StartOrResume();
    while (!timeout.State.Terminal) timeout.Step(default(Input));
    if (timeout.State.Events is not [{ Type: Violation.Timeout }])
        throw new InvalidOperationException("Expected a timeout replay.");

    ReplayResult Verify(World world) => ReplayResult.FromSnapshot(Replay.Verify(scenario, world.RecordRun()));
    Console.WriteLine(JsonSerializer.Serialize(new { completed = Verify(completed), timeout = Verify(timeout) }, Wire.Json));
    return 0;
}

if (args is ["--network", var port])
{
    await Checks.Network(int.Parse(port), Console.WriteLine);
    Console.WriteLine("TS10 cross-process PASS");
    return 0;
}

(Action Run, string Name)[] checks =
[
    (Checks.TS01, "TS01"), (Checks.TS02, "TS02"), (Checks.TS03, "TS03"),
    (Checks.TS04, "TS04"), (Checks.TS05, "TS05"), (Checks.TS06, "TS06"),
    (Checks.TS07, "TS07"), (Checks.TS08, "TS08"), (Checks.TS09, "TS09")
];
int failures = 0;
foreach ((Action run, string name) in checks)
{
    try { run(); Console.WriteLine($"{name} PASS"); }
    catch (Exception error) { Console.Error.WriteLine($"{name} FAIL: {error}"); failures++; }
}
try { await Checks.TS10(Console.WriteLine); Console.WriteLine("TS10 PASS"); }
catch (Exception error) { Console.Error.WriteLine($"TS10 FAIL: {error}"); failures++; }
return failures == 0 ? 0 : 1;
