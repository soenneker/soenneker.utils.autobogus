using System;
using BenchmarkDotNet.Attributes;
using Soenneker.Utils.AutoBogus.Config;

namespace Soenneker.Utils.AutoBogus.Tests.Benchmarking.Benchmarks;

[InProcess, MemoryDiagnoser]
public class ReadOnlyArrayBenchmarks
{
    private readonly AutoFaker _faker = new(new AutoFakerConfig { RepeatCount = 256 });

    [GlobalSetup]
    public void Setup()
    {
        _faker.UseSeed(100);
        if (Array.TrueForAll(Generate().Values, value => value == 0))
            throw new InvalidOperationException("Expected the existing array to be populated.");
    }

    [Benchmark]
    public ArrayBenchmarkModel Generate() => _faker.Generate<ArrayBenchmarkModel>();
}
