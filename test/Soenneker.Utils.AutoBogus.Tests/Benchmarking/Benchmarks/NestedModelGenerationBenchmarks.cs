using System;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using Soenneker.Reflection.Cache.Options;
using Soenneker.Gen.Reflection;
using Soenneker.Utils.AutoBogus.Config;
using Soenneker.Utils.AutoBogus.Tests.Benchmarking.Benchmarks;

[assembly: GenerateMemberAccessors(typeof(NestedBenchmarkModel<string>))]

namespace Soenneker.Utils.AutoBogus.Tests.Benchmarking.Benchmarks;

[InProcess, MemoryDiagnoser, CategoriesColumn]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class NestedModelGenerationBenchmarks
{
    private const int ItemsPerModel = 8;
    private readonly AutoFaker _generated = new(new AutoFakerConfig { RepeatCount = ItemsPerModel });
    private readonly AutoFaker _cached = new(new AutoFakerConfig { RepeatCount = ItemsPerModel });

    private readonly AutoFaker _configured = new(ConfiguredOptions());

    private static AutoFakerConfig ConfiguredOptions() =>
        new() { RepeatCount = ItemsPerModel, ReflectionCacheOptions = new ReflectionCacheOptions() };

    [GlobalSetup]
    public void Setup()
    {
        _generated.UseSeed(169);
        _cached.UseSeed(169);
        _configured.UseSeed(169);
        var generated = Generated();
        var cached = ReflectionCache();
        var configured = ConfiguredCache();
        if (configured.Id != generated.Id || configured.Items.Count != ItemsPerModel || generated.Id != cached.Id || generated.Items.Count != ItemsPerModel || cached.Items.Count != ItemsPerModel)
            throw new InvalidOperationException("Expected equivalent populated graphs from both binders.");

        for (int i = 0; i < ItemsPerModel; i++)
        {
            var a = generated.Items[i];
            var b = cached.Items[i];
            var c = configured.Items[i];
            if (a.First != c.First || a.Second != c.Second || a.Enabled != c.Enabled || a.Count != c.Count)
                throw new InvalidOperationException("Configured cache produced different child values.");
            if (a.First != b.First || a.Second != b.Second || a.Enabled != b.Enabled || a.Count != b.Count)
                throw new InvalidOperationException("Seeded child values differ.");
        }

        var generatedCache = _generated.CacheService!;
        var configuredCache = _configured.CacheService!;
        var type = generated.GetType();
        if (_generated.Binder!.GetConstructor(generatedCache.Cache.GetCachedType(type), generatedCache).Generated == null ||
            _configured.Binder!.GetConstructor(configuredCache.Cache.GetCachedType(type), configuredCache).Cached == null)
            throw new InvalidOperationException("Expected different constructor bindings for the same registered type.");
        RequirePlan(generated.GetType(), true);
        RequirePlan(generated.Items[0].GetType(), true);
        RequirePlan(cached.GetType(), false);
        RequirePlan(cached.Items[0].GetType(), false);
    }

    private static void RequirePlan(Type type, bool expected)
    {
        if ((GeneratedReflection.GetPlan(type)?.HasCompleteInstanceAccessors == true) != expected)
            throw new InvalidOperationException($"Unexpected generated accessor coverage for {type}.");
    }

    [Benchmark, BenchmarkCategory("Warm")]
    public NestedBenchmarkModel<object> ReflectionCache() => Generate<NestedBenchmarkModel<object>>(_cached);

    [Benchmark, BenchmarkCategory("Warm")]
    public NestedBenchmarkModel<string> Generated() => Generate<NestedBenchmarkModel<string>>(_generated);

    [Benchmark(Baseline = true), BenchmarkCategory("Warm")]
    public NestedBenchmarkModel<string> ConfiguredCache() => Generate<NestedBenchmarkModel<string>>(_configured);

    [Benchmark(Baseline = true), BenchmarkCategory("NewFaker")]
    public NestedBenchmarkModel<string> ConfiguredCacheFirst() =>
        Generate<NestedBenchmarkModel<string>>(new AutoFaker(ConfiguredOptions()));

    [Benchmark, BenchmarkCategory("NewFaker")]
    public NestedBenchmarkModel<string> GeneratedFirst() =>
        Generate<NestedBenchmarkModel<string>>(new AutoFaker(new AutoFakerConfig { RepeatCount = ItemsPerModel }));

    private static T Generate<T>(AutoFaker faker) => faker.Generate<T>();
}
