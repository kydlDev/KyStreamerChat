// ExampleRulesBenchmarks.cs - BenchmarkDotNet benchmarks of the example rules.

using BenchmarkDotNet.Attributes;
using KyStreamerChat.Features.Example.Domain;

namespace KyStreamerChat.Tests.Benchmarks;

/// EXAMPLE (template): replace it with one class per feature of the mod and one method per player action, each at the
/// biggest size the mod allows (Claude\lessons\BENCHMARK_GUIDE.md, copyable code in lessons\examples\Benchmarks). Say
/// here how often the code runs and what it may cost. Rules (skill microbenchmarking): inputs in fields or [Params]
/// (never literals), return the result, no manual loops, mark a baseline when comparing alternatives, a seeded Random
/// for generated data.
[MemoryDiagnoser]
public class ExampleRulesBenchmarks
{
    private float _requested;

    [Params(-1f, 5f, 12f)] public float Requested { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _requested = Requested;
    }

    // Runs: every frame
    [Benchmark]
    public float Decide()
    {
        return ExampleRules.Decide(_requested).Value;
    }
}
