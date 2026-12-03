using System;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using Soenneker.Utils.AutoBogus.Config;
using Soenneker.Utils.AutoBogus.Services;
using Soenneker.Gen.Reflection;

using Soenneker.Utils.AutoBogus.Tests.Benchmarking.Benchmarks;

[assembly: GenerateMemberAccessors(typeof(AccessorBenchmarkModel<string>))]

namespace Soenneker.Utils.AutoBogus.Tests.Benchmarking.Benchmarks;

[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
[InProcess]
[MemoryDiagnoser]
public class GeneratedAccessorBenchmarks
{
    private readonly AutoFaker _generated = new();
    private readonly AutoFaker _cached = new();

    [GlobalSetup]
    public void Setup()
    {
        if (GeneratedMemberAccessors.Resolve(typeof(AccessorBenchmarkModel<string>).GetProperty("First")!).Setter == null ||
            GeneratedMemberAccessors.Resolve(typeof(AccessorBenchmarkModel<object>).GetProperty("First")!).Setter != null)
            throw new InvalidOperationException("The benchmark requires one registered and one runtime-only model.");
        _generated.UseSeed(100);
        _cached.UseSeed(100);
        var generated = Generated();
        var cached = ReflectionCache();
        if (generated.First != cached.First || generated.Second != cached.Second ||
            generated.Enabled != cached.Enabled || generated.Count != cached.Count)
            throw new InvalidOperationException("The seeded generators produced different member values.");
    }

    [Benchmark, BenchmarkCategory("Warm")]
    public AccessorBenchmarkModel<string> Generated() => GenerateModel<AccessorBenchmarkModel<string>>(_generated);

    [Benchmark(Baseline = true), BenchmarkCategory("Warm")]
    public AccessorBenchmarkModel<object> ReflectionCache() => GenerateModel<AccessorBenchmarkModel<object>>(_cached);

    [Benchmark, BenchmarkCategory("FirstGenerate")]
    public object GeneratedFirst() => GenerateModel<AccessorBenchmarkModel<string>>(new AutoFaker());

    [Benchmark(Baseline = true), BenchmarkCategory("FirstGenerate")]
    public object CachedFirst() => GenerateModel<AccessorBenchmarkModel<object>>(new AutoFaker());

    [Benchmark, BenchmarkCategory("Bind")]
    public int GeneratedBinding() => Bind(typeof(AccessorBenchmarkModel<string>));

    [Benchmark(Baseline = true), BenchmarkCategory("Bind")]
    public int CachedBinding() => Bind(typeof(AccessorBenchmarkModel<object>));

    private static int Bind(Type type)
    {
        var cache = new CacheService();
        var binder = new AutoFakerBinder();
        return binder.GetMembersToPopulate(cache.Cache.GetCachedType(type), cache, new AutoFakerConfig())!.Count;
    }
    private static T GenerateModel<T>(AutoFaker faker) => faker.Generate<T>();
}
