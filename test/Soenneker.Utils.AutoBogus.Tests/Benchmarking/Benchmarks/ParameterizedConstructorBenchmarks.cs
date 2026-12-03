using System;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using Soenneker.Gen.Reflection;
using Soenneker.Reflection.Cache.Options;
using Soenneker.Utils.AutoBogus.Config;
using Soenneker.Utils.AutoBogus.Tests.Benchmarking.Benchmarks;

[assembly: GenerateMemberAccessors(typeof(ConstructorBenchmarkModel<string>))]

namespace Soenneker.Utils.AutoBogus.Tests.Benchmarking.Benchmarks;

[InProcess, MemoryDiagnoser, CategoriesColumn]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class ParameterizedConstructorBenchmarks
{
    private readonly AutoFaker _generated = new();
    private readonly AutoFaker _cached = new();

    private readonly AutoFaker _wideGenerated = new();
    private readonly AutoFaker _wideCached = new(new AutoFakerConfig { ReflectionCacheOptions = new ReflectionCacheOptions() });

    [GlobalSetup]
    public void Setup()
    {
        _wideGenerated.UseSeed(713);
        _wideCached.UseSeed(713);
        if (GeneratedEight().Values != ConfiguredCacheEight().Values || !UsesGenerated(_wideGenerated, typeof(EightParameterModel)) ||
            UsesGenerated(_wideCached, typeof(EightParameterModel)))
            throw new InvalidOperationException("Expected equivalent eight-argument models with distinct constructor bindings.");
        _generated.UseSeed(100);
        _cached.UseSeed(100);
        var first = Generated();
        var second = ReflectionCache();
        if (string.IsNullOrEmpty(first.Name) || first.Name != second.Name || first.Count != second.Count ||
            !UsesGenerated(_generated, first.GetType()) || UsesGenerated(_cached, second.GetType()))
            throw new InvalidOperationException("Expected equivalent populated models with different constructor bindings.");
    }

    private static bool UsesGenerated(AutoFaker faker, Type type)
    {
        var cache = faker.CacheService!;
        return ((AutoFakerBinder)faker.Binder!).GetConstructor(cache.Cache.GetCachedType(type), cache).Generated != null;
    }

    [Benchmark, BenchmarkCategory("Warm")]
    public ConstructorBenchmarkModel<string> Generated() => Generate<ConstructorBenchmarkModel<string>>(_generated);

    [Benchmark(Baseline = true), BenchmarkCategory("Warm")]
    public ConstructorBenchmarkModel<object> ReflectionCache() => Generate<ConstructorBenchmarkModel<object>>(_cached);

    [Benchmark, BenchmarkCategory("FirstGeneration")]
    public object GeneratedFirst() => Generate<ConstructorBenchmarkModel<string>>(new AutoFaker());

    [Benchmark(Baseline = true), BenchmarkCategory("FirstGeneration")]
    public object ReflectionFirst() => Generate<ConstructorBenchmarkModel<object>>(new AutoFaker());

    [Benchmark, BenchmarkCategory("EightParameters")]
    public EightParameterModel GeneratedEight() => _wideGenerated.Generate<EightParameterModel>();

    [Benchmark(Baseline = true), BenchmarkCategory("EightParameters")]
    public EightParameterModel ConfiguredCacheEight() => _wideCached.Generate<EightParameterModel>();

    private static T Generate<T>(AutoFaker faker) => faker.Generate<T>();
}
