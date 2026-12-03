using System;
using BenchmarkDotNet.Attributes;
using Soenneker.Reflection.Cache.Options;
using Soenneker.Utils.AutoBogus.Config;

namespace Soenneker.Utils.AutoBogus.Tests.Benchmarking.Benchmarks;

[InProcess, MemoryDiagnoser]
public class GetterCollectionBenchmarks
{
    private readonly AutoFaker _generated = new(new AutoFakerConfig { RepeatCount = 32 });
    private readonly AutoFaker _cached = new(new AutoFakerConfig { RepeatCount = 32, ReflectionCacheOptions = new ReflectionCacheOptions() });

    [GlobalSetup]
    public void Setup()
    {
        _generated.UseSeed(169);
        _cached.UseSeed(169);
        var generated = Generated();
        var cached = Cached();
        if (generated.Items.Count != 32 || generated.Items.Count != cached.Items.Count || generated.Labels.Count == 0 ||
            generated.Labels.Count != cached.Labels.Count)
            throw new InvalidOperationException("Expected populated lists and dictionaries from both binders.");
    }

    [Benchmark(Baseline = true)]
    public GetterCollectionModel Cached() => _cached.Generate<GetterCollectionModel>();

    [Benchmark]
    public GetterCollectionModel Generated() => _generated.Generate<GetterCollectionModel>();
}
