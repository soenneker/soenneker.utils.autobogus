using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Soenneker.Utils.AutoBogus.Tests.Dtos;
using BenchmarkDotNet.Attributes;
using Soenneker.Gen.Reflection;
using Soenneker.Reflection.Cache.Options;
using Soenneker.Utils.AutoBogus.Config;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators;

namespace Soenneker.Utils.AutoBogus.Tests.Benchmarking.Benchmarks;

[InProcess, MemoryDiagnoser]
public class CollectionFactoryBenchmarks
{
    [Params(typeof(int[]), typeof(List<int>), typeof(Dictionary<int, string>), typeof(HashSet<int>),
        typeof(ImmutableArray<int>), typeof(ImmutableDictionary<int, string>), typeof(ConstructorDictionaryModel), typeof(User))]
    public Type Collection { get; set; } = null!;

    private AutoFakerContext _generated = null!;
    private AutoFakerContext _cached = null!;

    [GlobalSetup]
    public void Setup()
    {
        if (GeneratedReflection.GetPlan<ImmutableArray<int>>() is null || GeneratedReflection.GetPlan<ImmutableDictionary<int, string>>() is null ||
            GeneratedReflection.GetPlan<User>()?.ImplementsGenericInterface() != false || GeneratedReflection.GetPlan<HashSet<int>>() is null ||
            GeneratedReflection.GetPlan<int[]>() is null || GeneratedReflection.GetPlan<List<int>>() is null ||
            GeneratedReflection.GetPlan<Dictionary<int, string>>() is null)
            throw new InvalidOperationException("Missing generated collection plan.");

        _generated = Context(new AutoFaker());
        _cached = Context(new AutoFaker(new AutoFakerConfig { ReflectionCacheOptions = new ReflectionCacheOptions() }));
        var generated = Generated();
        if (Collection == typeof(ConstructorDictionaryModel) && generated is not Generators.Types.DictionaryGenerator<int, string>)
            throw new InvalidOperationException("Expected the custom dictionary to use its implemented dictionary interface.");
        if (generated.GetType() != ReflectionCache().GetType())
            throw new InvalidOperationException("Collection factories produced different generator types.");
    }

    private AutoFakerContext Context(AutoFaker faker)
    {
        faker.Initialize();
        return new AutoFakerContext(faker, faker.CacheService!.Cache.GetCachedType(Collection));
    }

    [Benchmark(Baseline = true)]
    public object ReflectionCache() => AutoFakerGeneratorFactory.CreateGenerator(_cached);

    [Benchmark]
    public object Generated() => AutoFakerGeneratorFactory.CreateGenerator(_generated);
}
