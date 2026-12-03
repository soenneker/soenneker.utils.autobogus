using System;
using BenchmarkDotNet.Attributes;
using Soenneker.Gen.Reflection;
using Soenneker.Reflection.Cache.Options;
using Soenneker.Utils.AutoBogus.Config;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Types.DataTables;
using Soenneker.Utils.AutoBogus.Generators.Types.DataTables.Base;
using Table = Soenneker.Utils.AutoBogus.Tests.AutoGeneratorsFixture.DataTableGeneratorFacet.TypedDataTable1;

namespace Soenneker.Utils.AutoBogus.Tests.Benchmarking.Benchmarks;

[InProcess, MemoryDiagnoser]
public class TypedTableFactoryBenchmarks
{
    private AutoFakerContext _compiled = null!;
    private AutoFakerContext _runtime = null!;

    [GlobalSetup]
    public void Setup()
    {
        _compiled = CreateContext(new AutoFaker());
        _runtime = CreateContext(new AutoFaker(new AutoFakerConfig { ReflectionCacheOptions = new ReflectionCacheOptions() }));
        if (GeneratedReflection.GetPlan<Table>() == null || Generated() is not GeneratedDataTableGenerator ||
            Runtime() is GeneratedDataTableGenerator)
            throw new InvalidOperationException("Expected distinct table factories for the same registered table.");
    }

    private static AutoFakerContext CreateContext(AutoFaker faker)
    {
        faker.Initialize();
        return new AutoFakerContext(faker, faker.CacheService!.Cache.GetCachedType(typeof(Table)));
    }

    private static object Create(AutoFakerContext context) =>
        BaseDataTableGenerator.TryCreateGenerator(context, context.CachedType!, out var generator) ? generator : throw new InvalidOperationException();

    [Benchmark(Baseline = true)]
    public object Runtime() => Create(_runtime);

    [Benchmark]
    public object Generated() => Create(_compiled);
}
