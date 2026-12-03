using System;
using System.Linq;
using BenchmarkDotNet.Attributes;
using Soenneker.Reflection.Cache.Options;
using Soenneker.Utils.AutoBogus.Config;

namespace Soenneker.Utils.AutoBogus.Tests.Benchmarking.Benchmarks;

[InProcess, MemoryDiagnoser]
public class ShallowArrayBenchmarks
{
    private readonly AutoFaker _generated = new(new AutoFakerConfig { ShallowGenerate = true });
    private readonly AutoFaker _cached = new(new AutoFakerConfig { ShallowGenerate = true, ReflectionCacheOptions = new ReflectionCacheOptions() });

    [GlobalSetup]
    public void Setup()
    {
        _generated.UseSeed(169);
        _cached.UseSeed(169);
        var generated = Generated();
        var cached = ReflectionCache();
        if (generated.Children != null || cached.Children != null || generated.Id != cached.Id ||
            generated.Values.Length == 0 || !generated.Values.SequenceEqual(cached.Values))
            throw new InvalidOperationException("Shallow object graphs differ.");
        var service = _generated.CacheService!;
        var members = _generated.Binder!.GetMembersToPopulate(service.Cache.GetCachedType(typeof(ShallowArrayModel)), service, _generated.Config)!;
        if (members.Single(m => m.Name == nameof(ShallowArrayModel.Children)).SkipDuringShallowGeneration != true ||
            members.Single(m => m.Name == nameof(ShallowArrayModel.Values)).SkipDuringShallowGeneration != false)
            throw new InvalidOperationException("Missing generated array element classification.");
    }

    [Benchmark] public ShallowArrayModel Generated() => _generated.Generate<ShallowArrayModel>();
    [Benchmark(Baseline = true)] public ShallowArrayModel ReflectionCache() => _cached.Generate<ShallowArrayModel>();
}
